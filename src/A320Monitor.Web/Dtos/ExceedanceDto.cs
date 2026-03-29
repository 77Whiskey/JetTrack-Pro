using A320Monitor.Core.Models;

namespace A320Monitor.Web.Dtos;

public sealed record ExceedanceDto
{
    public required string Timestamp { get; init; }
    public required double SimTime { get; init; }
    public required string Phase { get; init; }
    public required string Severity { get; init; }
    public required string Parameter { get; init; }
    public required float Value { get; init; }
    public required float Threshold { get; init; }
    public required float BreachMagnitude { get; init; }

    public static ExceedanceDto FromEvent(ExceedanceEvent e) => new()
    {
        Timestamp = e.Timestamp.ToString("o"),
        SimTime = e.SimulationTime,
        Phase = e.FlightPhase.ToString(),
        Severity = e.Severity.ToString(),
        Parameter = e.Parameter,
        Value = e.Value,
        Threshold = e.Threshold,
        BreachMagnitude = e.BreachMagnitude
    };
}
