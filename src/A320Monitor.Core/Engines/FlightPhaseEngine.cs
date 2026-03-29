using A320Monitor.Core.Interfaces;
using A320Monitor.Core.Models;

namespace A320Monitor.Core.Engines;

public sealed class FlightPhaseEngine
{
    private readonly IAircraftProfile _profile;

    public FlightPhase CurrentPhase { get; private set; } = FlightPhase.Preflight;
    public double PhaseEntrySimTime { get; private set; }

    public event Action<FlightPhase, FlightPhase>? PhaseChanged;

    public FlightPhaseEngine(IAircraftProfile profile)
    {
        _profile = profile;
    }

    public void ProcessFrame(TelemetryPayload payload)
    {
        foreach (var rule in _profile.PhaseTransitionRules)
        {
            if (rule.FromPhase != CurrentPhase)
                continue;

            if (rule.Condition(payload))
            {
                var previous = CurrentPhase;
                CurrentPhase = rule.ToPhase;
                PhaseEntrySimTime = payload.SimulationTime;
                PhaseChanged?.Invoke(previous, CurrentPhase);
                return; // only one transition per frame
            }
        }
    }

    public bool IsCruiseDampened(double currentSimTime)
    {
        if (CurrentPhase != FlightPhase.Cruise)
            return false;

        var elapsed = currentSimTime - PhaseEntrySimTime;
        return elapsed < _profile.CruiseDampeningConfig.SuppressionDurationSeconds;
    }
}
