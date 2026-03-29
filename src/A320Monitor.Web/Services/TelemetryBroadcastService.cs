using A320Monitor.Core.Engines;
using A320Monitor.Core.Interfaces;
using A320Monitor.Core.Models;
using A320Monitor.Web.Dtos;
using A320Monitor.Web.Hubs;
using Microsoft.AspNetCore.SignalR;
using Serilog;

namespace A320Monitor.Web.Services;

public sealed class TelemetryBroadcastService : BackgroundService
{
    private readonly ITelemetryReader _reader;
    private readonly FlightPhaseEngine _phaseEngine;
    private readonly ExceedanceEngine _exceedanceEngine;
    private readonly IHubContext<TelemetryHub> _hubContext;
    private readonly IAircraftProfile _profile;
    private readonly IExceedanceLogger _logger;

    private bool _wasmAlive = true;
    private ulong _lastFrameId;
    private bool _approachArmed;
    private DateTime _lastHealthBroadcast = DateTime.MinValue;

    public TelemetryBroadcastService(
        ITelemetryReader reader,
        FlightPhaseEngine phaseEngine,
        ExceedanceEngine exceedanceEngine,
        IHubContext<TelemetryHub> hubContext,
        IAircraftProfile profile,
        IExceedanceLogger logger)
    {
        _reader = reader;
        _phaseEngine = phaseEngine;
        _exceedanceEngine = exceedanceEngine;
        _hubContext = hubContext;
        _profile = profile;
        _logger = logger;

        _reader.WasmStalled += () => _wasmAlive = false;

        _phaseEngine.PhaseChanged += async (from, to) =>
        {
            await _hubContext.Clients.Group("telemetry").SendAsync("ReceivePhaseChange", new PhaseChangeDto
            {
                FromPhase = from.ToString(),
                ToPhase = to.ToString(),
                Timestamp = DateTime.UtcNow.ToString("o")
            });
        };

        _exceedanceEngine.ExceedanceDetected += async e =>
        {
            _logger.LogExceedance(e);
            await _hubContext.Clients.Group("telemetry").SendAsync("ReceiveExceedance",
                ExceedanceDto.FromEvent(e));
        };
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = TimeSpan.FromMilliseconds(50); // 20Hz

        while (!stoppingToken.IsCancellationRequested)
        {
            var frame = _reader.ReadFrame();

            if (frame.HasValue)
            {
                _wasmAlive = true;
                _lastFrameId = frame.Value.Header.FrameSequenceId;
                var payload = frame.Value.Payload;

                _phaseEngine.ProcessFrame(payload);

                var gates = _profile.StabilizedApproachGates;
                if (_phaseEngine.CurrentPhase == FlightPhase.Approach)
                {
                    var gateAlt = gates.ImcAltitudeAal;
                    _approachArmed = payload.RadioAltimeter <= gateAlt;
                }
                else
                {
                    _approachArmed = false;
                }

                _exceedanceEngine.ProcessFrame(_phaseEngine.CurrentPhase, payload, _approachArmed);

                var dto = TelemetryDto.FromPayload(payload, _lastFrameId);
                await _hubContext.Clients.Group("telemetry").SendAsync("ReceiveTelemetry", dto, stoppingToken);
            }

            if (DateTime.UtcNow - _lastHealthBroadcast > TimeSpan.FromSeconds(1))
            {
                _lastHealthBroadcast = DateTime.UtcNow;
                await _hubContext.Clients.Group("telemetry").SendAsync("ReceiveConnectionHealth", new HealthDto
                {
                    WasmAlive = _wasmAlive,
                    ErrorCount = _reader.ErrorCount,
                    LastFrameId = _lastFrameId,
                    Timestamp = DateTime.UtcNow.ToString("o")
                }, stoppingToken);
            }

            await Task.Delay(interval, stoppingToken);
        }
    }
}
