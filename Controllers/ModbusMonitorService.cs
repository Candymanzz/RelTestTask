using NModbus;
using Microsoft.AspNetCore.SignalR;

namespace RelTestTask.Controllers
{
  public class ModbusMonitorService : BackgroundService
  {
    private readonly IModbusMaster master;
    private readonly IHubContext<ModbusHub> hubContext;
    private double[] lastData = new double[10];

    public ModbusMonitorService(IModbusMaster master, IHubContext<ModbusHub> hubContext)
    {
      this.master = master;
      this.hubContext = hubContext;
    }

    protected async override Task ExecuteAsync(CancellationToken stoppingToken)
    {
      while (!stoppingToken.IsCancellationRequested)
      {
        try
        {
          var v1 = await master.ReadHoldingRegistersAsync(1, 512, 1);
          var v2 = await master.ReadHoldingRegistersAsync(1, 514, 1);
          var v3 = await master.ReadHoldingRegistersAsync(1, 516, 1);

          var i1 = await master.ReadHoldingRegistersAsync(1, 518, 1);
          var i2 = await master.ReadHoldingRegistersAsync(1, 520, 1);
          var i3 = await master.ReadHoldingRegistersAsync(1, 522, 1);

          var result = new double[10];
          result[0] = v1[0] / 100;
          result[1] = v2[0] / 100;
          result[2] = v3[0] / 100;

          result[3] = i1[0] / 1000;
          result[4] = i2[0] / 1000;
          result[5] = i3[0] / 1000;

          result[6] = result[0] * result[3];
          result[7] = result[1] * result[4];
          result[8] = result[2] * result[5];

          var coil = await master.ReadCoilsAsync(1, 3072, 1);

          result[9] = coil[0] ? 1.0 : 0.0;

          if (!result.SequenceEqual(lastData))
          {
            await hubContext.Clients.All.SendAsync("ReceiveModbusData", result);
            lastData = result;
          }
        }
        catch (Exception ex)
        {
          System.Console.WriteLine(ex.Message);
        }

        await Task.Delay(1000, stoppingToken);
      }
    }
  }
}