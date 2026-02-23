using Microsoft.AspNetCore.Mvc;
using NModbus;

namespace RelTestTask.Controllers
{
  [Route("api/[controller]")]
  [ApiController]
  public class DateController : Controller
  {
    private IModbusMaster master;
    public DateController(IModbusMaster master)
    {
      this.master = master;
    }

    [HttpGet("GetValues")]
    public async Task<double[]> GetValuesAsync()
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

      return result;
    }

    // [HttpGet("coils")]
    // public async Task<bool[]> GetCoils(byte slaveAddress, ushort startAddress, ushort numberOfPoints)
    // {
    //   var coils = await master.ReadCoilsAsync(slaveAddress, startAddress, numberOfPoints);

    //   return coils;
    // }

    // [HttpGet("power")]
    // public async Task<int[]> GetP()
    // {
    //   var Vs = await GetRegistersAsync(1, 512, 5);
    //   var Is = await GetRegistersAsync(1, 518, 5);

    //   int[] Ps = { Vs[0] * Is[0] / 100000, Vs[1] * Is[1] / 100000, Vs[2] * Is[2] / 100000 };

    //   return Ps;
    // }
  }
}