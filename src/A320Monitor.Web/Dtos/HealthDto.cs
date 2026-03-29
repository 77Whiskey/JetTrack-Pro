namespace A320Monitor.Web.Dtos;

public sealed record HealthDto
{
    public required bool WasmAlive { get; init; }
    public required long ErrorCount { get; init; }
    public required ulong LastFrameId { get; init; }
    public required string Timestamp { get; init; }
}
