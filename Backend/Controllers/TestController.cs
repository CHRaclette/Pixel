using Microsoft.AspNetCore.Mvc;

namespace PixelClients.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class TestController : ControllerBase
    {
        [HttpGet("test-headers")]
        public IActionResult TestHeaders()
        {
            Response.Headers.Add("X-Custom-Header", "MeinWert");
            return Ok(new { message = "Test mit Custom Headers" });
        }

    }
}
