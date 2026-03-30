import { useCanvasAnimation } from '../../hooks/useCanvasAnimation';
import { useTelemetryStore } from '../../stores/telemetryStore';

export function AirspeedTape() {
  const canvasRef = useCanvasAnimation((ctx, w, h) => {
    const ias = useTelemetryStore.getState().ias;
    const pixPerKt = h / 60; // 60kt visible range

    ctx.clearRect(0, 0, w, h);
    ctx.fillStyle = '#1a1a2e';
    ctx.fillRect(0, 0, w, h);

    // Tape
    ctx.strokeStyle = '#555';
    ctx.fillStyle = '#ccc';
    ctx.font = '12px monospace';
    ctx.textAlign = 'right';
    const startKt = Math.floor(ias - 30);
    const endKt = Math.ceil(ias + 30);
    for (let kt = startKt; kt <= endKt; kt++) {
      const y = h / 2 - (kt - ias) * pixPerKt;
      if (kt % 10 === 0) {
        ctx.lineWidth = 1;
        ctx.beginPath();
        ctx.moveTo(w - 10, y);
        ctx.lineTo(w, y);
        ctx.stroke();
        ctx.fillText(`${kt}`, w - 14, y + 4);
      } else if (kt % 5 === 0) {
        ctx.beginPath();
        ctx.moveTo(w - 6, y);
        ctx.lineTo(w, y);
        ctx.stroke();
      }
    }

    // Current value box
    ctx.fillStyle = '#000';
    ctx.fillRect(0, h / 2 - 12, w - 4, 24);
    ctx.strokeStyle = '#ffcc00';
    ctx.lineWidth = 2;
    ctx.strokeRect(0, h / 2 - 12, w - 4, 24);
    ctx.fillStyle = '#0f0';
    ctx.font = 'bold 16px monospace';
    ctx.textAlign = 'center';
    ctx.fillText(`${Math.round(ias)}`, (w - 4) / 2, h / 2 + 5);
  });

  return <canvas ref={canvasRef} className="w-full h-full" style={{ minWidth: '80px' }} />;
}
