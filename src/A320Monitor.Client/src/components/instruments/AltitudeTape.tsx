import { useCanvasAnimation } from '../../hooks/useCanvasAnimation';
import { useTelemetryStore } from '../../stores/telemetryStore';

export function AltitudeTape() {
  const canvasRef = useCanvasAnimation((ctx, w, h) => {
    const alt = useTelemetryStore.getState().altitude;
    const fcuAlt = useTelemetryStore.getState().fcuAlt;
    const pixPerFt = h / 1000; // 1000ft visible range

    ctx.clearRect(0, 0, w, h);
    ctx.fillStyle = '#1a1a2e';
    ctx.fillRect(0, 0, w, h);

    // Tape
    ctx.strokeStyle = '#555';
    ctx.fillStyle = '#ccc';
    ctx.font = '12px monospace';
    ctx.textAlign = 'left';
    const start = Math.floor((alt - 500) / 100) * 100;
    const end = Math.ceil((alt + 500) / 100) * 100;
    for (let ft = start; ft <= end; ft += 100) {
      const y = h / 2 - (ft - alt) * pixPerFt;
      ctx.lineWidth = 1;
      ctx.beginPath();
      ctx.moveTo(0, y);
      ctx.lineTo(8, y);
      ctx.stroke();
      if (ft % 500 === 0) {
        ctx.fillText(`${ft}`, 12, y + 4);
      }
    }

    // FCU altitude bug
    const bugY = h / 2 - (fcuAlt - alt) * pixPerFt;
    if (bugY > 0 && bugY < h) {
      ctx.fillStyle = '#00bfff';
      ctx.beginPath();
      ctx.moveTo(0, bugY);
      ctx.lineTo(8, bugY - 6);
      ctx.lineTo(8, bugY + 6);
      ctx.fill();
    }

    // Current value box
    ctx.fillStyle = '#000';
    ctx.fillRect(4, h / 2 - 12, w - 4, 24);
    ctx.strokeStyle = '#ffcc00';
    ctx.lineWidth = 2;
    ctx.strokeRect(4, h / 2 - 12, w - 4, 24);
    ctx.fillStyle = '#0f0';
    ctx.font = 'bold 14px monospace';
    ctx.textAlign = 'center';
    ctx.fillText(`${Math.round(alt)}`, w / 2 + 2, h / 2 + 5);
  });

  return <canvas ref={canvasRef} className="w-full h-full" style={{ minWidth: '90px' }} />;
}
