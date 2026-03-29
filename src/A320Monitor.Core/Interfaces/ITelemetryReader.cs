using A320Monitor.Core.Models;

namespace A320Monitor.Core.Interfaces;

public interface ITelemetryReader : IDisposable
{
    /// <summary>
    /// Attempts to read and validate the next telemetry frame.
    /// Returns null if the frame is invalid, stale, or unavailable.
    /// </summary>
    (TelemetryHeader Header, TelemetryPayload Payload)? ReadFrame();

    /// <summary>
    /// Raised when the WASM module appears stalled (no new frames for 200ms).
    /// </summary>
    event Action? WasmStalled;

    /// <summary>
    /// Number of frames that failed validation since last reset.
    /// </summary>
    long ErrorCount { get; }
}
