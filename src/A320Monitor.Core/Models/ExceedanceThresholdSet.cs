namespace A320Monitor.Core.Models;

public sealed record ParameterThreshold(float CautionThreshold, float WarningThreshold);

public sealed record ExceedanceThresholdSet
{
    // Stabilized Approach
    public required ParameterThreshold PitchHigh { get; init; }
    public required ParameterThreshold PitchLow { get; init; }
    public required ParameterThreshold SinkRate { get; init; }
    public required ParameterThreshold BankAngle { get; init; }
    public required ParameterThreshold AirspeedLow { get; init; }
    public required ParameterThreshold AirspeedHigh { get; init; }

    // Landing
    public required ParameterThreshold LandingG { get; init; }
    public required ParameterThreshold LandingSinkRate { get; init; }

    // Takeoff
    public required float TailstrikePitchWarning { get; init; }
    public required float TargetRotationRate { get; init; }
    public required float TargetRotationPitch { get; init; }
    public required float NormalTouchdownPitchMin { get; init; }
    public required float NormalTouchdownPitchMax { get; init; }
}
