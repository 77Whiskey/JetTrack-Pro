using A320Monitor.Core.Models;
using A320Monitor.IPC;
using FluentAssertions;

namespace A320Monitor.Tests.IPC;

public class FrameValidationTests : IDisposable
{
    private readonly string _filePath;

    public FrameValidationTests()
    {
        _filePath = Path.Combine(Path.GetTempPath(), $"telemetry_test_{Guid.NewGuid()}.bin");
    }

    public void Dispose()
    {
        if (File.Exists(_filePath)) File.Delete(_filePath);
    }

    [Fact]
    public void ReadFrame_ValidFrame_ReturnsData()
    {
        var injector = new MockTelemetryInjector(_filePath);
        injector.WithPitch(5.0f).WithAltitude(3000f).Write();

        using var reader = new MemoryMappedTelemetryReader(_filePath);
        var result = reader.ReadFrame();

        result.Should().NotBeNull();
        result!.Value.Payload.PitchAngle.Should().Be(5.0f);
        result!.Value.Payload.BaroAltitude.Should().Be(3000f);
    }

    [Fact]
    public void ReadFrame_CorruptedCrc_ReturnsNull()
    {
        var injector = new MockTelemetryInjector(_filePath);
        injector.Write();

        // Corrupt the CRC footer
        var bytes = File.ReadAllBytes(_filePath);
        bytes[528] ^= 0xFF;
        File.WriteAllBytes(_filePath, bytes);

        using var reader = new MemoryMappedTelemetryReader(_filePath);
        var result = reader.ReadFrame();

        result.Should().BeNull();
        reader.ErrorCount.Should().Be(1);
    }

    [Fact]
    public void ReadFrame_InvalidMagicBytes_ReturnsNull()
    {
        var injector = new MockTelemetryInjector(_filePath);
        injector.Write();

        var bytes = File.ReadAllBytes(_filePath);
        bytes[0] = 0x00; // corrupt magic
        // Recompute CRC with corrupted magic
        var crc = A320Monitor.Core.Crc32.Compute(bytes, 0, 528);
        BitConverter.GetBytes(crc).CopyTo(bytes, 528);
        File.WriteAllBytes(_filePath, bytes);

        using var reader = new MemoryMappedTelemetryReader(_filePath);
        var result = reader.ReadFrame();

        result.Should().BeNull();
    }

    [Fact]
    public void ReadFrame_StaleFrame_ReturnsNull()
    {
        var injector = new MockTelemetryInjector(_filePath);
        injector.Write(); // seq 1

        using var reader = new MemoryMappedTelemetryReader(_filePath);
        reader.ReadFrame(); // reads seq 1
        var result = reader.ReadFrame(); // same seq 1 again = stale

        result.Should().BeNull();
    }

    [Fact]
    public void ReadFrame_NewFrame_ReturnsData()
    {
        var injector = new MockTelemetryInjector(_filePath);
        injector.Write(); // seq 1

        using var reader = new MemoryMappedTelemetryReader(_filePath);
        reader.ReadFrame(); // reads seq 1

        injector.WithPitch(10f).Write(); // seq 2
        var result = reader.ReadFrame();

        result.Should().NotBeNull();
        result!.Value.Payload.PitchAngle.Should().Be(10f);
    }
}
