namespace A320Monitor.Web.Dtos;

public sealed record PhaseChangeDto
{
    public required string FromPhase { get; init; }
    public required string ToPhase { get; init; }
    public required string Timestamp { get; init; }
}
