import { useTelemetryStore } from '../stores/telemetryStore';
import { N1Gauge } from './instruments/N1Gauge';

export function StatusBar() {
  const throttleL = useTelemetryStore((s) => s.throttleL);
  const throttleR = useTelemetryStore((s) => s.throttleR);
  const gearLever = useTelemetryStore((s) => s.gearLever);
  const wow = useTelemetryStore((s) => s.wow);

  return (
    <footer className="flex items-center justify-between px-4 py-2 bg-gray-900 border-t border-gray-700">
      <div className="flex items-center gap-4 text-xs">
        <div className="text-gray-400">
          THR L: <span className="text-green-400 font-mono">{(throttleL * 100).toFixed(0)}%</span>
        </div>
        <div className="text-gray-400">
          THR R: <span className="text-green-400 font-mono">{(throttleR * 100).toFixed(0)}%</span>
        </div>
        <div className="text-gray-400">
          GEAR: <span className={`font-mono ${gearLever > 0.5 ? 'text-green-400' : 'text-gray-500'}`}>
            {gearLever > 0.5 ? 'DN' : 'UP'}
          </span>
        </div>
        <div className="text-gray-400">
          GND: <span className={`font-mono ${wow ? 'text-green-400' : 'text-gray-500'}`}>
            {wow ? 'WOW' : 'AIR'}
          </span>
        </div>
      </div>
      <div className="flex items-center gap-2" style={{ height: '50px', width: '180px' }}>
        <N1Gauge engine="left" />
        <N1Gauge engine="right" />
      </div>
    </footer>
  );
}
