using Backend.Services;
using Microsoft.AspNetCore.Mvc;
using PixelClients.Model;
using System.Collections.Concurrent;
using System.Diagnostics;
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
        private readonly IBoardStateService _boardStateService;
        private const int BOARD_SIZE = 16;

        public ColorController(
            HttpClient httpClient,
            ILogger<ColorController> logger,
            IConfiguration configuration,
            IBoardStateService boardStateService)
        {
            _httpClient = httpClient;
            _logger = logger;
            _apiUrl = configuration.GetValue<string>("ApiUrl");
            _boardStateService = boardStateService;
        }

        [HttpGet("cached")]
        public IActionResult GetAllPixelsCached()
        {
            var stopwatch = Stopwatch.StartNew();

            if (!_boardStateService.IsReady)
            {
                return StatusCode(503, new
                {
                    error = "Board cache is not ready yet. Please try again in a few seconds."
                });
            }

            var pixels = new List<PixelData>();

            for (int y = 0; y < BOARD_SIZE; y++)
            {
                for (int x = 0; x < BOARD_SIZE; x++)
                {
                    var color = _boardStateService.Pixel(x, y);
                    pixels.Add(new PixelData
                    {
                        X = x,
                        Y = y,
                        Color = color ?? new Color { Red = 255, Green = 0, Blue = 255 },
                        StatusCode = color != null ? 200 : 0,
                        Success = color != null
                    });
                }
            }

            stopwatch.Stop();
            _logger.LogInformation("GetAllPixelsCached took {Elapsed}ms", stopwatch.ElapsedMilliseconds);

            return Ok(new
            {
                method = "cached",
                pixels = pixels,
                durationMs = stopwatch.ElapsedMilliseconds,
                lastUpdate = _boardStateService.LastUpdate,
                cacheAge = (DateTime.UtcNow - _boardStateService.LastUpdate).TotalSeconds
            });
        }

        [HttpGet("{x}/{y}")]
        public async Task<IActionResult> GetColor(int x, int y)
        {
            var stopwatch = Stopwatch.StartNew();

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

                    stopwatch.Stop();
                    _logger.LogInformation("Single pixel request took {Elapsed}ms", stopwatch.ElapsedMilliseconds);

                    return Ok(new
                    {
                        color = color,
                        durationMs = stopwatch.ElapsedMilliseconds
                    });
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
                _logger.LogInformation($"Setting pixel ({request.X}|{request.Y}) for team {request.Team}");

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
                    _logger.LogInformation($"Successfully set pixel ({request.X}|{request.Y}) for team {request.Team}");

                    return Ok(new
                    {
                        success = true,
                        message = $"Pixel ({request.X}|{request.Y}) wurde für Team {request.Team} gesetzt",
                        data = responseBody
                    });
                }
                else
                {
                    var errorBody = await response.Content.ReadAsStringAsync();
                    _logger.LogError($"POST Error: {response.StatusCode}, {errorBody}");
                    return StatusCode((int)response.StatusCode, new
                    {
                        success = false,
                        error = errorBody,
                        message = $"Fehler beim Setzen des Pixels: {response.StatusCode}"
                    });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError($"Exception in SetColor: {ex.Message}");
                return StatusCode(500, new
                {
                    success = false,
                    error = ex.Message,
                    message = "Interner Server-Fehler"
                });
            }
        }

        [HttpGet("set2")]
        public async Task<IActionResult> TestSetPixel()
        {
            try
            {
                var request = new ColorRequest
                {
                    X = 2,
                    Y = 2,
                    Team = 2
                };

                var result = await SetColor(request);
                return Ok(new { message = "Pixel (2|2) wurde für Team 2 gesetzt", result });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpGet("test-remote")]
        public async Task<IActionResult> TestRemoteAPI()
        {
            try
            {
                var remoteUrl = "https://edu.jakobmeier.ch/api/color/0/0";

                _logger.LogInformation($"Testing remote API: {remoteUrl}");

                var response = await _httpClient.GetAsync(remoteUrl);
                var body = await response.Content.ReadAsStringAsync();

                return Ok(new
                {
                    success = response.IsSuccessStatusCode,
                    statusCode = (int)response.StatusCode,
                    url = remoteUrl,
                    response = body,
                    headers = response.Headers.ToString()
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpPost("set-remote")]
        public async Task<IActionResult> SetRemotePixel([FromBody] ColorRequest request)
        {
            try
            {
                var remoteUrl = "https://edu.jakobmeier.ch/api/color";

                _logger.LogInformation($"Setting remote pixel ({request.X}|{request.Y}) for team {request.Team}");

                var jsonContent = JsonSerializer.Serialize(new
                {
                    X = request.X,
                    Y = request.Y,
                    Team = request.Team
                });

                var content = new StringContent(jsonContent, System.Text.Encoding.UTF8, "application/json");
                var response = await _httpClient.PostAsync(remoteUrl, content);
                var responseBody = await response.Content.ReadAsStringAsync();

                return Ok(new
                {
                    success = response.IsSuccessStatusCode,
                    statusCode = (int)response.StatusCode,
                    url = remoteUrl,
                    request = new { request.X, request.Y, request.Team },
                    response = responseBody,
                    message = response.IsSuccessStatusCode
                        ? "Remote Pixel erfolgreich gesetzt"
                        : "Fehler beim Setzen des Remote Pixels"
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    error = ex.Message
                });
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetAllPixelsOptimized()
        {
            var stopwatch = Stopwatch.StartNew();
            var pixels = new ConcurrentBag<PixelData>();

            await Parallel.ForEachAsync(
                Enumerable.Range(0, BOARD_SIZE * BOARD_SIZE),
                new ParallelOptions
                {
                    MaxDegreeOfParallelism = 100
                },
                async (index, cancellationToken) =>
                {
                    int y = index / BOARD_SIZE;
                    int x = index % BOARD_SIZE;

                    var pixelData = await FetchPixelOptimized(x, y);
                    pixels.Add(pixelData);
                });

            stopwatch.Stop();
            _logger.LogInformation("GetAllPixelsOptimized took {Elapsed}ms", stopwatch.ElapsedMilliseconds);

            return Ok(new
            {
                method = "optimized",
                pixels = pixels.OrderBy(p => p.Y).ThenBy(p => p.X),
                durationMs = stopwatch.ElapsedMilliseconds
            });
        }

        private async Task<PixelData> FetchPixelOptimized(int x, int y)
        {
            try
            {
                var url = $"{_apiUrl}/api/color/{x}/{y}";

                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
                var response = await _httpClient.GetAsync(url, cts.Token);

                if (response.IsSuccessStatusCode)
                {
                    string body = await response.Content.ReadAsStringAsync();
                    var colorObj = JsonSerializer.Deserialize<Color>(body, new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true
                    });

                    return new PixelData
                    {
                        X = x,
                        Y = y,
                        Color = colorObj ?? new Color { Red = 255, Green = 0, Blue = 255 },
                        StatusCode = (int)response.StatusCode,
                        Success = true
                    };
                }

                return new PixelData
                {
                    X = x,
                    Y = y,
                    Color = new Color { Red = 255, Green = 0, Blue = 255 },
                    StatusCode = (int)response.StatusCode,
                    Success = false
                };
            }
            catch (Exception ex)
            {
                _logger.LogError($"Pixel ({x},{y}): {ex.Message}");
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
}
