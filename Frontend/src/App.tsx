import { useState, useEffect } from 'react';
import './App.css';

interface PixelData {
  x: number;
  y: number;
  color: {
    red: number;
    green: number;
    blue: number;
  };
  statusCode: number;
  success: boolean;
  errorMessage?: string;
}

interface ApiResponse {
  method: string;
  pixels: PixelData[];
  durationMs: number;
  lastUpdate?: string;
  cacheAge?: number;
}

function App() {
  const [pixels, setPixels] = useState<PixelData[]>([]);
  const [loading, setLoading] = useState<boolean>(true);
  const [error, setError] = useState<string | null>(null);
  const [loadTime, setLoadTime] = useState<number>(0);
  const [cacheAge, setCacheAge] = useState<number>(0);

  useEffect(() => {
    const fetchPixels = async () => {
      try {
        setLoading(true);
        const startTime = performance.now();
        
        const response = await fetch('https://localhost:7234/api/color/cached');
        
        if (!response.ok) {
          throw new Error(`HTTP error! status: ${response.status}`);
        }
        
        const data: ApiResponse = await response.json();
        const endTime = performance.now();
        const totalTime = endTime - startTime;
        
        console.log('API Dauer:', data.durationMs, 'ms');
        console.log('Totale Wartezeit:', totalTime.toFixed(2), 'ms');
        console.log('Cache Alter:', data.cacheAge, 'Sekunden');
        
        setPixels(data.pixels);
        setLoadTime(totalTime);
        setCacheAge(data.cacheAge || 0);
        setLoading(false);
      } catch (err) {
        const errorMessage = err instanceof Error ? err.message : 'Unbekannter Fehler';
        setError(errorMessage);
        setLoading(false);
      }
    };

    fetchPixels();
    
    const interval = setInterval(fetchPixels, 10000);
    return () => clearInterval(interval);
  }, []);

  if (loading) return <div>Lädt Pixel...</div>;
  if (error) return <div>Fehler: {error}</div>;

  return (
    <div>
      <h1>Pixelboard (16x16) - Cached Version</h1>
      <div style={{ marginBottom: '20px', padding: '10px', background: '#f0f0f0', borderRadius: '5px' }}>
        <p><strong>Ladezeit:</strong> {loadTime.toFixed(2)} ms</p>
        <p><strong>Cache Alter:</strong> {cacheAge.toFixed(1)} Sekunden</p>
        <p><strong>Anzahl Pixel:</strong> {pixels.length}</p>
      </div>
      <div className="board-container">
        {pixels.map((pixel, index) => (
          <div 
            key={index}
            onClick={() => console.log(pixel.color)}
            className="pixel"
            style={{ 
              cursor: 'pointer',
              backgroundColor: `rgb(${pixel.color.red}, ${pixel.color.green}, ${pixel.color.blue})`
            }}
          />
        ))}
      </div>
    </div>
  );
} 

export default App;
