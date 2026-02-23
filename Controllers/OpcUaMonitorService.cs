using Microsoft.AspNetCore.SignalR;
using Opc.Ua;
using Opc.Ua.Client;
using Opc.Ua.Configuration;

namespace RelTestTask.Controllers
{
  public class OpcUaMonitorService : BackgroundService
  {
    private readonly IHubContext<ModbusHub> _hubContext; // Используем тот же хаб или создаем новый
    private readonly string _endpointUrl = "opc.tcp://10.1.0.5:54000";
    private readonly string _nodeId = "ns=1;s=RTU99999.M221.DateTime";
    private Session _session;
    private ApplicationConfiguration _config;

    public OpcUaMonitorService(IHubContext<ModbusHub> hubContext)
    {
      _hubContext = hubContext;
      InitializeOpcConfiguration();
    }

    private void InitializeOpcConfiguration()
    {
      _config = new ApplicationConfiguration()
      {
        ApplicationName = "RelTestClient",
        ApplicationUri = "urn:localhost:RelTestClient",
        ApplicationType = ApplicationType.Client,
        SecurityConfiguration = new SecurityConfiguration
        {
          ApplicationCertificate = new CertificateIdentifier { StoreType = "Directory", StorePath = "./CertificateStore" },
          AutoAcceptUntrustedCertificates = true,
          RejectUnknownRevocationStatus = false
        },
        TransportQuotas = new TransportQuotas { OperationTimeout = 15000 },
        ClientConfiguration = new ClientConfiguration { DefaultSessionTimeout = 60000 }
      };
      _config.Validate(ApplicationType.Client).Wait();
      _config.CertificateValidator.CertificateValidation += (s, e) => e.Accept = true;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
      while (!stoppingToken.IsCancellationRequested)
      {
        try
        {
          if (_session == null || !_session.Connected)
          {
            await ConnectAsync();
          }

          // BackgroundService просто ждет отмены, 
          // так как данные приходят через callback подписки
          await Task.Delay(5000, stoppingToken);
        }
        catch (Exception ex)
        {
          Console.WriteLine($"OPC UA Error: {ex.Message}");
          await Task.Delay(5000, stoppingToken); // Пауза перед реконнектом
        }
      }
    }

    private async Task ConnectAsync()
    {
      // 1. Исправление сертификата
      // В последних версиях метод называется именно так (CheckApplicationInstanceCertificate)
      // и он является расширением или методом ApplicationInstance
      ApplicationInstance application = new ApplicationInstance(_config);

      // Попробуем вызвать напрямую через config, если ApplicationInstance капризничает
      await application.CheckApplicationInstanceCertificatesAsync(false, 2048);

      // 2. Исправление SelectEndpoint (CS1501)
      // В новой версии SDK нужно передавать первым аргументом конфигурацию
      // Сигнатура: SelectEndpoint(ApplicationConfiguration configuration, string endpointUrl, bool useSecurity, int timeout = 15000)
      var endpointDescription = CoreClientUtils.SelectEndpoint(_config, _endpointUrl, false);

      var endpointConfiguration = EndpointConfiguration.Create(_config);
      var endpoint = new ConfiguredEndpoint(null, endpointDescription, endpointConfiguration);

      // 3. Создание сессии
      _session = await Session.Create(
          _config,
          endpoint,
          false,
          "RelSession",
          60000,
          new UserIdentity(new AnonymousIdentityToken()),
          null);

      // Подписка
      var subscription = new Subscription(_session.DefaultSubscription) { PublishingInterval = 1000 };
      var item = new MonitoredItem(subscription.DefaultItem) { StartNodeId = _nodeId };

      item.Notification += OnNotification;

      subscription.AddItem(item);
      _session.AddSubscription(subscription);
      await subscription.CreateAsync();

      Console.WriteLine("OPC UA: Подписка успешно создана.");
    }

    private void OnNotification(MonitoredItem item, MonitoredItemNotificationEventArgs e)
    {
      foreach (var value in item.DequeueValues())
      {
        // Отправляем данные клиентам через SignalR
        _hubContext.Clients.All.SendAsync("ReceiveOpcData", new
        {
          NodeId = item.StartNodeId.ToString(),
          Value = value.Value.ToString(),
          Status = value.StatusCode.ToString(),
          Time = DateTime.Now.ToString("HH:mm:ss")
        });
      }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
      _session?.Close();
      _session?.Dispose();
      await base.StopAsync(cancellationToken);
    }
  }
}