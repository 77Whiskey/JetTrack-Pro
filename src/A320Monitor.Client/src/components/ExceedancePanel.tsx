import { useTelemetryStore } from '../stores/telemetryStore';

export function ExceedancePanel() {
  const exceedances = useTelemetryStore((s) => s.exceedances);

  return (
    <div className="flex flex-col h-full bg-gray-900 border-l border-gray-700">
      <div className="px-3 py-2 border-b border-gray-700">
        <span className="text-xs font-bold text-gray-400 uppercase tracking-wider">Exceedances</span>
      </div>
      <div className="flex-1 overflow-y-auto">
        {exceedances.length === 0 && (
          <div className="p-4 text-center text-gray-600 text-xs">No exceedances</div>
        )}
        {exceedances.map((e, i) => (
          <div
            key={`${e.timestamp}-${i}`}
            className={`px-3 py-2 border-b border-gray-800 ${
              e.severity === 'Warning'
                ? 'bg-red-950 border-l-4 border-l-red-500'
                : 'bg-amber-950 border-l-4 border-l-amber-500'
            }`}
          >
            <div className="flex items-center justify-between">
              <span
                className={`text-xs font-bold ${
                  e.severity === 'Warning' ? 'text-red-400' : 'text-amber-400'
                }`}
              >
                [{e.severity.toUpperCase()}] {e.parameter}
              </span>
            </div>
            <div className="text-xs text-gray-400 mt-0.5">
              {e.value.toFixed(1)} (limit: {e.threshold.toFixed(1)}) &middot; {e.phase}
            </div>
            <div className="text-xs text-gray-600">
              {new Date(e.timestamp).toLocaleTimeString('en-GB', { hour12: false })} UTC
            </div>
          </div>
        ))}
      </div>
    </div>
  );
}
