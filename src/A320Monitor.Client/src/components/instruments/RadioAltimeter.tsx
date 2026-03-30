import { useCanvasAnimation } from '../../hooks/useCanvasAnimation';
import { useTelemetryStore } from '../../stores/telemetryStore';

export function RadioAltimeter() {
  const canvasRef = useCanvasAnimation((ctx, w, h) => {
    const ra = useTelemetryStore.getState().ra;
    const flash = ra < 500 && ra > 0 && Math.floor(Date.now() / 500) % 2 === 0;

    ctx.clearRect(0, 0, w, h);
    ctx.fillStyle = '#1a1a2e';
    ctx.fillRect(0, 0, w, h);

    // Label
    ctx.fillStyle = '#888';
    ctx.font = '10px monospace';
    ctx.textAlign = 'center';
    ctx.fillText('RADIO ALT', w / 2, 16);

    // Value
    const color = ra < 200 ? '#ff4444' : ra < 500 ? '#ffaa00' : '#0f0';
    ctx.fillStyle = flash ? '#ff0000' : color;
    ctx.font = 'bold 28px monospace';
    ctx.textAlign = 'center';
    ctx.fillText(`${Math.round(ra)}`, w / 2, h / 2 + 10);

    // Unit
    ctx.fillStyle = '#666';
    ctx.font = '10px monospace';
    ctx.fillText('FT', w / 2, h - 8);

    // Border when below 500ft
    if (ra < 500 && ra > 0) {
      ctx.strokeStyle = '#ffaa00';
      ctx.lineWidth = 2;
      ctx.strokeRect(1, 1, w - 2, h - 2);
    }
  });

  return <canvas ref={canvasRef} className="w-full h-full" style={{ minHeight: '80px' }} />;
}
