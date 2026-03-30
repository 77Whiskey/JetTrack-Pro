import { useTelemetryStore } from '../stores/telemetryStore';

export function Header() {
  const phase = useTelemetryStore((s) => s.phase);
  const wasmAlive = useTelemetryStore((s) => s.wasmAlive);
  const signalRConnected = useTelemetryStore((s) => s.signalRConnected);
  const simTime = useTelemetryStore((s) => s.simTime);

  const phaseColors: Record<string, string> = {
    Preflight: 'bg-gray-600',
    TaxiOut: 'bg-blue-600',
    TakeoffRoll: 'bg-orange-500',
    Climb: 'bg-green-600',
    Cruise: 'bg-sky-600',
    Descent: 'bg-yellow-600',
    Approach: 'bg-amber-500',
    Landing: 'bg-red-500',
    Rollout: 'bg-orange-600',
    TaxiIn: 'bg-blue-600',
  };

  return (
    <header className="flex items-center justify-between px-4 py-2 bg-gray-900 border-b border-gray-700">
      <div className="flex items-center gap-3">
        <span className={`px-3 py-1 rounded text-xs font-bold text-white ${phaseColors[phase] ?? 'bg-gray-600'}`}>
          {phase.replace(/([A-Z])/g, ' $1').trim().toUpperCase()}
        </span>
      </div>
      <div className="flex items-center gap-4 text-xs">
        <div className="flex items-center gap-1.5">
          <div className={`w-2 h-2 rounded-full ${wasmAlive ? 'bg-green-400' : 'bg-red-500 animate-pulse'}`} />
          <span className="text-gray-400">WASM</span>
        </div>
        <div className="flex items-center gap-1.5">
          <div className={`w-2 h-2 rounded-full ${signalRConnected ? 'bg-green-400' : 'bg-red-500 animate-pulse'}`} />
          <span className="text-gray-400">LINK</span>
        </div>
        <span className="text-gray-500 font-mono">{simTime.toFixed(1)}s</span>
      </div>
    </header>
  );
}
