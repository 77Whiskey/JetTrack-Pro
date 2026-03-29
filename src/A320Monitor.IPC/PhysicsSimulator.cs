using A320Monitor.Core.Models;

namespace A320Monitor.IPC;

public class PhysicsSimulator
{
    private readonly MockTelemetryInjector _injector;
    private const double FrameInterval = 0.05; // 20Hz = 50ms

    public PhysicsSimulator(MockTelemetryInjector injector)
    {
        _injector = injector;
    }

    /// <summary>
    /// Generates frames simulating pitch rotation at a precise rate.
    /// Returns the payload of each frame for assertion.
    /// </summary>
    public List<TelemetryPayload> SimulateRotation(
        float startPitch, float targetPitch, float rateDegreesPerSecond, double startSimTime)
    {
        var duration = Math.Abs(targetPitch - startPitch) / rateDegreesPerSecond;
        var frameCount = (int)Math.Round(duration / FrameInterval);
        var direction = Math.Sign(targetPitch - startPitch);
        var payloads = new List<TelemetryPayload>();

        for (int i = 0; i < frameCount; i++)
        {
            var simTime = startSimTime + (i + 1) * FrameInterval;
            var pitch = startPitch + direction * rateDegreesPerSecond * (float)((i + 1) * FrameInterval);

            _injector
                .WithSimulationTime(simTime)
                .WithPitch(pitch)
                .Write();

            var bytes = File.ReadAllBytes(_injector.FilePath);
            var (_, payload, _) = TelemetryFrame.Deserialize(bytes);
            payloads.Add(payload);
        }

        return payloads;
    }

    /// <summary>
    /// Generates frames simulating descent rate change.
    /// </summary>
    public List<TelemetryPayload> SimulateDescentRate(
        float startVS, float targetVS, float rampDurationSeconds, double startSimTime,
        float startAltitude = 3000f)
    {
        var frameCount = (int)Math.Round(rampDurationSeconds / FrameInterval);
        var vsStep = (targetVS - startVS) / frameCount;
        var payloads = new List<TelemetryPayload>();
        var altitude = startAltitude;

        for (int i = 0; i < frameCount; i++)
        {
            var simTime = startSimTime + (i + 1) * FrameInterval;
            var vs = startVS + vsStep * (i + 1);
            altitude += vs / 60f * (float)FrameInterval; // fpm to fps conversion

            _injector
                .WithSimulationTime(simTime)
                .WithVerticalSpeed(vs)
                .WithAltitude(altitude)
                .WithRadioAltimeter(altitude) // simplified: RA = baro alt
                .Write();

            var bytes = File.ReadAllBytes(_injector.FilePath);
            var (_, payload, _) = TelemetryFrame.Deserialize(bytes);
            payloads.Add(payload);
        }

        return payloads;
    }

    /// <summary>
    /// Generates frames simulating a bank turn.
    /// </summary>
    public List<TelemetryPayload> SimulateBankTurn(
        float startBank, float targetBank, float rateDegreesPerSecond, double startSimTime)
    {
        var duration = Math.Abs(targetBank - startBank) / rateDegreesPerSecond;
        var frameCount = (int)Math.Round(duration / FrameInterval);
        var direction = Math.Sign(targetBank - startBank);
        var payloads = new List<TelemetryPayload>();

        for (int i = 0; i < frameCount; i++)
        {
            var simTime = startSimTime + (i + 1) * FrameInterval;
            var bank = startBank + direction * rateDegreesPerSecond * (float)((i + 1) * FrameInterval);

            _injector
                .WithSimulationTime(simTime)
                .WithBank(bank)
                .Write();

            var bytes = File.ReadAllBytes(_injector.FilePath);
            var (_, payload, _) = TelemetryFrame.Deserialize(bytes);
            payloads.Add(payload);
        }

        return payloads;
    }
}
