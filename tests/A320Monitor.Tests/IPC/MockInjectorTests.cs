using A320Monitor.Core;
using A320Monitor.Core.Models;
using A320Monitor.IPC;
using FluentAssertions;

namespace A320Monitor.Tests.IPC;

public class MockInjectorTests : IDisposable
{
    private readonly string _filePath;

    public MockInjectorTests()
    {
        _filePath = Path.Combine(Path.GetTempPath(), $"telemetry_test_{Guid.NewGuid()}.bin");
    }

    public void Dispose()
    {
        if (File.Exists(_filePath)) File.Delete(_filePath);
    }

    [Fact]
    public void Write_CreatesFileWith532Bytes()
    {
        var injector = new MockTelemetryInjector(_filePath);
        injector.Write();

        File.Exists(_filePath).Should().BeTrue();
        new FileInfo(_filePath).Length.Should().Be(TelemetryFrame.FrameSize);
    }

    [Fact]
    public void Write_ProducesValidCrc()
    {
        var injector = new MockTelemetryInjector(_filePath);
        injector.Write();

        var bytes = File.ReadAllBytes(_filePath);
        TelemetryFrame.ValidateCrc(bytes).Should().BeTrue();
    }

    [Fact]
    public void Write_IncrementsSequenceId()
    {
        var injector = new MockTelemetryInjector(_filePath);
        injector.Write();
        injector.Write();

        var bytes = File.ReadAllBytes(_filePath);
        var (header, _, _) = TelemetryFrame.Deserialize(bytes);
        header.FrameSequenceId.Should().Be(2);
    }

    [Fact]
    public void Write_HasValidMagicBytes()
    {
        var injector = new MockTelemetryInjector(_filePath);
        injector.Write();

        var bytes = File.ReadAllBytes(_filePath);
        var (header, _, _) = TelemetryFrame.Deserialize(bytes);
        header.HasValidMagic().Should().BeTrue();
    }
}
