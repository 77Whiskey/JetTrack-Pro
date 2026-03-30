import { useCanvasAnimation } from '../../hooks/useCanvasAnimation';
import { useTelemetryStore } from '../../stores/telemetryStore';

export function VerticalSpeedGauge() {
  const canvasRef = useCanvasAnimation((ctx, w, h) => {
    const vs = useTelemetryStore.getState().vs;
    const cx = w / 2;
    const cy = h / 2;
    const radius = Math.min(w, h) / 2 - 8;

    ctx.clearRect(0, 0, w, h);
    ctx.fillStyle = '#1a1a2e';
    ctx.beginPath();
    ctx.arc(cx, cy, radius, 0, Math.PI * 2);
    ctx.fill();

    // Scale markings (arc from -150deg to +150deg, covering -6000 to +6000 fpm)
    const maxFpm = 6000;
    const startAngle = (210 * Math.PI) / 180;
    const endAngle = (-30 * Math.PI) / 180;
    const totalAngle = endAngle - startAngle + 2 * Math.PI;

    ctx.strokeStyle = '#555';
    ctx.fillStyle = '#ccc';
    ctx.font = '10px monospace';
    ctx.textAlign = 'center';

    for (let fpm = -6000; fpm <= 6000; fpm += 1000) {
      const ratio = (fpm + maxFpm) / (2 * maxFpm);
      const angle = startAngle + ratio * totalAngle;
      const inner = radius - 12;
      const outer = radius - 4;
      ctx.lineWidth = fpm % 2000 === 0 ? 2 : 1;
      ctx.beginPath();
      ctx.moveTo(cx + inner * Math.cos(angle), cy + inner * Math.sin(angle));
      ctx.lineTo(cx + outer * Math.cos(angle), cy + outer * Math.sin(angle));
      ctx.stroke();
    }

    // Needle
    const clampedVs = Math.max(-maxFpm, Math.min(maxFpm, vs));
    const needleRatio = (clampedVs + maxFpm) / (2 * maxFpm);
    const needleAngle = startAngle + needleRatio * totalAngle;
    ctx.strokeStyle = vs > 0 ? '#0f0' : vs < -1000 ? '#ff4444' : '#fff';
    ctx.lineWidth = 2;
    ctx.beginPath();
    ctx.moveTo(cx, cy);
    ctx.lineTo(cx + (radius - 16) * Math.cos(needleAngle), cy + (radius - 16) * Math.sin(needleAngle));
    ctx.stroke();

    // Digital readout
    ctx.fillStyle = '#0f0';
    ctx.font = 'bold 14px monospace';
    ctx.textAlign = 'center';
    ctx.fillText(`${Math.round(vs)}`, cx, cy + radius * 0.35);
    ctx.fillStyle = '#888';
    ctx.font = '9px monospace';
    ctx.fillText('FPM', cx, cy + radius * 0.5);

    // Border
    ctx.strokeStyle = '#333';
    ctx.lineWidth = 2;
    ctx.beginPath();
    ctx.arc(cx, cy, radius, 0, Math.PI * 2);
    ctx.stroke();
  });

  return <canvas ref={canvasRef} className="w-full h-full" style={{ minHeight: '120px' }} />;
}
