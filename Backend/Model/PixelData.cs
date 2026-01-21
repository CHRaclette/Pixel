namespace PixelClients.Model
{
    public class PixelData
    {
        public int X { get; set; }
        public int Y { get; set; }
        public Color Color { get; set; }  
        public int StatusCode { get; set; }
        public bool Success { get; set; }
        public string? ErrorMessage { get; set; }
    }
}
