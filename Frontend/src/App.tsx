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
  const [selectedTeam, setSelectedTeam] = useState<number>(1);
  const [message, setMessage] = useState<string>('');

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

  const handlePixelClick = async (x: number, y: number) => {
    try {
      setMessage(`Setze Pixel (${x}|${y}) für Team ${selectedTeam}...`);
      
      const response = await fetch('https://localhost:7234/api/color', {
        method: 'POST',
        headers: {
          'Content-Type': 'application/json',
        },
        body: JSON.stringify({
          x: x,
          y: y,
          team: selectedTeam
        })
      });

      if (response.ok) {
        const result = await response.json();
        setMessage(`✓ Pixel (${x}|${y}) erfolgreich gesetzt für Team ${selectedTeam}!`);
        console.log('Erfolg:', result);
        
        setTimeout(() => {
          fetchPixels();
        }, 1000);
      } else {
        setMessage(`✗ Fehler beim Setzen von Pixel (${x}|${y}): ${response.status}`);
      }
    } catch (err) {
      const errorMessage = err instanceof Error ? err.message : 'Unbekannter Fehler';
      setMessage(`✗ Fehler: ${errorMessage}`);
      console.error('Error:', err);
    }

    setTimeout(() => setMessage(''), 3000);
  };

  useEffect(() => {
    fetchPixels();
    
    const interval = setInterval(fetchPixels, 10000);
    return () => clearInterval(interval);
  }, []);

  if (loading) return <div>Lädt Pixel...</div>;
  if (error) return <div>Fehler: {error}</div>;

  return (
    <div>
      <h1>Pixelboard (16x16) - Interactive</h1>
      
      <div style={{ marginBottom: '20px', padding: '10px', background: '#f0f0f0', borderRadius: '5px' }}>
        <p><strong>Ladezeit:</strong> {loadTime.toFixed(2)} ms</p>
        <p><strong>Cache Alter:</strong> {cacheAge.toFixed(1)} Sekunden</p>
        <p><strong>Anzahl Pixel:</strong> {pixels.length}</p>
      </div>

      <div style={{ marginBottom: '20px', padding: '15px', background: '#e3f2fd', borderRadius: '5px' }}>
        <label htmlFor="team-select" style={{ marginRight: '10px', fontWeight: 'bold' }}>
          Team auswählen:
        </label>
        <select 
          id="team-select"
          value={selectedTeam} 
          onChange={(e) => setSelectedTeam(Number(e.target.value))}
          style={{ padding: '5px 10px', fontSize: '16px', borderRadius: '3px' }}
        >
          <option value={1}>Team 1</option>
          <option value={2}>Team 2</option>
          <option value={3}>Team 3</option>
          <option value={4}>Team 4</option>
          <option value={5}>Team 5</option>
        </select>
        <p style={{ marginTop: '10px', fontStyle: 'italic' }}>
          Klicke auf ein Pixel, um es für das ausgewählte Team zu setzen.
        </p>
        {message && (
          <p style={{ 
            marginTop: '10px', 
            padding: '8px', 
            background: message.includes('✓') ? '#4caf50' : '#f44336',
            color: 'white',
            borderRadius: '3px'
          }}>
            {message}
          </p>
        )}
      </div>

      <div className="board-container">
        {pixels.map((pixel, index) => (
          <div 
            key={index}
            onClick={() => handlePixelClick(pixel.x, pixel.y)}
            className="pixel"
            title={`Pixel (${pixel.x}|${pixel.y}) - Klicke zum Ändern`}
            style={{ 
              cursor: 'pointer',
              backgroundColor: `rgb(${pixel.color.red}, ${pixel.color.green}, ${pixel.color.blue})`,
              transition: 'transform 0.1s',
            }}
            onMouseEnter={(e) => {
              e.currentTarget.style.transform = 'scale(1.1)';
            }}
            onMouseLeave={(e) => {
              e.currentTarget.style.transform = 'scale(1)';
            }}
          />
        ))}
      </div>
    </div>
  );
} 

export default App;
