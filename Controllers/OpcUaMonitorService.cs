using Microsoft.AspNetCore.SignalR;
using Opc.Ua;
using Opc.Ua.Client;
using Opc.Ua.Configuration;

namespace RelTestTask.Controllers
{
  public class OpcUaMonitorService : BackgroundService
  {
    private readonly IHubContext<ModbusHub> _hubContext;
    private readonly string _endpointUrl = "opc.tcp://10.1.0.5:54000";

    private readonly (string Name, string NodeId, bool IsCoil)[] _tags = new[]
    {
      ("I1",  "ns=1;s=TestNode.TestModbus.V1", false),
      ("I2",  "ns=1;s=TestNode.TestModbus.V2", false),
      ("I3",  "ns=1;s=TestNode.TestModbus.V3", false),
      ("U1",  "ns=1;s=TestNode.TestModbus.I1", false),
      ("U2",  "ns=1;s=TestNode.TestModbus.I2", false),
      ("U3",  "ns=1;s=TestNode.TestModbus.I3", false),
      ("Coil","ns=1;s=TestNode.TestModbus.Connection", true)
    };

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
          ApplicationCertificate = new CertificateIdentifier { StoreType = "Directory", StorePath = "./CertificateStore/Own" },
          TrustedIssuerCertificates = new CertificateTrustList { StoreType = "Directory", StorePath = "./CertificateStore/Issuers" },
          TrustedPeerCertificates = new CertificateTrustList { StoreType = "Directory", StorePath = "./CertificateStore/Trusted" },
          RejectedCertificateStore = new CertificateTrustList { StoreType = "Directory", StorePath = "./CertificateStore/Rejected" },
          AutoAcceptUntrustedCertificates = true,
          RejectUnknownRevocationStatus = false
        },
        TransportQuotas = new TransportQuotas { OperationTimeout = 15000 },
        ClientConfiguration = new ClientConfiguration { DefaultSessionTimeout = 60000 }
      };

      _config.Validate(ApplicationType.Client).GetAwaiter().GetResult();
      _config.CertificateValidator.CertificateValidation += (s, e) => { e.Accept = true; };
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
          await Task.Delay(5000, stoppingToken);
        }
        catch (Exception ex)
        {
          Console.WriteLine($"OPC UA Connection Error: {ex.Message}");
          await Task.Delay(5000, stoppingToken);
        }
      }
    }

    private async Task ConnectAsync()
    {
      ApplicationInstance application = new ApplicationInstance(_config);
      await application.CheckApplicationInstanceCertificatesAsync(false, 2048);

      var endpointDescription = CoreClientUtils.SelectEndpoint(_config, _endpointUrl, false);
      var endpointConfiguration = EndpointConfiguration.Create(_config);
      var endpoint = new ConfiguredEndpoint(null, endpointDescription, endpointConfiguration);

      _session = await Session.Create(_config, endpoint, false, "RelSession", 60000, new UserIdentity(new AnonymousIdentityToken()), null);

      // Создаем ОДНУ подписку для всех тегов
      var subscription = new Subscription(_session.DefaultSubscription) { PublishingInterval = 500 };

      foreach (var tag in _tags)
      {
        var item = new MonitoredItem(subscription.DefaultItem)
        {
          DisplayName = tag.Name,          // Человекочитаемое имя (I1, U2, Coil и т.д.)
          StartNodeId = tag.NodeId,        // Реальный OPC‑узел
          Handle = tag.IsCoil              // В Handle кладем признак, что это Coil
        };

        item.Notification += OnNotification;
        subscription.AddItem(item);
      }

      _session.AddSubscription(subscription);
      await subscription.CreateAsync();

      Console.WriteLine($"OPC UA: Подписка создана на {_tags.Length} узлов.");
    }

    private void OnNotification(MonitoredItem item, MonitoredItemNotificationEventArgs e)
    {
      foreach (var value in item.DequeueValues())
      {
        // Логика обработки 7-го сигнала (Coil)
        var isCoil = item.Handle is bool b && b;
        if (isCoil)
        {
          bool coilValue = Convert.ToBoolean(value.Value);
          Console.WriteLine($"[COIL] {item.StartNodeId}: {coilValue}");
          _hubContext.Clients.All.SendAsync("ReceiveCoilStatus", coilValue);
        }
        else
        {
          // Логика для аналоговых сигналов (Saw и др.)
          Console.WriteLine($"[DATA] {item.DisplayName} ({item.StartNodeId}): {value.Value}");
          _hubContext.Clients.All.SendAsync("ReceiveOpcData", new
          {
            Name = item.DisplayName,
            NodeId = item.StartNodeId.ToString(),
            Value = value.Value?.ToString(),
            Status = value.StatusCode.ToString(),
            Time = DateTime.Now.ToString("HH:mm:ss")
          });
        }
      }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
      if (_session != null)
      {
        _session.Close();
        _session.Dispose();
      }
      await base.StopAsync(cancellationToken);
    }
  }
}