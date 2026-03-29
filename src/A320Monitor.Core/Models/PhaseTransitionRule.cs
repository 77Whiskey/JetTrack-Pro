namespace A320Monitor.Core.Models;

public sealed record PhaseTransitionRule
{
    public required FlightPhase FromPhase { get; init; }
    public required FlightPhase ToPhase { get; init; }
    public required Func<TelemetryPayload, bool> Condition { get; init; }
    public string? Description { get; init; }
}
