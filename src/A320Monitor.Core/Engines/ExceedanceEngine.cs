using A320Monitor.Core.Interfaces;
using A320Monitor.Core.Models;

namespace A320Monitor.Core.Engines;

public sealed class ExceedanceEngine
{
    private readonly IAircraftProfile _profile;

    public event Action<ExceedanceEvent>? ExceedanceDetected;

    public ExceedanceEngine(IAircraftProfile profile)
    {
        _profile = profile;
    }

    public void ProcessFrame(FlightPhase phase, TelemetryPayload payload, bool isApproachArmed)
    {
        if (phase == FlightPhase.Approach && isApproachArmed)
            CheckStabilizedApproach(phase, payload);

        if (phase == FlightPhase.Landing)
            CheckLanding(phase, payload);

        if (phase == FlightPhase.TakeoffRoll)
            CheckTakeoff(phase, payload);
    }

    private void CheckStabilizedApproach(FlightPhase phase, TelemetryPayload payload)
    {
        var t = _profile.ExceedanceThresholds;

        // Sink Rate (use absolute value for comparison, threshold is positive)
        var absSinkRate = Math.Abs(payload.VerticalSpeed);
        CheckThreshold(phase, payload, "SinkRate", absSinkRate, t.SinkRate);

        // Pitch High
        if (payload.PitchAngle >= t.PitchHigh.CautionThreshold)
            CheckThreshold(phase, payload, "PitchHigh", payload.PitchAngle, t.PitchHigh);

        // Pitch Low
        if (payload.PitchAngle <= t.PitchLow.CautionThreshold)
            CheckThresholdLow(phase, payload, "PitchLow", payload.PitchAngle, t.PitchLow);

        // Bank Angle (absolute)
        var absBank = Math.Abs(payload.BankAngle);
        CheckThreshold(phase, payload, "BankAngle", absBank, t.BankAngle);

        // Airspeed deviation
        var speedDevLow = _profile.VappKnots - payload.IndicatedAirspeed;
        if (speedDevLow > 0)
            CheckThreshold(phase, payload, "AirspeedLow", speedDevLow, t.AirspeedLow);

        var speedDevHigh = payload.IndicatedAirspeed - _profile.VappKnots;
        if (speedDevHigh > 0)
            CheckThreshold(phase, payload, "AirspeedHigh", speedDevHigh, t.AirspeedHigh);
    }

    private void CheckLanding(FlightPhase phase, TelemetryPayload payload)
    {
        var t = _profile.ExceedanceThresholds;
        CheckThreshold(phase, payload, "LandingG", payload.VerticalAccelerationG, t.LandingG);
        CheckThreshold(phase, payload, "LandingSinkRate", Math.Abs(payload.VerticalSpeed), t.LandingSinkRate);
    }

    private void CheckTakeoff(FlightPhase phase, TelemetryPayload payload)
    {
        var t = _profile.ExceedanceThresholds;
        if (payload.PitchAngle > t.TailstrikePitchWarning && payload.RadioAltimeter < 50f)
        {
            Emit(phase, payload, "Tailstrike", ExceedanceSeverity.Warning,
                payload.PitchAngle, t.TailstrikePitchWarning);
        }
    }

    private void CheckThreshold(FlightPhase phase, TelemetryPayload payload,
        string parameter, float value, ParameterThreshold threshold)
    {
        if (value >= threshold.WarningThreshold)
            Emit(phase, payload, parameter, ExceedanceSeverity.Warning, value, threshold.WarningThreshold);
        else if (value >= threshold.CautionThreshold)
            Emit(phase, payload, parameter, ExceedanceSeverity.Caution, value, threshold.CautionThreshold);
    }

    private void CheckThresholdLow(FlightPhase phase, TelemetryPayload payload,
        string parameter, float value, ParameterThreshold threshold)
    {
        if (value <= threshold.WarningThreshold)
            Emit(phase, payload, parameter, ExceedanceSeverity.Warning, value, threshold.WarningThreshold);
        else if (value <= threshold.CautionThreshold)
            Emit(phase, payload, parameter, ExceedanceSeverity.Caution, value, threshold.CautionThreshold);
    }

    private void Emit(FlightPhase phase, TelemetryPayload payload,
        string parameter, ExceedanceSeverity severity, float value, float threshold)
    {
        ExceedanceDetected?.Invoke(new ExceedanceEvent
        {
            Timestamp = DateTime.UtcNow,
            SimulationTime = payload.SimulationTime,
            FlightPhase = phase,
            Severity = severity,
            Parameter = parameter,
            Value = value,
            Threshold = threshold
        });
    }
}
