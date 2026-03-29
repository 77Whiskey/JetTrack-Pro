using A320Monitor.IPC;
using FluentAssertions;

namespace A320Monitor.Tests.IPC;

public class StaleDetectionTests : IDisposable
{
    private readonly string _filePath;

    public StaleDetectionTests()
    {
        _filePath = Path.Combine(Path.GetTempPath(), $"telemetry_test_{Guid.NewGuid()}.bin");
    }

    public void Dispose()
    {
        if (File.Exists(_filePath)) File.Delete(_filePath);
    }

    [Fact]
    public void WasmStalled_FiresAfter4ConsecutiveStaleReads()
    {
        var injector = new MockTelemetryInjector(_filePath);
        injector.Write(); // seq 1

        using var reader = new MemoryMappedTelemetryReader(_filePath);
        bool stalledFired = false;
        reader.WasmStalled += () => stalledFired = true;

        reader.ReadFrame(); // consumes seq 1, returns data

        // 4 consecutive stale reads (same seq 1)
        reader.ReadFrame(); // stale 1
        reader.ReadFrame(); // stale 2
        reader.ReadFrame(); // stale 3
        stalledFired.Should().BeFalse();

        reader.ReadFrame(); // stale 4 — should fire
        stalledFired.Should().BeTrue();
    }

    [Fact]
    public void WasmStalled_ResetsOnNewFrame()
    {
        var injector = new MockTelemetryInjector(_filePath);
        injector.Write(); // seq 1

        using var reader = new MemoryMappedTelemetryReader(_filePath);
        int stalledCount = 0;
        reader.WasmStalled += () => stalledCount++;

        reader.ReadFrame(); // consumes seq 1

        // 3 stale reads
        reader.ReadFrame();
        reader.ReadFrame();
        reader.ReadFrame();

        // New frame arrives — resets counter
        injector.Write(); // seq 2
        reader.ReadFrame();

        // 3 more stale reads — should NOT trigger (counter was reset)
        reader.ReadFrame();
        reader.ReadFrame();
        reader.ReadFrame();

        stalledCount.Should().Be(0);
    }
}
