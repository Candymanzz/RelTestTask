using NModbus;
using Microsoft.AspNetCore.SignalR;
using System.Net.Sockets;

namespace RelTestTask.Controllers
{
  public class ModbusMonitorService : BackgroundService
  {
    private readonly ModbusFactory _factory;
    private readonly IHubContext<ModbusHub> _hubContext;
    private readonly string _plcIp = "10.1.0.240";
    private readonly int _plcPort = 502;

    private double[] lastData = new double[9];
    private bool? lastCoilStatus = null;

    public ModbusMonitorService(ModbusFactory factory, IHubContext<ModbusHub> hubContext)
    {
      _factory = factory;
      _hubContext = hubContext;
    }

    protected async override Task ExecuteAsync(CancellationToken stoppingToken)
    {
      while (!stoppingToken.IsCancellationRequested)
      {
        using (TcpClient client = new TcpClient())
        {
          try
          {
            var connectTask = client.ConnectAsync(_plcIp, _plcPort);
            var delayTask = Task.Delay(3000, stoppingToken);

            if (await Task.WhenAny(connectTask, delayTask) == delayTask)
            {
              throw new Exception("Таймаут подключения к ПЛК");
            }

            IModbusMaster master = _factory.CreateMaster(client);
            master.Transport.Retries = 0;
            master.Transport.ReadTimeout = 2000;

            Console.WriteLine("Соединение с ПЛК установлено.");

            while (client.Connected && !stoppingToken.IsCancellationRequested)
            {
              // Читаем V, I одним блоком
              var regs = await master.ReadHoldingRegistersAsync(1, 512, 11);

              var currentData = new double[9];
              currentData[0] = regs[0] / 100.0; // V1
              currentData[1] = regs[2] / 100.0; // V2
              currentData[2] = regs[4] / 100.0; // V3
              currentData[3] = regs[6] / 1000.0; // I1
              currentData[4] = regs[8] / 1000.0; // I2
              currentData[5] = regs[10] / 1000.0; // I3
              currentData[6] = currentData[0] * currentData[3]; // P1
              currentData[7] = currentData[1] * currentData[4]; // P2
              currentData[8] = currentData[2] * currentData[5]; // P3

              if (!currentData.SequenceEqual(lastData))
              {
                await _hubContext.Clients.All.SendAsync("ReceiveModbusData", currentData);
                lastData = currentData;
              }

              var coils = await master.ReadCoilsAsync(1, 3072, 1);
              if (coils[0] != lastCoilStatus)
              {
                await _hubContext.Clients.All.SendAsync("ReceiveCoilStatus", coils[0]);
                lastCoilStatus = coils[0];
              }

              await Task.Delay(1000, stoppingToken);
            }
          }
          catch (Exception ex)
          {
            System.Console.WriteLine(ex.Message);
            await Task.Delay(5000, stoppingToken);
          }
        }
      }
    }
  }
}