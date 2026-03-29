using A320Monitor.Core.Engines;
using A320Monitor.Core.Interfaces;
using A320Monitor.Core.Profiles;
using A320Monitor.IPC;
using A320Monitor.Web.Hubs;
using A320Monitor.Web.Services;
using Serilog;
using Serilog.Events;

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .WriteTo.Console()
    .WriteTo.File("logs/exceedances-.json",
        rollingInterval: RollingInterval.Day,
        restrictedToMinimumLevel: LogEventLevel.Information)
    .CreateLogger();

var builder = WebApplication.CreateBuilder(args);
builder.Host.UseSerilog();

builder.WebHost.ConfigureKestrel(options =>
{
    options.ListenAnyIP(8084);
});

builder.Services.AddSignalR();

var telemetryPath = builder.Configuration.GetValue<string>("TelemetryFilePath")
    ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "telemetry.bin");

builder.Services.AddSingleton<IAircraftProfile, FenixA320Profile>();
builder.Services.AddSingleton<ITelemetryReader>(sp => new MemoryMappedTelemetryReader(telemetryPath));
builder.Services.AddSingleton<FlightPhaseEngine>(sp =>
    new FlightPhaseEngine(sp.GetRequiredService<IAircraftProfile>()));
builder.Services.AddSingleton<ExceedanceEngine>(sp =>
    new ExceedanceEngine(sp.GetRequiredService<IAircraftProfile>()));
builder.Services.AddSingleton<IExceedanceLogger, SerilogExceedanceLogger>();
builder.Services.AddHostedService<TelemetryBroadcastService>();

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.WithOrigins("http://localhost:5173")
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

var app = builder.Build();
app.UseCors();
app.UseDefaultFiles();
app.UseStaticFiles();
app.MapHub<TelemetryHub>("/hubs/telemetry");
app.Run();

public sealed class SerilogExceedanceLogger : IExceedanceLogger
{
    public void LogExceedance(A320Monitor.Core.Models.ExceedanceEvent exceedance)
    {
        Log.ForContext("ExceedanceEvent", exceedance, destructureObjects: true)
            .Warning("[{Severity}] {Parameter}: {Value} (threshold: {Threshold}, phase: {Phase})",
                exceedance.Severity, exceedance.Parameter, exceedance.Value,
                exceedance.Threshold, exceedance.FlightPhase);
    }
}
