using PixelClients.Model;

namespace Backend.Services
{
    public interface IBoardStateService
    {
        Color? Pixel(int x, int y);
        bool IsReady { get; }
        DateTime LastUpdate { get; }
    }
}
