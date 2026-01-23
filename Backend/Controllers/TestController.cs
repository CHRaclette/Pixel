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
        [HttpGet("test-image")]
        public IActionResult TestImage()
        {
            Response.ContentType = "image/png";
            byte[] imageBytes = System.IO.File.ReadAllBytes("./Image/1348520.png");
            return File(imageBytes, "image/png");

        }

        [HttpGet("test-video")]
        public IActionResult TestVideo()
        {
            byte[] videoBytes = System.IO.File.ReadAllBytes("./Video/Test.mp4");
            Response.Headers.Add("X-Video-Duration", "30");
            Response.Headers.Add("Accept-Ranges", "bytes");

            return File(videoBytes, "video/mp4");
        }

        [HttpGet("test-cookies")]
        public IActionResult TestCookies()
        {

            Response.Cookies.Append("Cookies", "Bosg-Buff-pls");

            return Ok(new { message = "Cookies gesetzt" });
        }

    }
}
