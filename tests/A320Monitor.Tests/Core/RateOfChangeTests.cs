using A320Monitor.Core.Models;
using A320Monitor.IPC;
using FluentAssertions;

namespace A320Monitor.Tests.Core;

public class RateOfChangeTests : IDisposable
{
    private readonly string _filePath;

    public RateOfChangeTests()
    {
        _filePath = Path.Combine(Path.GetTempPath(), $"telemetry_test_{Guid.NewGuid()}.bin");
    }

    public void Dispose()
    {
        if (File.Exists(_filePath)) File.Delete(_filePath);
    }

    [Fact]
    public void PitchRate_CalculatedFromSimulationTimeDelta()
    {
        var injector = new MockTelemetryInjector(_filePath);
        var simulator = new PhysicsSimulator(injector);

        var frames = simulator.SimulateRotation(
            startPitch: 0f, targetPitch: 3f,
            rateDegreesPerSecond: 3.0f, startSimTime: 100.0);

        // Verify rate between consecutive frames
        for (int i = 1; i < frames.Count; i++)
        {
            var dt = frames[i].SimulationTime - frames[i - 1].SimulationTime;
            var dPitch = frames[i].PitchAngle - frames[i - 1].PitchAngle;
            var rate = dPitch / (float)dt;
            rate.Should().BeApproximately(3.0f, 0.1f);
        }
    }

    [Fact]
    public void RollRate_CalculatedFromSimulationTimeDelta()
    {
        var injector = new MockTelemetryInjector(_filePath);
        var simulator = new PhysicsSimulator(injector);

        var frames = simulator.SimulateBankTurn(
            startBank: 0f, targetBank: 10f,
            rateDegreesPerSecond: 5.0f, startSimTime: 50.0);

        for (int i = 1; i < frames.Count; i++)
        {
            var dt = frames[i].SimulationTime - frames[i - 1].SimulationTime;
            var dBank = frames[i].BankAngle - frames[i - 1].BankAngle;
            var rate = dBank / (float)dt;
            rate.Should().BeApproximately(5.0f, 0.1f);
        }
    }

    [Fact]
    public void SimulationTime_MonotonicallyIncreasing()
    {
        var injector = new MockTelemetryInjector(_filePath);
        var simulator = new PhysicsSimulator(injector);

        var frames = simulator.SimulateDescentRate(
            startVS: 0f, targetVS: -1200f,
            rampDurationSeconds: 3f, startSimTime: 0.0);

        for (int i = 1; i < frames.Count; i++)
        {
            frames[i].SimulationTime.Should().BeGreaterThan(frames[i - 1].SimulationTime);
        }
    }
}
