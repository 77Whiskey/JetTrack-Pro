namespace A320Monitor.Core.Models;

public sealed record DampeningConfig
{
    public required double SuppressionDurationSeconds { get; init; }
}
