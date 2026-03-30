import { useCanvasAnimation } from '../../hooks/useCanvasAnimation';
import { useTelemetryStore } from '../../stores/telemetryStore';

interface N1GaugeProps {
  engine: 'left' | 'right';
}

export function N1Gauge({ engine }: N1GaugeProps) {
  const canvasRef = useCanvasAnimation((ctx, w, h) => {
    const state = useTelemetryStore.getState();
    const n1 = engine === 'left' ? state.n1L : state.n1R;
    const cx = w / 2;
    const cy = h * 0.55;
    const radius = Math.min(w, h) * 0.4;

    ctx.clearRect(0, 0, w, h);

    // Label
    ctx.fillStyle = '#888';
    ctx.font = '10px monospace';
    ctx.textAlign = 'center';
    ctx.fillText(`N1 ${engine === 'left' ? 'L' : 'R'}`, cx, 14);

    // Arc background
    const startAngle = (135 * Math.PI) / 180;
    const endAngle = (45 * Math.PI) / 180;
    ctx.strokeStyle = '#333';
    ctx.lineWidth = 6;
    ctx.beginPath();
    ctx.arc(cx, cy, radius, startAngle, endAngle);
    ctx.stroke();

    // Arc value
    const ratio = Math.min(n1 / 100, 1);
    const totalSweep = endAngle - startAngle + 2 * Math.PI;
    const valueAngle = startAngle + ratio * totalSweep;
    ctx.strokeStyle = n1 > 95 ? '#ff4444' : n1 > 80 ? '#ffaa00' : '#0f0';
    ctx.lineWidth = 6;
    ctx.beginPath();
    ctx.arc(cx, cy, radius, startAngle, valueAngle);
    ctx.stroke();

    // Digital value
    ctx.fillStyle = '#0f0';
    ctx.font = 'bold 18px monospace';
    ctx.textAlign = 'center';
    ctx.fillText(`${n1.toFixed(1)}`, cx, cy + 6);
    ctx.fillStyle = '#666';
    ctx.font = '9px monospace';
    ctx.fillText('%', cx, cy + 20);
  });

  return <canvas ref={canvasRef} className="w-full h-full" style={{ minHeight: '100px' }} />;
}
