using Microsoft.AspNetCore.Mvc;

namespace RelTestTask.Controllers
{
  [Route("api/[controller]")]
  [ApiController]
  public class OpcController : Controller
  {
    private readonly IOpcService opcService;

    public OpcController(IOpcService opcService)
    {
      this.opcService = opcService;
    }

    [HttpGet("read")]
    public async Task<IActionResult> GetValue(string nodeId)
    {
      var value = await opcService.ReadNodeValueAsync(nodeId);
      return Ok(value);
    }
  }
}