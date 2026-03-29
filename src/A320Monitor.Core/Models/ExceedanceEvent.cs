namespace A320Monitor.Core.Models;

public sealed record ExceedanceEvent
{
    public required DateTime Timestamp { get; init; }
    public required double SimulationTime { get; init; }
    public required FlightPhase FlightPhase { get; init; }
    public required ExceedanceSeverity Severity { get; init; }
    public required string Parameter { get; init; }
    public required float Value { get; init; }
    public required float Threshold { get; init; }
    public float BreachMagnitude => Math.Abs(Value - Threshold);
}
