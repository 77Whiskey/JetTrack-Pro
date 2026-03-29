using A320Monitor.Core;
using A320Monitor.Core.Interfaces;
using A320Monitor.Core.Models;

namespace A320Monitor.IPC;

public class MemoryMappedTelemetryReader : ITelemetryReader
{
    private readonly string _filePath;
    private ulong _lastSequenceId;
    private int _stalePollCount;

    public long ErrorCount { get; private set; }
    public event Action? WasmStalled;

    public MemoryMappedTelemetryReader(string filePath)
    {
        _filePath = filePath;
    }

    public (TelemetryHeader Header, TelemetryPayload Payload)? ReadFrame()
    {
        try
        {
            var buffer = File.ReadAllBytes(_filePath);
            if (buffer.Length < TelemetryFrame.FrameSize)
            {
                ErrorCount++;
                return null;
            }

            // Step 1: Validate magic bytes
            var (header, payload, storedCrc) = TelemetryFrame.Deserialize(buffer);
            if (!header.HasValidMagic())
            {
                ErrorCount++;
                return null;
            }

            // Step 2: Validate CRC32
            if (!TelemetryFrame.ValidateCrc(buffer))
            {
                ErrorCount++;
                return null;
            }

            // Step 3: Check for stale data
            if (header.FrameSequenceId <= _lastSequenceId)
            {
                _stalePollCount++;
                if (_stalePollCount >= 4) // 200ms at 20Hz
                    WasmStalled?.Invoke();
                return null;
            }

            _stalePollCount = 0;
            _lastSequenceId = header.FrameSequenceId;
            return (header, payload);
        }
        catch (IOException)
        {
            ErrorCount++;
            return null;
        }
    }

    public void Dispose()
    {
        // No unmanaged resources to clean up for file-based reading
    }
}
