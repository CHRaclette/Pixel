using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using PixelClients.Model;
using System.Text.Json;

namespace Backend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ColorController : ControllerBase
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<ColorController> _logger;
        private readonly string _apiUrl;
        private const int BOARD_SIZE = 16;

        public ColorController(HttpClient httpClient, ILogger<ColorController> logger, IConfiguration configuration)
        {
            _httpClient = httpClient;
            _logger = logger;
            _apiUrl = configuration.GetValue<string>("ApiUrl");
        }

   
        [HttpGet("{x}/{y}")]
        public async Task<IActionResult> GetColor(int x, int y)
        {
            try
            {
                var url = $"{_apiUrl}/api/color/{x}/{y}";
                var response = await _httpClient.GetAsync(url);

                if (response.IsSuccessStatusCode)
                {
                    string body = await response.Content.ReadAsStringAsync();
                    var color = JsonSerializer.Deserialize<Color>(body, new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true
                    });

                    return Ok(color);
                }
                else
                {
                    return StatusCode((int)response.StatusCode);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error getting color: {ex.Message}");
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpPost]
        public async Task<IActionResult> SetColor([FromBody] ColorRequest request)
        {
            try
            {
                var url = $"{_apiUrl}/api/color";

                var jsonContent = JsonSerializer.Serialize(new
                {
                    X = request.X,
                    Y = request.Y,
                    Team = request.Team
                });

                var content = new StringContent(jsonContent, System.Text.Encoding.UTF8, "application/json");

                var response = await _httpClient.PostAsync(url, content);

                if (response.IsSuccessStatusCode)
                {
                    var responseBody = await response.Content.ReadAsStringAsync();
                    return Ok(new { success = true, data = responseBody });
                }
                else
                {
                    var errorBody = await response.Content.ReadAsStringAsync();
                    _logger.LogError($"POST Error: {response.StatusCode}, {errorBody}");
                    return StatusCode((int)response.StatusCode, new { success = false, error = errorBody });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError($"Exception: {ex.Message}");
                return StatusCode(500, new { error = ex.Message });
            }
        }

            




        [HttpGet]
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
