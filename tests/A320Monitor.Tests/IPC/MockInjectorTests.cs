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

    [Fact]
    public void SimulateRotation_Generates3DegreesPerSecondPitchRate()
    {
        var injector = new MockTelemetryInjector(_filePath);
        var simulator = new PhysicsSimulator(injector);

        var frames = simulator.SimulateRotation(
            startPitch: 0f,
            targetPitch: 15f,
            rateDegreesPerSecond: 3.0f,
            startSimTime: 10.0
        );

        // At 3 deg/s from 0 to 15 degrees = 5 seconds = 100 frames at 20Hz
        frames.Should().HaveCount(100);

        // First frame should be near 0 pitch
        frames[0].PitchAngle.Should().BeApproximately(0.15f, 0.01f); // 3deg/s * 0.05s

        // Last frame should be at target
        frames[^1].PitchAngle.Should().BeApproximately(15.0f, 0.01f);

        // SimulationTime should increment by 0.05 per frame
        (frames[1].SimulationTime - frames[0].SimulationTime).Should().BeApproximately(0.05, 0.001);
    }

    [Fact]
    public void SimulateDescentRate_RampsVerticalSpeed()
    {
        var injector = new MockTelemetryInjector(_filePath);
        var simulator = new PhysicsSimulator(injector);

        var frames = simulator.SimulateDescentRate(
            startVS: 0f,
            targetVS: -1200f,
            rampDurationSeconds: 5f,
            startSimTime: 0.0,
            startAltitude: 3000f
        );

        frames.Should().HaveCount(100); // 5s at 20Hz
        frames[0].VerticalSpeed.Should().BeApproximately(-12f, 1f); // first step
        frames[^1].VerticalSpeed.Should().BeApproximately(-1200f, 1f);
        frames[^1].BaroAltitude.Should().BeLessThan(3000f); // altitude should decrease
    }

    [Fact]
    public void SimulateBankTurn_ReachesTargetBank()
    {
        var injector = new MockTelemetryInjector(_filePath);
        var simulator = new PhysicsSimulator(injector);

        var frames = simulator.SimulateBankTurn(
            startBank: 0f,
            targetBank: 25f,
            rateDegreesPerSecond: 5f,
            startSimTime: 0.0
        );

        frames.Should().HaveCount(100); // 5s at 20Hz
        frames[^1].BankAngle.Should().BeApproximately(25f, 0.01f);
    }
}
