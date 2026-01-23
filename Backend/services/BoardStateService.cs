using PixelClients.Model;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text.Json;

namespace Backend.Services
{
    public class BoardStateService : BackgroundService, IBoardStateService
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<BoardStateService> _logger;
        private readonly IConfiguration _configuration;
        private readonly string _apiUrl;
        private const int BOARD_SIZE = 16;

        private Color?[,] _pixelCache = new Color?[BOARD_SIZE, BOARD_SIZE];
        private readonly object _cacheLock = new object();

        public bool IsReady { get; private set; } = false;
        public DateTime LastUpdate { get; private set; } = DateTime.MinValue;

        public BoardStateService(
            HttpClient httpClient,
            ILogger<BoardStateService> logger,
            IConfiguration configuration)
        {
            _httpClient = httpClient;
            _logger = logger;
            _configuration = configuration;
            _apiUrl = configuration.GetValue<string>("ApiUrl") ?? throw new InvalidOperationException("ApiUrl not configured");

            _httpClient.Timeout = TimeSpan.FromMinutes(5);
        }

        public Color? Pixel(int x, int y)
        {
            if (x < 0 || x >= BOARD_SIZE || y < 0 || y >= BOARD_SIZE)
            {
                return null;
            }

            lock (_cacheLock)
            {
                return _pixelCache[x, y];
            }
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("BoardStateService starting...");

            try
            {
                await RefreshBoardState(stoppingToken);

                using PeriodicTimer timer = new(TimeSpan.FromSeconds(10));

                while (await timer.WaitForNextTickAsync(stoppingToken))
                {
                    await RefreshBoardState(stoppingToken);
                }
            }
            catch (OperationCanceledException)
            {
                _logger.LogInformation("BoardStateService is stopping (cancellation requested).");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error in BoardStateService");
                throw;
            }
        }

        private async Task RefreshBoardState(CancellationToken cancellationToken)
        {
            var stopwatch = Stopwatch.StartNew();
            _logger.LogInformation("Starting board refresh...");

            var pixels = new ConcurrentBag<(int x, int y, Color color)>();

            try
            {
                await Parallel.ForEachAsync(
                    Enumerable.Range(0, BOARD_SIZE * BOARD_SIZE),
                    new ParallelOptions
                    {
                        MaxDegreeOfParallelism = 20,
                        CancellationToken = cancellationToken
                    },
                    async (index, ct) =>
                    {
                        int y = index / BOARD_SIZE;
                        int x = index % BOARD_SIZE;

                        var color = await FetchPixelColor(x, y, ct);
                        if (color != null)
                        {
                            pixels.Add((x, y, color));
                        }
                    });

                lock (_cacheLock)
                {
                    foreach (var (x, y, color) in pixels)
                    {
                        _pixelCache[x, y] = color;
                    }
                }

                IsReady = true;
                LastUpdate = DateTime.UtcNow;
                stopwatch.Stop();

                _logger.LogInformation(
                    "Board refresh completed. Loaded {Count}/{Total} pixels in {ElapsedMs}ms",
                    pixels.Count,
                    BOARD_SIZE * BOARD_SIZE,
                    stopwatch.ElapsedMilliseconds);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                _logger.LogInformation("Board refresh cancelled");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error refreshing board state");
            }
        }

        private async Task<Color?> FetchPixelColor(int x, int y, CancellationToken cancellationToken)
        {
            int maxRetries = 3;

            for (int attempt = 0; attempt < maxRetries; attempt++)
            {
                try
                {
                    var url = $"{_apiUrl}/api/color/{x}/{y}";
                    using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                    cts.CancelAfter(TimeSpan.FromSeconds(15));

                    var response = await _httpClient.GetAsync(url, cts.Token);

                    if (response.IsSuccessStatusCode)
                    {
                        string body = await response.Content.ReadAsStringAsync(cancellationToken);
                        var color = JsonSerializer.Deserialize<Color>(body, new JsonSerializerOptions
                        {
                            PropertyNameCaseInsensitive = true
                        });

                        return color;
                    }
                    else if ((int)response.StatusCode == 429 || (int)response.StatusCode >= 500)
                    {
                        if (attempt < maxRetries - 1)
                        {
                            await Task.Delay(2000 * (attempt + 1), cancellationToken);
                            continue;
                        }
                    }
                }
                catch (TaskCanceledException)
                {
                    _logger.LogWarning("Timeout fetching pixel ({X},{Y}), attempt {Attempt}/{MaxRetries}", x, y, attempt + 1, maxRetries);

                    if (attempt < maxRetries - 1 && !cancellationToken.IsCancellationRequested)
                    {
                        await Task.Delay(2000 * (attempt + 1), cancellationToken);
                        continue;
                    }
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    if (attempt < maxRetries - 1)
                    {
                        await Task.Delay(2000 * (attempt + 1), cancellationToken);
                        continue;
                    }

                    _logger.LogError(ex, "Error fetching pixel ({X},{Y})", x, y);
                }
            }

            return null;
        }

        public override async Task StopAsync(CancellationToken cancellationToken)
        {
            _logger.LogInformation("BoardStateService is stopping.");
            await base.StopAsync(cancellationToken);
        }
    }
}
