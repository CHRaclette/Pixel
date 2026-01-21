import { useState, useEffect } from 'react';
import './App.css';

interface ColorData {
  red: number;
  green: number;
  blue: number;
}

interface PixelData {
  color: ColorData; 
  statusCode: number;
  success: boolean;
  errorMessage?: string;
}

interface ApiResponse {
  method: string;
  pixels: PixelData[];
}

function App() {
  const [pixels, setPixels] = useState<PixelData[]>([]);
  const [loading, setLoading] = useState<boolean>(true);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    const fetchPixels = async () => {
      try {
        setLoading(true);
        const response = await fetch('https://localhost:7234/api/pixel/Pixels-parallel');
        
        if (!response.ok) {
          throw new Error(`HTTP error! status: ${response.status}`);
        }
        
        const data: ApiResponse = await response.json();
        console.log('Alle Pixels:', data.pixels);  
        console.log('Erstes Pixel Color:', data.pixels[0].color);  
        setPixels(data.pixels);
        setLoading(false);
      } catch (err) {
        const errorMessage = err instanceof Error ? err.message : 'Unbekannter Fehler';
        setError(errorMessage);
        setLoading(false);
      }
    };

    fetchPixels();
  }, []);

  if (loading) return <div>Lädt Pixel...</div>;
  if (error) return <div>Fehler: {error}</div>;

  return (
    <div>
      <h1>Pixelboard (16x16)</h1>
      <div className="board-container">
        {pixels.map((pixel) => { 
          const red = pixel.color.red ?? 0;
          const green = pixel.color.green ?? 0;
          const blue = pixel.color.blue ?? 0;
          return (
            <div 
            className="pixel"
            style={{ 
              backgroundColor: `rgb(${red}, ${green}, ${blue})`
            }}
          />
          );
        })}
      </div>
    </div>
  
  );
} 

export default App;
