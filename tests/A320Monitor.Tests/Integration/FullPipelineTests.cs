using A320Monitor.Core.Engines;
using A320Monitor.Core.Interfaces;
using A320Monitor.Core.Models;
using A320Monitor.Core.Profiles;
using A320Monitor.IPC;
using FluentAssertions;

namespace A320Monitor.Tests.Integration;

public class FullPipelineTests : IDisposable
{
    private readonly string _filePath;
    private readonly MockTelemetryInjector _injector;
    private readonly MemoryMappedTelemetryReader _reader;
    private readonly FlightPhaseEngine _phaseEngine;
    private readonly ExceedanceEngine _exceedanceEngine;
    private readonly List<ExceedanceEvent> _exceedances = new();

    public FullPipelineTests()
    {
        _filePath = Path.Combine(Path.GetTempPath(), $"telemetry_integration_{Guid.NewGuid()}.bin");
        _injector = new MockTelemetryInjector(_filePath);
        _reader = new MemoryMappedTelemetryReader(_filePath);

        var profile = new FenixA320Profile();
        _phaseEngine = new FlightPhaseEngine(profile);
        _exceedanceEngine = new ExceedanceEngine(profile);
        _exceedanceEngine.ExceedanceDetected += e => _exceedances.Add(e);
    }

    public void Dispose()
    {
        _reader.Dispose();
        if (File.Exists(_filePath)) File.Delete(_filePath);
    }

    [Fact]
    public void FullPipeline_UnstableApproach_DetectsExceedance()
    {
        // Simulate: Engines on, taxi, takeoff, climb, cruise, descent, approach with high sink rate

        // 1. Preflight -> TaxiOut
        _injector.WithEngMasters(true, true).WithParkingBrake(false).Write();
        ProcessFrame();
        _phaseEngine.CurrentPhase.Should().Be(FlightPhase.TaxiOut);

        // 2. TaxiOut -> TakeoffRoll
        _injector.WithThrottleLeft(0.95f).WithThrottleRight(0.95f)
            .WithGroundSpeed(100f).WithWeightOnWheels(true, true, true).Write();
        ProcessFrame();
        _phaseEngine.CurrentPhase.Should().Be(FlightPhase.TakeoffRoll);

        // 3. TakeoffRoll -> Climb
        _injector.WithWeightOnWheels(false, false, false).WithVerticalSpeed(1500f).Write();
        ProcessFrame();
        _phaseEngine.CurrentPhase.Should().Be(FlightPhase.Climb);

        // 4. Climb -> Cruise
        _injector.WithAltitude(35000f).WithFcuAltitude(35000f)
            .WithVerticalSpeed(0f).Write();
        ProcessFrame();
        _phaseEngine.CurrentPhase.Should().Be(FlightPhase.Cruise);

        // 5. Cruise -> Descent
        _injector.WithVerticalSpeed(-500f).Write();
        ProcessFrame();
        _phaseEngine.CurrentPhase.Should().Be(FlightPhase.Descent);

        // 6. Descent -> Approach (ILS captured + gear down)
        _injector.WithLocCaptured(true).WithGsCaptured(true)
            .WithGearLever(1.0f).WithRadioAltimeter(2500f)
            .WithIndicatedAirspeed(137f).Write();
        ProcessFrame();
        _phaseEngine.CurrentPhase.Should().Be(FlightPhase.Approach);

        // 7. Approach with high sink rate at 800ft RA (below 1000ft gate)
        _injector.WithRadioAltimeter(800f).WithVerticalSpeed(-1100f)
            .WithIndicatedAirspeed(137f)
            .WithSimulationTime(100.0).Write();
        ProcessFrame();

        // Verify exceedance detected
        _exceedances.Should().Contain(e =>
            e.Parameter == "SinkRate" && e.Severity == ExceedanceSeverity.Caution);
    }

    private void ProcessFrame()
    {
        var frame = _reader.ReadFrame();
        if (frame.HasValue)
        {
            _phaseEngine.ProcessFrame(frame.Value.Payload);

            bool approachArmed = false;
            if (_phaseEngine.CurrentPhase == FlightPhase.Approach)
            {
                var gates = new FenixA320Profile().StabilizedApproachGates;
                approachArmed = frame.Value.Payload.RadioAltimeter <= gates.ImcAltitudeAal;
            }

            _exceedanceEngine.ProcessFrame(_phaseEngine.CurrentPhase, frame.Value.Payload, approachArmed);
        }
    }
}
