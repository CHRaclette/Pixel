using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using PixelClients.Model;
using System.Text.Json;

namespace Backend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class PixelController : ControllerBase
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<PixelController> _logger;
        private readonly string _apiUrl;
        private const int BOARD_SIZE = 16;

        public PixelController(HttpClient httpClient, ILogger<PixelController> logger, IConfiguration configuration)
        {
            _httpClient = httpClient;
            _logger = logger;
            _apiUrl = configuration.GetValue<string>("ApiUrl");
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




        [HttpGet("Pixels-parallel")]
        public async Task<IActionResult> GetAllPixelsParallel()
        {

            var tasks = new List<Task<PixelData>>();

            for (int y = 0; y < BOARD_SIZE; y++)
            {
                for (int x = 0; x < BOARD_SIZE; x++)
                {
                    tasks.Add(FetchPixelWithRetry(y, x));
                }
            }
            var pixels = await Task.WhenAll(tasks);
            foreach (var pixel in pixels)
            {
                Console.WriteLine($"{pixel.Color.Red},{pixel.Color.Green},{pixel.Color.Blue}");
            }

            return Ok(new
            {
                method = "parallel",
                pixels
            });
        }

        private async Task<PixelData> FetchPixelWithRetry(int x, int y)
        {
            int maxRetries = 3;

            for (int attempt = 0; attempt < maxRetries; attempt++)
            {
                try
                {
                    var url = $"{_apiUrl}/api/color/{x}/{y}";
                    var response = await _httpClient.GetAsync(url);

                    if (response.IsSuccessStatusCode)
                    {
                        string body = await response.Content.ReadAsStringAsync();

                        var colorObj = JsonSerializer.Deserialize<Color>(body, new JsonSerializerOptions
                        {
                            PropertyNameCaseInsensitive = true
                        });

                        _logger.LogInformation($"Pixel ({x},{y}): Status {response.StatusCode}");

                        return new PixelData
                        {
                            X = x,
                            Y = y,
                            Color = colorObj ?? new Color { Red = 255, Green = 0, Blue = 255 },
                            StatusCode = (int)response.StatusCode,
                            Success = true
                        };
                    }
                    else
                    {
                        string errorBody = await response.Content.ReadAsStringAsync();
                        _logger.LogWarning($"Pixel ({x},{y}): Status {response.StatusCode}, Body: {errorBody}, Versuch {attempt + 1}/{maxRetries}");

                        if ((int)response.StatusCode == 429 || (int)response.StatusCode >= 500)
                        {
                            if (attempt < maxRetries - 1)
                            {
                                await Task.Delay(1000 * (attempt + 1));
                                continue;
                            }
                        }

                        _logger.LogError($"Pixel ({x},{y}): Dauerhafter Fehler - Status {response.StatusCode}, Body: {errorBody}");

                        return new PixelData
                        {
                            X = x,
                            Y = y,
                            Color = new Color { Red = 255, Green = 0, Blue = 255 },
                            StatusCode = (int)response.StatusCode,
                            ErrorMessage = $"Status: {response.StatusCode}, Body: {errorBody}",
                            Success = false
                        };
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError($"Pixel ({x},{y}): Exception - {ex.Message}, Versuch {attempt + 1}/{maxRetries}");

                    if (attempt < maxRetries - 1)
                    {
                        await Task.Delay(1000 * (attempt + 1));
                        continue;
                    }

                    return new PixelData
                    {
                        X = x,
                        Y = y,
                        Color = new Color { Red = 255, Green = 0, Blue = 255 },
                        StatusCode = 0,
                        ErrorMessage = ex.Message,
                        Success = false
                    };
                }
            }

            return new PixelData
            {
                X = x,
                Y = y,
                Color = new Color { Red = 255, Green = 0, Blue = 255 },
                StatusCode = 0,
                Success = false
            };
        }
    }
}
