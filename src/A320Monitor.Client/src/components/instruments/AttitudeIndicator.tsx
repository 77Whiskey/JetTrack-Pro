import { useCanvasAnimation } from '../../hooks/useCanvasAnimation';
import { useTelemetryStore } from '../../stores/telemetryStore';

export function AttitudeIndicator() {
  const canvasRef = useCanvasAnimation((ctx, w, h) => {
    const pitch = useTelemetryStore.getState().pitch;
    const bank = useTelemetryStore.getState().bank;
    const cx = w / 2;
    const cy = h / 2;
    const radius = Math.min(w, h) / 2 - 4;
    const pitchScale = radius / 30; // 30 degrees visible range

    ctx.clearRect(0, 0, w, h);
    ctx.save();
    ctx.translate(cx, cy);
    ctx.rotate((-bank * Math.PI) / 180);

    // Sky
    ctx.fillStyle = '#1a4d8f';
    ctx.fillRect(-radius, -radius + pitch * pitchScale, radius * 2, radius);

    // Ground
    ctx.fillStyle = '#5c3d1a';
    ctx.fillRect(-radius, pitch * pitchScale, radius * 2, radius);

    // Horizon line
    ctx.strokeStyle = '#fff';
    ctx.lineWidth = 2;
    ctx.beginPath();
    ctx.moveTo(-radius, pitch * pitchScale);
    ctx.lineTo(radius, pitch * pitchScale);
    ctx.stroke();

    // Pitch ladder (every 5 degrees)
    ctx.strokeStyle = '#ffffffaa';
    ctx.lineWidth = 1;
    ctx.font = '10px monospace';
    ctx.fillStyle = '#ffffffcc';
    ctx.textAlign = 'center';
    for (let deg = -20; deg <= 20; deg += 5) {
      if (deg === 0) continue;
      const y = pitch * pitchScale - deg * pitchScale;
      const lineW = deg % 10 === 0 ? 40 : 20;
      ctx.beginPath();
      ctx.moveTo(-lineW, y);
      ctx.lineTo(lineW, y);
      ctx.stroke();
      if (deg % 10 === 0) {
        ctx.fillText(`${Math.abs(deg)}`, -lineW - 14, y + 3);
        ctx.fillText(`${Math.abs(deg)}`, lineW + 14, y + 3);
      }
    }

    ctx.restore();

    // Aircraft reference (fixed)
    ctx.strokeStyle = '#ffcc00';
    ctx.lineWidth = 3;
    ctx.beginPath();
    ctx.moveTo(cx - 50, cy);
    ctx.lineTo(cx - 15, cy);
    ctx.lineTo(cx - 10, cy + 8);
    ctx.stroke();
    ctx.beginPath();
    ctx.moveTo(cx + 50, cy);
    ctx.lineTo(cx + 15, cy);
    ctx.lineTo(cx + 10, cy + 8);
    ctx.stroke();

    // Center dot
    ctx.fillStyle = '#ffcc00';
    ctx.beginPath();
    ctx.arc(cx, cy, 3, 0, Math.PI * 2);
    ctx.fill();

    // Circular mask
    ctx.globalCompositeOperation = 'destination-in';
    ctx.beginPath();
    ctx.arc(cx, cy, radius, 0, Math.PI * 2);
    ctx.fill();
    ctx.globalCompositeOperation = 'source-over';

    // Border
    ctx.strokeStyle = '#333';
    ctx.lineWidth = 2;
    ctx.beginPath();
    ctx.arc(cx, cy, radius, 0, Math.PI * 2);
    ctx.stroke();
  });

  return (
    <canvas
      ref={canvasRef}
      className="w-full h-full"
      style={{ minHeight: '200px' }}
    />
  );
}
