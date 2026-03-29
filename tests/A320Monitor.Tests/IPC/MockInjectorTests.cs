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

    [Fact]
    public void FluentApi_WritesCorrectValues()
    {
        var injector = new MockTelemetryInjector(_filePath);
        injector
            .WithSimulationTime(100.5)
            .WithPitch(7.5f)
            .WithBank(-3.0f)
            .WithAltitude(3000f)
            .WithRadioAltimeter(850f)
            .WithVerticalSpeed(-800f)
            .WithIndicatedAirspeed(142f)
            .WithVerticalAccelerationG(1.05f)
            .WithGroundSpeed(155f)
            .WithThrottleLeft(0.85f)
            .WithWeightOnWheels(false, false, false)
            .WithEngMasters(true, true)
            .Write();

        var bytes = File.ReadAllBytes(_filePath);
        var (_, payload, _) = TelemetryFrame.Deserialize(bytes);

        payload.SimulationTime.Should().Be(100.5);
        payload.PitchAngle.Should().Be(7.5f);
        payload.BankAngle.Should().Be(-3.0f);
        payload.BaroAltitude.Should().Be(3000f);
        payload.RadioAltimeter.Should().Be(850f);
        payload.VerticalSpeed.Should().Be(-800f);
        payload.IndicatedAirspeed.Should().Be(142f);
        payload.VerticalAccelerationG.Should().Be(1.05f);
        payload.GroundSpeed.Should().Be(155f);
        payload.ThrottleLeftInput.Should().Be(0.85f);
        payload.WeightOnWheelsLeft.Should().Be(0f);
        payload.EngMaster1.Should().Be(1f);
    }
}
