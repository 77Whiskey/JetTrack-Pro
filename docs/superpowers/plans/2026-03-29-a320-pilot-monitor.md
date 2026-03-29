# A320 Pilot Performance Monitor — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Build a full-stack Fenix A320 pilot performance monitoring system using a memory-mapped file IPC bridge from an MSFS 2024 WASM module to a C#/.NET 8 backend, with a React/Canvas EFB dashboard.

**Architecture:** Bottom-Up IPC-First. The 532-byte binary telemetry frame is the foundational contract. We build the MockTelemetryInjector first so TDD works from line one without MSFS. The Core Logic Engine, Web/SignalR, and React Client are layered on top of a proven IPC pipe.

**Tech Stack:** .NET 8 (C#), ASP.NET Core + SignalR, xUnit, Serilog, React 18 + TypeScript, Vite, Tailwind CSS, Zustand, HTML5 Canvas, C++ (MSFS WASM)

**Design Spec:** `docs/superpowers/specs/2026-03-29-a320-pilot-monitor-design.md`

---

## File Structure

```
F:\Fenix Monitor project\
├── A320Monitor.sln
├── .gitignore
├── src/
│   ├── A320Monitor.Core/
│   │   ├── A320Monitor.Core.csproj
│   │   ├── Crc32.cs                          # CRC32 checksum calculator
│   │   ├── Models/
│   │   │   ├── TelemetryHeader.cs            # 16-byte frame header struct
│   │   │   ├── TelemetryPayload.cs           # 512-byte payload struct (all field groups)
│   │   │   ├── TelemetryFrame.cs             # 532-byte full frame (header+payload+crc)
│   │   │   ├── FlightPhase.cs                # 10-phase enum
│   │   │   ├── ExceedanceSeverity.cs         # Caution/Warning enum
│   │   │   ├── ExceedanceEvent.cs            # Alert event model
│   │   │   ├── ExceedanceThresholdSet.cs     # Threshold definitions
│   │   │   ├── PhaseTransitionRule.cs        # Transition rule model
│   │   │   ├── DampeningConfig.cs            # Cruise dampening config
│   │   │   └── StabilizedApproachGates.cs    # IMC/VMC gate altitudes
│   │   ├── Interfaces/
│   │   │   ├── ITelemetryReader.cs           # Abstracts frame source
│   │   │   ├── IAircraftProfile.cs           # Aircraft profile contract
│   │   │   └── IExceedanceLogger.cs          # Exceedance logging contract
│   │   ├── Profiles/
│   │   │   └── FenixA320Profile.cs           # FCOM/FCTM thresholds & rules
│   │   └── Engines/
│   │       ├── FlightPhaseEngine.cs          # 10-phase state machine
│   │       └── ExceedanceEngine.cs           # Tiered exceedance detector
│   ├── A320Monitor.IPC/
│   │   ├── A320Monitor.IPC.csproj
│   │   ├── MemoryMappedTelemetryReader.cs    # Production MMF reader
│   │   ├── MockTelemetryInjector.cs          # TDD test harness
│   │   └── PhysicsSimulator.cs               # Rate-of-change frame generator
│   ├── A320Monitor.Web/
│   │   ├── A320Monitor.Web.csproj
│   │   ├── Program.cs                        # Kestrel entry point (0.0.0.0:8084)
│   │   ├── Hubs/
│   │   │   └── TelemetryHub.cs               # SignalR hub (/hubs/telemetry)
│   │   ├── Dtos/
│   │   │   ├── TelemetryDto.cs               # 20Hz frame DTO
│   │   │   ├── ExceedanceDto.cs              # Alert DTO
│   │   │   ├── PhaseChangeDto.cs             # Phase transition DTO
│   │   │   └── HealthDto.cs                  # Connection health DTO
│   │   └── Services/
│   │       └── TelemetryBroadcastService.cs  # IPC→SignalR bridge (BackgroundService)
│   └── A320Monitor.Client/
│       ├── package.json
│       ├── vite.config.ts
│       ├── tailwind.config.ts
│       ├── tsconfig.json
│       ├── index.html
│       ├── public/
│       │   └── manifest.json                 # PWA manifest
│       └── src/
│           ├── main.tsx
│           ├── App.tsx                        # EFB shell layout
│           ├── sw.ts                          # Service worker
│           ├── stores/
│           │   └── telemetryStore.ts          # Zustand store (granular selectors)
│           ├── hooks/
│           │   ├── useSignalR.ts              # SignalR connection manager
│           │   └── useCanvasAnimation.ts      # requestAnimationFrame hook
│           ├── types/
│           │   └── telemetry.ts               # TypeScript type definitions
│           └── components/
│               ├── Header.tsx                 # Phase badge + health + time
│               ├── ExceedancePanel.tsx        # Scrolling alert log
│               ├── StatusBar.tsx              # Throttle/gear/flaps/N1
│               └── instruments/
│                   ├── AttitudeIndicator.tsx   # Canvas: pitch/bank
│                   ├── AirspeedTape.tsx        # Canvas: IAS tape
│                   ├── AltitudeTape.tsx        # Canvas: altitude tape
│                   ├── VerticalSpeedGauge.tsx  # Canvas: VS arc
│                   ├── RadioAltimeter.tsx      # Canvas: RA readout
│                   └── N1Gauge.tsx             # Canvas: engine N1 arc
├── tests/
│   └── A320Monitor.Tests/
│       ├── A320Monitor.Tests.csproj
│       ├── IPC/
│       │   ├── Crc32Tests.cs
│       │   ├── FrameSerializationTests.cs
│       │   ├── FrameValidationTests.cs
│       │   ├── MockInjectorTests.cs
│       │   └── StaleDetectionTests.cs
│       ├── Core/
│       │   ├── FlightPhaseEngineTests.cs
│       │   ├── ExceedanceEngineTests.cs
│       │   ├── StabilizedApproachTests.cs
│       │   ├── LandingDetectionTests.cs
│       │   └── RateOfChangeTests.cs
│       ├── Web/
│       │   └── TelemetryHubTests.cs
│       ├── Integration/
│       │   └── FullPipelineTests.cs
│       └── Scenarios/
│           ├── normal-approach-ilscat1.json
│           ├── unstable-approach-high-sink.json
│           ├── go-around-from-500ft.json
│           ├── hard-landing-2.8g.json
│           ├── takeoff-rotation-3dps.json
│           ├── tailstrike-risk.json
│           ├── engine-failure-after-v1.json
│           └── cruise-altitude-change.json
└── wasm/
    └── A320Monitor.Wasm/
        ├── A320Monitor.Wasm.cpp               # WASM module entry
        ├── TelemetryPayload.h                 # C struct mirror
        ├── Crc32.h                            # CRC32 C implementation
        └── VarMappings.h                      # LVAR-to-offset table
```

---

## PHASE 1: PROJECT SCAFFOLDING

### Task 1: Initialize Git Repository

**Files:**
- Create: `.gitignore`

- [ ] **Step 1: Initialize git repo**

```bash
cd "F:\Fenix Monitor project"
git init
```

- [ ] **Step 2: Create .gitignore**

Create `.gitignore`:

```gitignore
## .NET
bin/
obj/
*.user
*.suo
*.vs/
*.DotSettings.user

## Node
node_modules/
dist/

## Build
publish/
out/

## IDE
.idea/
.vscode/

## Logs
logs/
*.log

## OS
Thumbs.db
.DS_Store

## Superpowers
.superpowers/

## Telemetry (test artifacts)
telemetry.bin
```

- [ ] **Step 3: Commit**

```bash
git add .gitignore
git commit -m "chore: initialize repo with .gitignore"
```

---

### Task 2: Create .NET Solution and Project Structure

**Files:**
- Create: `A320Monitor.sln`
- Create: `src/A320Monitor.Core/A320Monitor.Core.csproj`
- Create: `src/A320Monitor.IPC/A320Monitor.IPC.csproj`
- Create: `src/A320Monitor.Web/A320Monitor.Web.csproj`
- Create: `tests/A320Monitor.Tests/A320Monitor.Tests.csproj`

- [ ] **Step 1: Create solution and projects**

```bash
cd "F:\Fenix Monitor project"
dotnet new sln -n A320Monitor

# Core library
dotnet new classlib -n A320Monitor.Core -o src/A320Monitor.Core -f net8.0
dotnet sln add src/A320Monitor.Core/A320Monitor.Core.csproj

# IPC library
dotnet new classlib -n A320Monitor.IPC -o src/A320Monitor.IPC -f net8.0
dotnet sln add src/A320Monitor.IPC/A320Monitor.IPC.csproj

# Web project
dotnet new web -n A320Monitor.Web -o src/A320Monitor.Web -f net8.0
dotnet sln add src/A320Monitor.Web/A320Monitor.Web.csproj

# Test project
dotnet new xunit -n A320Monitor.Tests -o tests/A320Monitor.Tests -f net8.0
dotnet sln add tests/A320Monitor.Tests/A320Monitor.Tests.csproj
```

- [ ] **Step 2: Add project references**

```bash
cd "F:\Fenix Monitor project"

# IPC depends on Core
dotnet add src/A320Monitor.IPC/A320Monitor.IPC.csproj reference src/A320Monitor.Core/A320Monitor.Core.csproj

# Web depends on Core and IPC
dotnet add src/A320Monitor.Web/A320Monitor.Web.csproj reference src/A320Monitor.Core/A320Monitor.Core.csproj
dotnet add src/A320Monitor.Web/A320Monitor.Web.csproj reference src/A320Monitor.IPC/A320Monitor.IPC.csproj

# Tests depend on all
dotnet add tests/A320Monitor.Tests/A320Monitor.Tests.csproj reference src/A320Monitor.Core/A320Monitor.Core.csproj
dotnet add tests/A320Monitor.Tests/A320Monitor.Tests.csproj reference src/A320Monitor.IPC/A320Monitor.IPC.csproj
dotnet add tests/A320Monitor.Tests/A320Monitor.Tests.csproj reference src/A320Monitor.Web/A320Monitor.Web.csproj
```

- [ ] **Step 3: Add NuGet packages**

```bash
cd "F:\Fenix Monitor project"

# Web project needs SignalR (included by default) and Serilog
dotnet add src/A320Monitor.Web/A320Monitor.Web.csproj package Serilog.AspNetCore
dotnet add src/A320Monitor.Web/A320Monitor.Web.csproj package Serilog.Sinks.File

# Core needs Serilog abstractions
dotnet add src/A320Monitor.Core/A320Monitor.Core.csproj package Serilog

# Tests need FluentAssertions
dotnet add tests/A320Monitor.Tests/A320Monitor.Tests.csproj package FluentAssertions
```

- [ ] **Step 4: Enable unsafe code in Core and IPC projects**

Edit `src/A320Monitor.Core/A320Monitor.Core.csproj` — add `<AllowUnsafeBlocks>true</AllowUnsafeBlocks>` inside the `<PropertyGroup>`:

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <AllowUnsafeBlocks>true</AllowUnsafeBlocks>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
  </PropertyGroup>
</Project>
```

Do the same for `src/A320Monitor.IPC/A320Monitor.IPC.csproj`.

- [ ] **Step 5: Delete template placeholder files**

```bash
rm -f src/A320Monitor.Core/Class1.cs
rm -f src/A320Monitor.IPC/Class1.cs
rm -f tests/A320Monitor.Tests/UnitTest1.cs
```

- [ ] **Step 6: Verify build**

```bash
cd "F:\Fenix Monitor project"
dotnet build
```

Expected: `Build succeeded. 0 Warning(s) 0 Error(s)`

- [ ] **Step 7: Commit**

```bash
git add -A
git commit -m "chore: scaffold .NET solution with Core, IPC, Web, Tests projects"
```

---

## PHASE 2: BINARY TELEMETRY CONTRACT (THE FOUNDATION)

### Task 3: Define TelemetryHeader Struct

**Files:**
- Create: `src/A320Monitor.Core/Models/TelemetryHeader.cs`
- Test: `tests/A320Monitor.Tests/IPC/FrameSerializationTests.cs`

- [ ] **Step 1: Write the failing test**

Create `tests/A320Monitor.Tests/IPC/FrameSerializationTests.cs`:

```csharp
using System.Runtime.InteropServices;
using A320Monitor.Core.Models;
using FluentAssertions;

namespace A320Monitor.Tests.IPC;

public class FrameSerializationTests
{
    [Fact]
    public void TelemetryHeader_ShouldBe16Bytes()
    {
        Marshal.SizeOf<TelemetryHeader>().Should().Be(16);
    }

    [Fact]
    public void TelemetryHeader_MagicBytes_ShouldBeAtOffset0()
    {
        var offset = Marshal.OffsetOf<TelemetryHeader>(nameof(TelemetryHeader.Magic0));
        offset.ToInt32().Should().Be(0);
    }

    [Fact]
    public void TelemetryHeader_FrameSequenceID_ShouldBeAtOffset8()
    {
        var offset = Marshal.OffsetOf<TelemetryHeader>(nameof(TelemetryHeader.FrameSequenceId));
        offset.ToInt32().Should().Be(8);
    }
}
```

- [ ] **Step 2: Run test to verify it fails**

```bash
cd "F:\Fenix Monitor project"
dotnet test tests/A320Monitor.Tests --filter "FrameSerializationTests" --verbosity normal
```

Expected: FAIL — `TelemetryHeader` type does not exist.

- [ ] **Step 3: Implement TelemetryHeader**

Create `src/A320Monitor.Core/Models/TelemetryHeader.cs`:

```csharp
using System.Runtime.InteropServices;

namespace A320Monitor.Core.Models;

/// <summary>
/// 16-byte binary header for the telemetry frame.
/// Layout: MagicBytes(4) + StructVersion(2) + AircraftProfileID(2) + FrameSequenceID(8) = 16 bytes
/// </summary>
[StructLayout(LayoutKind.Explicit, Size = 16, Pack = 1)]
public struct TelemetryHeader
{
    // Magic bytes: 0x46 0x4E 0x58 0x4D ("FNXM")
    [FieldOffset(0)] public byte Magic0;
    [FieldOffset(1)] public byte Magic1;
    [FieldOffset(2)] public byte Magic2;
    [FieldOffset(3)] public byte Magic3;

    [FieldOffset(4)] public ushort StructVersion;
    [FieldOffset(6)] public ushort AircraftProfileId;
    [FieldOffset(8)] public ulong FrameSequenceId;

    public static readonly byte[] MagicSignature = { 0x46, 0x4E, 0x58, 0x4D }; // "FNXM"

    public bool HasValidMagic() =>
        Magic0 == 0x46 && Magic1 == 0x4E && Magic2 == 0x58 && Magic3 == 0x4D;

    public static TelemetryHeader Create(ushort version, ushort profileId, ulong sequenceId) => new()
    {
        Magic0 = 0x46,
        Magic1 = 0x4E,
        Magic2 = 0x58,
        Magic3 = 0x4D,
        StructVersion = version,
        AircraftProfileId = profileId,
        FrameSequenceId = sequenceId
    };
}
```

- [ ] **Step 4: Run tests to verify they pass**

```bash
dotnet test tests/A320Monitor.Tests --filter "FrameSerializationTests" --verbosity normal
```

Expected: 3 passed.

- [ ] **Step 5: Commit**

```bash
git add src/A320Monitor.Core/Models/TelemetryHeader.cs tests/A320Monitor.Tests/IPC/FrameSerializationTests.cs
git commit -m "feat: define 16-byte TelemetryHeader struct with magic bytes and sequence ID"
```

---

### Task 4: Define TelemetryPayload Struct

**Files:**
- Create: `src/A320Monitor.Core/Models/TelemetryPayload.cs`
- Modify: `tests/A320Monitor.Tests/IPC/FrameSerializationTests.cs`

- [ ] **Step 1: Write the failing test**

Append to `tests/A320Monitor.Tests/IPC/FrameSerializationTests.cs`:

```csharp
[Fact]
public void TelemetryPayload_ShouldBe512Bytes()
{
    Marshal.SizeOf<TelemetryPayload>().Should().Be(512);
}

[Fact]
public void TelemetryPayload_SimulationTime_ShouldBeAtOffset0()
{
    var offset = Marshal.OffsetOf<TelemetryPayload>(nameof(TelemetryPayload.SimulationTime));
    offset.ToInt32().Should().Be(0);
}

[Fact]
public void TelemetryPayload_ThrottleLeft_ShouldBeAtOffset8()
{
    var offset = Marshal.OffsetOf<TelemetryPayload>(nameof(TelemetryPayload.ThrottleLeftInput));
    offset.ToInt32().Should().Be(8);
}

[Fact]
public void TelemetryPayload_RadioAltimeter_ShouldBeInPrimaryFlightGroup()
{
    var offset = Marshal.OffsetOf<TelemetryPayload>(nameof(TelemetryPayload.RadioAltimeter));
    offset.ToInt32().Should().BeInRange(48, 103); // Primary flight data group
}

[Fact]
public void TelemetryPayload_ReservedPadding_ShouldStartAtOffset260()
{
    var offset = Marshal.OffsetOf<TelemetryPayload>(nameof(TelemetryPayload.ReservedPadding0));
    offset.ToInt32().Should().Be(260);
}
```

- [ ] **Step 2: Run test to verify it fails**

```bash
dotnet test tests/A320Monitor.Tests --filter "TelemetryPayload" --verbosity normal
```

Expected: FAIL — `TelemetryPayload` type does not exist.

- [ ] **Step 3: Implement TelemetryPayload**

Create `src/A320Monitor.Core/Models/TelemetryPayload.cs`:

```csharp
using System.Runtime.InteropServices;

namespace A320Monitor.Core.Models;

/// <summary>
/// 512-byte fixed-width payload containing all telemetry fields.
/// Offsets are absolute within the payload (payload starts at frame offset 16).
/// </summary>
[StructLayout(LayoutKind.Explicit, Size = 512, Pack = 1)]
public struct TelemetryPayload
{
    // === SimulationTime (offset 0, 8 bytes) ===
    [FieldOffset(0)] public double SimulationTime;

    // === Flight Controls (offset 8, ~40 bytes) ===
    [FieldOffset(8)]  public float ThrottleLeftInput;       // A_FC_THROTTLE_LEFT_INPUT
    [FieldOffset(12)] public float ThrottleRightInput;      // A_FC_THROTTLE_RIGHT_INPUT
    [FieldOffset(16)] public float SidestickPitchInput;
    [FieldOffset(20)] public float SidestickRollInput;
    [FieldOffset(24)] public float RudderPedalInput;
    [FieldOffset(28)] public float SpeedbrakeLever;         // A_FC_SPEEDBRAKE_LEVER
    [FieldOffset(32)] public float FlapLeverPosition;
    [FieldOffset(36)] public float CaptainTiller;           // N_FC_CAPT_TILLER
    [FieldOffset(40)] public float ThrottleLeftAngle;       // thrust lever angle
    [FieldOffset(44)] public float ThrottleRightAngle;

    // === Primary Flight Data (offset 48, ~56 bytes) ===
    [FieldOffset(48)] public float IndicatedAirspeed;
    [FieldOffset(52)] public float TrueAirspeed;
    [FieldOffset(56)] public float GroundSpeed;
    [FieldOffset(60)] public float MachNumber;
    [FieldOffset(64)] public float BaroAltitude;
    [FieldOffset(68)] public float RadioAltimeter;
    [FieldOffset(72)] public float PitchAngle;
    [FieldOffset(76)] public float BankAngle;
    [FieldOffset(80)] public float HeadingMagnetic;
    [FieldOffset(84)] public float HeadingTrue;
    [FieldOffset(88)] public float VerticalSpeed;
    [FieldOffset(92)] public float LocDeviation;
    [FieldOffset(96)] public float GsDeviation;
    [FieldOffset(100)] public float FlightPathAngle;
    [FieldOffset(104)] public float VerticalAccelerationG;   // G-load

    // === Engine Parameters (offset 108, ~48 bytes — adjusted for G-load insertion) ===
    [FieldOffset(108)] public float Engine1N1;
    [FieldOffset(112)] public float Engine1N2;
    [FieldOffset(116)] public float Engine1EGT;
    [FieldOffset(120)] public float Engine1FuelFlow;
    [FieldOffset(124)] public float Engine2N1;
    [FieldOffset(128)] public float Engine2N2;
    [FieldOffset(132)] public float Engine2EGT;
    [FieldOffset(136)] public float Engine2FuelFlow;
    [FieldOffset(140)] public float ThrustLeverAngleLeft;
    [FieldOffset(144)] public float ThrustLeverAngleRight;
    [FieldOffset(148)] public float EngMaster1;             // S_ENG_MASTER_1
    [FieldOffset(152)] public float EngMaster2;             // S_ENG_MASTER_2

    // === Autoflight/FCU (offset 156, ~56 bytes) ===
    [FieldOffset(156)] public float Ap1Engaged;
    [FieldOffset(160)] public float Ap2Engaged;
    [FieldOffset(164)] public float AthrEngaged;
    [FieldOffset(168)] public float FcuAltitudeTarget;      // E_FCU_ALTITUDE
    [FieldOffset(172)] public float FcuSpeedTarget;
    [FieldOffset(176)] public float FcuHeadingTarget;
    [FieldOffset(180)] public float FcuVsTarget;
    [FieldOffset(184)] public float LateralModeActive;
    [FieldOffset(188)] public float VerticalModeActive;
    [FieldOffset(192)] public float LocCaptured;
    [FieldOffset(196)] public float GsCaptured;
    [FieldOffset(200)] public float AthrMode;
    [FieldOffset(204)] public float FcuExpedite;
    [FieldOffset(208)] public float ManagedSpeedFlag;
    [FieldOffset(212)] public float ManagedAltitudeFlag;

    // === Landing Gear & Ground (offset 216, ~32 bytes) ===
    [FieldOffset(216)] public float GearLeverPosition;      // S_MIP_GEAR
    [FieldOffset(220)] public float NoseGearPosition;
    [FieldOffset(224)] public float LeftGearPosition;
    [FieldOffset(228)] public float RightGearPosition;
    [FieldOffset(232)] public float WeightOnWheelsLeft;
    [FieldOffset(236)] public float WeightOnWheelsRight;
    [FieldOffset(240)] public float WeightOnWheelsNose;
    [FieldOffset(244)] public float GroundSpeedGear;

    // === Phase Trigger Switches (offset 248, ~20 bytes) ===
    [FieldOffset(248)] public float ExtPowerSwitch;         // S_OH_ELEC_EXT_PWR
    [FieldOffset(252)] public float ParkingBrake;
    [FieldOffset(256)] public float BeaconLight;
    [FieldOffset(260)] public float LandingMemoActive;
    [FieldOffset(264)] public float SeatbeltSign;

    // === Reserved Padding (offset 268, 244 bytes) ===
    // ReservedPadding[0] = WASM error status bitmask
    // ReservedPadding[1..243] = zero-padded expansion zone
    [FieldOffset(268)] public byte ReservedPadding0;        // WASM error bitmask

    // Remaining padding is implicit via Size=512
    // Total used: 268 + 1 = 269 bytes, padded to 512
}
```

- [ ] **Step 4: Fix test offsets to match actual struct layout**

Update the test expectations to match the actual offsets defined above. The Primary Flight Data group now starts at offset 48, and `RadioAltimeter` is at offset 68. `ReservedPadding0` is at offset 268. Update the tests:

```csharp
[Fact]
public void TelemetryPayload_RadioAltimeter_ShouldBeAtOffset68()
{
    var offset = Marshal.OffsetOf<TelemetryPayload>(nameof(TelemetryPayload.RadioAltimeter));
    offset.ToInt32().Should().Be(68);
}

[Fact]
public void TelemetryPayload_ReservedPadding_ShouldStartAtOffset268()
{
    var offset = Marshal.OffsetOf<TelemetryPayload>(nameof(TelemetryPayload.ReservedPadding0));
    offset.ToInt32().Should().Be(268);
}
```

- [ ] **Step 5: Run tests to verify they pass**

```bash
dotnet test tests/A320Monitor.Tests --filter "FrameSerializationTests" --verbosity normal
```

Expected: All passed.

- [ ] **Step 6: Commit**

```bash
git add src/A320Monitor.Core/Models/TelemetryPayload.cs tests/A320Monitor.Tests/IPC/FrameSerializationTests.cs
git commit -m "feat: define 512-byte TelemetryPayload struct with all field groups"
```

---

### Task 5: Define TelemetryFrame and Full-Frame Serialization

**Files:**
- Create: `src/A320Monitor.Core/Models/TelemetryFrame.cs`
- Modify: `tests/A320Monitor.Tests/IPC/FrameSerializationTests.cs`

- [ ] **Step 1: Write the failing test**

Append to `FrameSerializationTests.cs`:

```csharp
[Fact]
public void TelemetryFrame_ShouldBe532Bytes()
{
    TelemetryFrame.FrameSize.Should().Be(532);
}

[Fact]
public void TelemetryFrame_Serialize_ProducesCorrectLength()
{
    var header = TelemetryHeader.Create(1, 1, 42);
    var payload = new TelemetryPayload { SimulationTime = 1.0, PitchAngle = 5.0f };
    var bytes = TelemetryFrame.Serialize(header, payload);
    bytes.Length.Should().Be(532);
}

[Fact]
public void TelemetryFrame_Serialize_MagicBytesAtStart()
{
    var header = TelemetryHeader.Create(1, 1, 1);
    var payload = new TelemetryPayload();
    var bytes = TelemetryFrame.Serialize(header, payload);
    bytes[0].Should().Be(0x46); // F
    bytes[1].Should().Be(0x4E); // N
    bytes[2].Should().Be(0x58); // X
    bytes[3].Should().Be(0x4D); // M
}

[Fact]
public void TelemetryFrame_Deserialize_Roundtrips()
{
    var header = TelemetryHeader.Create(1, 1, 99);
    var payload = new TelemetryPayload
    {
        SimulationTime = 123.456,
        PitchAngle = 7.5f,
        BankAngle = -3.2f,
        IndicatedAirspeed = 142.0f
    };
    var bytes = TelemetryFrame.Serialize(header, payload);
    var (deserializedHeader, deserializedPayload, crc) = TelemetryFrame.Deserialize(bytes);

    deserializedHeader.FrameSequenceId.Should().Be(99);
    deserializedPayload.PitchAngle.Should().Be(7.5f);
    deserializedPayload.BankAngle.Should().Be(-3.2f);
    deserializedPayload.IndicatedAirspeed.Should().Be(142.0f);
    deserializedPayload.SimulationTime.Should().Be(123.456);
}
```

- [ ] **Step 2: Run test to verify it fails**

```bash
dotnet test tests/A320Monitor.Tests --filter "TelemetryFrame" --verbosity normal
```

Expected: FAIL — `TelemetryFrame` does not exist.

- [ ] **Step 3: Implement TelemetryFrame**

Create `src/A320Monitor.Core/Models/TelemetryFrame.cs`:

```csharp
using System.Runtime.InteropServices;

namespace A320Monitor.Core.Models;

public static class TelemetryFrame
{
    public const int HeaderSize = 16;
    public const int PayloadSize = 512;
    public const int ChecksumSize = 4;
    public const int FrameSize = HeaderSize + PayloadSize + ChecksumSize; // 532

    public static byte[] Serialize(TelemetryHeader header, TelemetryPayload payload)
    {
        var buffer = new byte[FrameSize];

        // Write header (bytes 0-15)
        unsafe
        {
            fixed (byte* ptr = buffer)
            {
                Marshal.StructureToPtr(header, (IntPtr)ptr, false);
                Marshal.StructureToPtr(payload, (IntPtr)(ptr + HeaderSize), false);
            }
        }

        // Compute CRC32 over bytes 0-527 and write to footer
        var crc = Crc32.Compute(buffer, 0, HeaderSize + PayloadSize);
        BitConverter.GetBytes(crc).CopyTo(buffer, HeaderSize + PayloadSize);

        return buffer;
    }

    public static (TelemetryHeader header, TelemetryPayload payload, uint crc32) Deserialize(byte[] buffer)
    {
        if (buffer.Length < FrameSize)
            throw new ArgumentException($"Buffer must be at least {FrameSize} bytes, got {buffer.Length}");

        TelemetryHeader header;
        TelemetryPayload payload;

        unsafe
        {
            fixed (byte* ptr = buffer)
            {
                header = Marshal.PtrToStructure<TelemetryHeader>((IntPtr)ptr);
                payload = Marshal.PtrToStructure<TelemetryPayload>((IntPtr)(ptr + HeaderSize));
            }
        }

        var crc = BitConverter.ToUInt32(buffer, HeaderSize + PayloadSize);
        return (header, payload, crc);
    }

    public static bool ValidateCrc(byte[] buffer)
    {
        if (buffer.Length < FrameSize) return false;
        var computed = Crc32.Compute(buffer, 0, HeaderSize + PayloadSize);
        var stored = BitConverter.ToUInt32(buffer, HeaderSize + PayloadSize);
        return computed == stored;
    }
}
```

- [ ] **Step 4: Run tests to verify they pass**

```bash
dotnet test tests/A320Monitor.Tests --filter "FrameSerializationTests" --verbosity normal
```

Expected: All passed.

- [ ] **Step 5: Commit**

```bash
git add src/A320Monitor.Core/Models/TelemetryFrame.cs tests/A320Monitor.Tests/IPC/FrameSerializationTests.cs
git commit -m "feat: implement TelemetryFrame serialize/deserialize with CRC32 validation"
```

---

### Task 6: CRC32 Implementation

**Files:**
- Create: `src/A320Monitor.Core/Crc32.cs`
- Create: `tests/A320Monitor.Tests/IPC/Crc32Tests.cs`

- [ ] **Step 1: Write the failing test**

Create `tests/A320Monitor.Tests/IPC/Crc32Tests.cs`:

```csharp
using A320Monitor.Core;
using FluentAssertions;

namespace A320Monitor.Tests.IPC;

public class Crc32Tests
{
    [Fact]
    public void Compute_EmptyBuffer_ReturnsZero()
    {
        Crc32.Compute(Array.Empty<byte>(), 0, 0).Should().Be(0u);
    }

    [Fact]
    public void Compute_KnownInput_ReturnsKnownCrc()
    {
        // "123456789" has a well-known CRC32 of 0xCBF43926
        var input = System.Text.Encoding.ASCII.GetBytes("123456789");
        Crc32.Compute(input, 0, input.Length).Should().Be(0xCBF43926u);
    }

    [Fact]
    public void Compute_DifferentInputs_ReturnDifferentCrcs()
    {
        var a = new byte[] { 1, 2, 3, 4 };
        var b = new byte[] { 1, 2, 3, 5 };
        Crc32.Compute(a, 0, a.Length).Should().NotBe(Crc32.Compute(b, 0, b.Length));
    }

    [Fact]
    public void Compute_SubsetOfBuffer_ComputesOnlyRange()
    {
        var buffer = new byte[] { 0xFF, 1, 2, 3, 4, 0xFF };
        var crcFull = Crc32.Compute(new byte[] { 1, 2, 3, 4 }, 0, 4);
        var crcSubset = Crc32.Compute(buffer, 1, 4);
        crcSubset.Should().Be(crcFull);
    }
}
```

- [ ] **Step 2: Run test to verify it fails**

```bash
dotnet test tests/A320Monitor.Tests --filter "Crc32Tests" --verbosity normal
```

Expected: FAIL — `Crc32` class does not exist.

- [ ] **Step 3: Implement Crc32**

Create `src/A320Monitor.Core/Crc32.cs`:

```csharp
namespace A320Monitor.Core;

public static class Crc32
{
    private static readonly uint[] Table = GenerateTable();

    private static uint[] GenerateTable()
    {
        var table = new uint[256];
        for (uint i = 0; i < 256; i++)
        {
            var crc = i;
            for (int j = 0; j < 8; j++)
                crc = (crc & 1) != 0 ? (crc >> 1) ^ 0xEDB88320u : crc >> 1;
            table[i] = crc;
        }
        return table;
    }

    public static uint Compute(byte[] buffer, int offset, int length)
    {
        uint crc = 0xFFFFFFFFu;
        for (int i = offset; i < offset + length; i++)
            crc = Table[(crc ^ buffer[i]) & 0xFF] ^ (crc >> 8);
        return crc ^ 0xFFFFFFFFu;
    }
}
```

- [ ] **Step 4: Run tests to verify they pass**

```bash
dotnet test tests/A320Monitor.Tests --filter "Crc32Tests" --verbosity normal
```

Expected: 4 passed.

- [ ] **Step 5: Commit**

```bash
git add src/A320Monitor.Core/Crc32.cs tests/A320Monitor.Tests/IPC/Crc32Tests.cs
git commit -m "feat: implement CRC32 checksum calculator with lookup table"
```

---

## PHASE 3: MOCK TELEMETRY INJECTOR (TDD ENABLER)

### Task 7: ITelemetryReader Interface

**Files:**
- Create: `src/A320Monitor.Core/Interfaces/ITelemetryReader.cs`

- [ ] **Step 1: Create ITelemetryReader**

Create `src/A320Monitor.Core/Interfaces/ITelemetryReader.cs`:

```csharp
using A320Monitor.Core.Models;

namespace A320Monitor.Core.Interfaces;

public interface ITelemetryReader : IDisposable
{
    /// <summary>
    /// Attempts to read and validate the next telemetry frame.
    /// Returns null if the frame is invalid, stale, or unavailable.
    /// </summary>
    (TelemetryHeader Header, TelemetryPayload Payload)? ReadFrame();

    /// <summary>
    /// Raised when the WASM module appears stalled (no new frames for 200ms).
    /// </summary>
    event Action? WasmStalled;

    /// <summary>
    /// Number of frames that failed validation since last reset.
    /// </summary>
    long ErrorCount { get; }
}
```

- [ ] **Step 2: Commit**

```bash
git add src/A320Monitor.Core/Interfaces/ITelemetryReader.cs
git commit -m "feat: define ITelemetryReader interface with stale detection event"
```

---

### Task 8: MockTelemetryInjector — Basic Frame Writing

**Files:**
- Create: `src/A320Monitor.IPC/MockTelemetryInjector.cs`
- Create: `tests/A320Monitor.Tests/IPC/MockInjectorTests.cs`

- [ ] **Step 1: Write the failing test**

Create `tests/A320Monitor.Tests/IPC/MockInjectorTests.cs`:

```csharp
using A320Monitor.Core;
using A320Monitor.Core.Models;
using A320Monitor.IPC;
using FluentAssertions;

namespace A320Monitor.Tests.IPC;

public class MockInjectorTests : IDisposable
{
    private readonly string _filePath;

    public MockInjectorTests()
    {
        _filePath = Path.Combine(Path.GetTempPath(), $"telemetry_test_{Guid.NewGuid()}.bin");
    }

    public void Dispose()
    {
        if (File.Exists(_filePath)) File.Delete(_filePath);
    }

    [Fact]
    public void Write_CreatesFileWith532Bytes()
    {
        var injector = new MockTelemetryInjector(_filePath);
        injector.Write();

        File.Exists(_filePath).Should().BeTrue();
        new FileInfo(_filePath).Length.Should().Be(TelemetryFrame.FrameSize);
    }

    [Fact]
    public void Write_ProducesValidCrc()
    {
        var injector = new MockTelemetryInjector(_filePath);
        injector.Write();

        var bytes = File.ReadAllBytes(_filePath);
        TelemetryFrame.ValidateCrc(bytes).Should().BeTrue();
    }

    [Fact]
    public void Write_IncrementsSequenceId()
    {
        var injector = new MockTelemetryInjector(_filePath);
        injector.Write();
        injector.Write();

        var bytes = File.ReadAllBytes(_filePath);
        var (header, _, _) = TelemetryFrame.Deserialize(bytes);
        header.FrameSequenceId.Should().Be(2);
    }

    [Fact]
    public void Write_HasValidMagicBytes()
    {
        var injector = new MockTelemetryInjector(_filePath);
        injector.Write();

        var bytes = File.ReadAllBytes(_filePath);
        var (header, _, _) = TelemetryFrame.Deserialize(bytes);
        header.HasValidMagic().Should().BeTrue();
    }
}
```

- [ ] **Step 2: Run test to verify it fails**

```bash
dotnet test tests/A320Monitor.Tests --filter "MockInjectorTests" --verbosity normal
```

Expected: FAIL — `MockTelemetryInjector` does not exist.

- [ ] **Step 3: Implement MockTelemetryInjector (basic)**

Create `src/A320Monitor.IPC/MockTelemetryInjector.cs`:

```csharp
using A320Monitor.Core.Models;

namespace A320Monitor.IPC;

public class MockTelemetryInjector
{
    private readonly string _filePath;
    private TelemetryHeader _header;
    private TelemetryPayload _payload;

    public MockTelemetryInjector(string filePath)
    {
        _filePath = filePath;
        _header = TelemetryHeader.Create(version: 1, profileId: 1, sequenceId: 0);
        _payload = new TelemetryPayload();
    }

    public MockTelemetryInjector WithSimulationTime(double time)
    {
        _payload.SimulationTime = time;
        return this;
    }

    public MockTelemetryInjector WithPitch(float degrees)
    {
        _payload.PitchAngle = degrees;
        return this;
    }

    public MockTelemetryInjector WithBank(float degrees)
    {
        _payload.BankAngle = degrees;
        return this;
    }

    public MockTelemetryInjector WithAltitude(float feet)
    {
        _payload.BaroAltitude = feet;
        return this;
    }

    public MockTelemetryInjector WithRadioAltimeter(float feet)
    {
        _payload.RadioAltimeter = feet;
        return this;
    }

    public MockTelemetryInjector WithVerticalSpeed(float fpm)
    {
        _payload.VerticalSpeed = fpm;
        return this;
    }

    public MockTelemetryInjector WithIndicatedAirspeed(float knots)
    {
        _payload.IndicatedAirspeed = knots;
        return this;
    }

    public MockTelemetryInjector WithVerticalAccelerationG(float g)
    {
        _payload.VerticalAccelerationG = g;
        return this;
    }

    public MockTelemetryInjector WithGroundSpeed(float knots)
    {
        _payload.GroundSpeed = knots;
        return this;
    }

    public MockTelemetryInjector WithThrottleLeft(float value)
    {
        _payload.ThrottleLeftInput = value;
        return this;
    }

    public MockTelemetryInjector WithThrottleRight(float value)
    {
        _payload.ThrottleRightInput = value;
        return this;
    }

    public MockTelemetryInjector WithWeightOnWheels(bool left, bool right, bool nose)
    {
        _payload.WeightOnWheelsLeft = left ? 1.0f : 0.0f;
        _payload.WeightOnWheelsRight = right ? 1.0f : 0.0f;
        _payload.WeightOnWheelsNose = nose ? 1.0f : 0.0f;
        return this;
    }

    public MockTelemetryInjector WithGearLever(float position)
    {
        _payload.GearLeverPosition = position;
        return this;
    }

    public MockTelemetryInjector WithEngMasters(bool eng1, bool eng2)
    {
        _payload.EngMaster1 = eng1 ? 1.0f : 0.0f;
        _payload.EngMaster2 = eng2 ? 1.0f : 0.0f;
        return this;
    }

    public MockTelemetryInjector WithLocCaptured(bool captured)
    {
        _payload.LocCaptured = captured ? 1.0f : 0.0f;
        return this;
    }

    public MockTelemetryInjector WithGsCaptured(bool captured)
    {
        _payload.GsCaptured = captured ? 1.0f : 0.0f;
        return this;
    }

    public MockTelemetryInjector WithFcuAltitude(float feet)
    {
        _payload.FcuAltitudeTarget = feet;
        return this;
    }

    public MockTelemetryInjector WithParkingBrake(bool set)
    {
        _payload.ParkingBrake = set ? 1.0f : 0.0f;
        return this;
    }

    /// <summary>
    /// Writes the current frame to the file. Increments FrameSequenceId automatically.
    /// </summary>
    public void Write()
    {
        _header.FrameSequenceId++;
        var bytes = TelemetryFrame.Serialize(_header, _payload);
        File.WriteAllBytes(_filePath, bytes);
    }

    /// <summary>
    /// Resets all payload fields to zero, keeping the sequence counter.
    /// </summary>
    public MockTelemetryInjector Reset()
    {
        _payload = new TelemetryPayload();
        return this;
    }
}
```

- [ ] **Step 4: Run tests to verify they pass**

```bash
dotnet test tests/A320Monitor.Tests --filter "MockInjectorTests" --verbosity normal
```

Expected: 4 passed.

- [ ] **Step 5: Commit**

```bash
git add src/A320Monitor.IPC/MockTelemetryInjector.cs tests/A320Monitor.Tests/IPC/MockInjectorTests.cs
git commit -m "feat: implement MockTelemetryInjector with fluent API for TDD"
```

---

### Task 9: MockTelemetryInjector — Fluent API Roundtrip Test

**Files:**
- Modify: `tests/A320Monitor.Tests/IPC/MockInjectorTests.cs`

- [ ] **Step 1: Write the failing test**

Append to `MockInjectorTests.cs`:

```csharp
[Fact]
public void FluentApi_WritesCorrectValues()
{
    var injector = new MockTelemetryInjector(_filePath);
    injector
        .WithSimulationTime(100.5)
        .WithPitch(7.5f)
        .WithBank(-3.0f)
        .WithAltitude(3000f)
        .WithRadioAltimeter(850f)
        .WithVerticalSpeed(-800f)
        .WithIndicatedAirspeed(142f)
        .WithVerticalAccelerationG(1.05f)
        .WithGroundSpeed(155f)
        .WithThrottleLeft(0.85f)
        .WithWeightOnWheels(false, false, false)
        .WithEngMasters(true, true)
        .Write();

    var bytes = File.ReadAllBytes(_filePath);
    var (_, payload, _) = TelemetryFrame.Deserialize(bytes);

    payload.SimulationTime.Should().Be(100.5);
    payload.PitchAngle.Should().Be(7.5f);
    payload.BankAngle.Should().Be(-3.0f);
    payload.BaroAltitude.Should().Be(3000f);
    payload.RadioAltimeter.Should().Be(850f);
    payload.VerticalSpeed.Should().Be(-800f);
    payload.IndicatedAirspeed.Should().Be(142f);
    payload.VerticalAccelerationG.Should().Be(1.05f);
    payload.GroundSpeed.Should().Be(155f);
    payload.ThrottleLeftInput.Should().Be(0.85f);
    payload.WeightOnWheelsLeft.Should().Be(0f);
    payload.EngMaster1.Should().Be(1f);
}
```

- [ ] **Step 2: Run test to verify it passes (already implemented)**

```bash
dotnet test tests/A320Monitor.Tests --filter "FluentApi_WritesCorrectValues" --verbosity normal
```

Expected: PASS (fluent API already implemented in Task 8).

- [ ] **Step 3: Commit**

```bash
git add tests/A320Monitor.Tests/IPC/MockInjectorTests.cs
git commit -m "test: add fluent API roundtrip verification for MockTelemetryInjector"
```

---

### Task 10: PhysicsSimulator — Rotation Simulation

**Files:**
- Create: `src/A320Monitor.IPC/PhysicsSimulator.cs`
- Modify: `tests/A320Monitor.Tests/IPC/MockInjectorTests.cs`

- [ ] **Step 1: Write the failing test**

Append to `MockInjectorTests.cs`:

```csharp
[Fact]
public void SimulateRotation_Generates3DegreesPerSecondPitchRate()
{
    var injector = new MockTelemetryInjector(_filePath);
    var simulator = new PhysicsSimulator(injector);

    var frames = simulator.SimulateRotation(
        startPitch: 0f,
        targetPitch: 15f,
        rateDegreesPerSecond: 3.0f,
        startSimTime: 10.0
    );

    // At 3 deg/s from 0 to 15 degrees = 5 seconds = 100 frames at 20Hz
    frames.Should().HaveCount(100);

    // First frame should be near 0 pitch
    frames[0].PitchAngle.Should().BeApproximately(0.15f, 0.01f); // 3deg/s * 0.05s

    // Last frame should be at target
    frames[^1].PitchAngle.Should().BeApproximately(15.0f, 0.01f);

    // SimulationTime should increment by 0.05 per frame
    (frames[1].SimulationTime - frames[0].SimulationTime).Should().BeApproximately(0.05, 0.001);
}
```

- [ ] **Step 2: Run test to verify it fails**

```bash
dotnet test tests/A320Monitor.Tests --filter "SimulateRotation" --verbosity normal
```

Expected: FAIL — `PhysicsSimulator` does not exist.

- [ ] **Step 3: Implement PhysicsSimulator**

Create `src/A320Monitor.IPC/PhysicsSimulator.cs`:

```csharp
using A320Monitor.Core.Models;

namespace A320Monitor.IPC;

public class PhysicsSimulator
{
    private readonly MockTelemetryInjector _injector;
    private const double FrameInterval = 0.05; // 20Hz = 50ms

    public PhysicsSimulator(MockTelemetryInjector injector)
    {
        _injector = injector;
    }

    /// <summary>
    /// Generates frames simulating pitch rotation at a precise rate.
    /// Returns the payload of each frame for assertion.
    /// </summary>
    public List<TelemetryPayload> SimulateRotation(
        float startPitch, float targetPitch, float rateDegreesPerSecond, double startSimTime)
    {
        var duration = Math.Abs(targetPitch - startPitch) / rateDegreesPerSecond;
        var frameCount = (int)Math.Round(duration / FrameInterval);
        var direction = Math.Sign(targetPitch - startPitch);
        var payloads = new List<TelemetryPayload>();

        for (int i = 0; i < frameCount; i++)
        {
            var simTime = startSimTime + (i + 1) * FrameInterval;
            var pitch = startPitch + direction * rateDegreesPerSecond * (float)((i + 1) * FrameInterval);

            _injector
                .WithSimulationTime(simTime)
                .WithPitch(pitch)
                .Write();

            // Read back the written frame to return the payload
            var bytes = File.ReadAllBytes(GetFilePath());
            var (_, payload, _) = TelemetryFrame.Deserialize(bytes);
            payloads.Add(payload);
        }

        return payloads;
    }

    /// <summary>
    /// Generates frames simulating descent rate change.
    /// </summary>
    public List<TelemetryPayload> SimulateDescentRate(
        float startVS, float targetVS, float rampDurationSeconds, double startSimTime,
        float startAltitude = 3000f)
    {
        var frameCount = (int)Math.Round(rampDurationSeconds / FrameInterval);
        var vsStep = (targetVS - startVS) / frameCount;
        var payloads = new List<TelemetryPayload>();
        var altitude = startAltitude;

        for (int i = 0; i < frameCount; i++)
        {
            var simTime = startSimTime + (i + 1) * FrameInterval;
            var vs = startVS + vsStep * (i + 1);
            altitude += vs / 60f * (float)FrameInterval; // fpm to fps conversion

            _injector
                .WithSimulationTime(simTime)
                .WithVerticalSpeed(vs)
                .WithAltitude(altitude)
                .WithRadioAltimeter(altitude) // simplified: RA = baro alt
                .Write();

            var bytes = File.ReadAllBytes(GetFilePath());
            var (_, payload, _) = TelemetryFrame.Deserialize(bytes);
            payloads.Add(payload);
        }

        return payloads;
    }

    /// <summary>
    /// Generates frames simulating a bank turn.
    /// </summary>
    public List<TelemetryPayload> SimulateBankTurn(
        float startBank, float targetBank, float rateDegreesPerSecond, double startSimTime)
    {
        var duration = Math.Abs(targetBank - startBank) / rateDegreesPerSecond;
        var frameCount = (int)Math.Round(duration / FrameInterval);
        var direction = Math.Sign(targetBank - startBank);
        var payloads = new List<TelemetryPayload>();

        for (int i = 0; i < frameCount; i++)
        {
            var simTime = startSimTime + (i + 1) * FrameInterval;
            var bank = startBank + direction * rateDegreesPerSecond * (float)((i + 1) * FrameInterval);

            _injector
                .WithSimulationTime(simTime)
                .WithBank(bank)
                .Write();

            var bytes = File.ReadAllBytes(GetFilePath());
            var (_, payload, _) = TelemetryFrame.Deserialize(bytes);
            payloads.Add(payload);
        }

        return payloads;
    }

    private string GetFilePath()
    {
        // Access the file path through reflection or pass it in constructor
        // For simplicity, we'll use the injector's file path
        var field = typeof(MockTelemetryInjector).GetField("_filePath",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        return (string)field!.GetValue(_injector)!;
    }
}
```

- [ ] **Step 4: Refactor — expose file path cleanly**

Add to `MockTelemetryInjector.cs`:

```csharp
public string FilePath => _filePath;
```

Then update `PhysicsSimulator.GetFilePath()`:

```csharp
private string GetFilePath() => _injector.FilePath;
```

Remove the reflection-based approach.

- [ ] **Step 5: Run tests to verify they pass**

```bash
dotnet test tests/A320Monitor.Tests --filter "SimulateRotation" --verbosity normal
```

Expected: PASS.

- [ ] **Step 6: Commit**

```bash
git add src/A320Monitor.IPC/PhysicsSimulator.cs src/A320Monitor.IPC/MockTelemetryInjector.cs tests/A320Monitor.Tests/IPC/MockInjectorTests.cs
git commit -m "feat: implement PhysicsSimulator with rotation, descent, and bank simulations"
```

---

### Task 11: PhysicsSimulator — Descent Rate and Bank Turn Tests

**Files:**
- Modify: `tests/A320Monitor.Tests/IPC/MockInjectorTests.cs`

- [ ] **Step 1: Write descent rate test**

Append to `MockInjectorTests.cs`:

```csharp
[Fact]
public void SimulateDescentRate_RampsVerticalSpeed()
{
    var injector = new MockTelemetryInjector(_filePath);
    var simulator = new PhysicsSimulator(injector);

    var frames = simulator.SimulateDescentRate(
        startVS: 0f,
        targetVS: -1200f,
        rampDurationSeconds: 5f,
        startSimTime: 0.0,
        startAltitude: 3000f
    );

    frames.Should().HaveCount(100); // 5s at 20Hz
    frames[0].VerticalSpeed.Should().BeApproximately(-12f, 1f); // first step
    frames[^1].VerticalSpeed.Should().BeApproximately(-1200f, 1f);
    frames[^1].BaroAltitude.Should().BeLessThan(3000f); // altitude should decrease
}

[Fact]
public void SimulateBankTurn_ReachesTargetBank()
{
    var injector = new MockTelemetryInjector(_filePath);
    var simulator = new PhysicsSimulator(injector);

    var frames = simulator.SimulateBankTurn(
        startBank: 0f,
        targetBank: 25f,
        rateDegreesPerSecond: 5f,
        startSimTime: 0.0
    );

    frames.Should().HaveCount(100); // 5s at 20Hz
    frames[^1].BankAngle.Should().BeApproximately(25f, 0.01f);
}
```

- [ ] **Step 2: Run tests to verify they pass**

```bash
dotnet test tests/A320Monitor.Tests --filter "Simulate" --verbosity normal
```

Expected: 3 passed.

- [ ] **Step 3: Commit**

```bash
git add tests/A320Monitor.Tests/IPC/MockInjectorTests.cs
git commit -m "test: add descent rate and bank turn PhysicsSimulator tests"
```

---

## PHASE 4: IPC READER WITH VALIDATION

### Task 12: MemoryMappedTelemetryReader — Frame Validation

**Files:**
- Create: `src/A320Monitor.IPC/MemoryMappedTelemetryReader.cs`
- Create: `tests/A320Monitor.Tests/IPC/FrameValidationTests.cs`

- [ ] **Step 1: Write the failing tests**

Create `tests/A320Monitor.Tests/IPC/FrameValidationTests.cs`:

```csharp
using A320Monitor.Core.Models;
using A320Monitor.IPC;
using FluentAssertions;

namespace A320Monitor.Tests.IPC;

public class FrameValidationTests : IDisposable
{
    private readonly string _filePath;

    public FrameValidationTests()
    {
        _filePath = Path.Combine(Path.GetTempPath(), $"telemetry_test_{Guid.NewGuid()}.bin");
    }

    public void Dispose()
    {
        if (File.Exists(_filePath)) File.Delete(_filePath);
    }

    [Fact]
    public void ReadFrame_ValidFrame_ReturnsData()
    {
        var injector = new MockTelemetryInjector(_filePath);
        injector.WithPitch(5.0f).WithAltitude(3000f).Write();

        using var reader = new MemoryMappedTelemetryReader(_filePath);
        var result = reader.ReadFrame();

        result.Should().NotBeNull();
        result!.Value.Payload.PitchAngle.Should().Be(5.0f);
        result!.Value.Payload.BaroAltitude.Should().Be(3000f);
    }

    [Fact]
    public void ReadFrame_CorruptedCrc_ReturnsNull()
    {
        var injector = new MockTelemetryInjector(_filePath);
        injector.Write();

        // Corrupt the CRC footer
        var bytes = File.ReadAllBytes(_filePath);
        bytes[528] ^= 0xFF;
        File.WriteAllBytes(_filePath, bytes);

        using var reader = new MemoryMappedTelemetryReader(_filePath);
        var result = reader.ReadFrame();

        result.Should().BeNull();
        reader.ErrorCount.Should().Be(1);
    }

    [Fact]
    public void ReadFrame_InvalidMagicBytes_ReturnsNull()
    {
        var injector = new MockTelemetryInjector(_filePath);
        injector.Write();

        var bytes = File.ReadAllBytes(_filePath);
        bytes[0] = 0x00; // corrupt magic
        // Recompute CRC with corrupted magic
        var crc = A320Monitor.Core.Crc32.Compute(bytes, 0, 528);
        BitConverter.GetBytes(crc).CopyTo(bytes, 528);
        File.WriteAllBytes(_filePath, bytes);

        using var reader = new MemoryMappedTelemetryReader(_filePath);
        var result = reader.ReadFrame();

        result.Should().BeNull();
    }

    [Fact]
    public void ReadFrame_StaleFrame_ReturnsNull()
    {
        var injector = new MockTelemetryInjector(_filePath);
        injector.Write(); // seq 1

        using var reader = new MemoryMappedTelemetryReader(_filePath);
        reader.ReadFrame(); // reads seq 1
        var result = reader.ReadFrame(); // same seq 1 again = stale

        result.Should().BeNull();
    }

    [Fact]
    public void ReadFrame_NewFrame_ReturnsData()
    {
        var injector = new MockTelemetryInjector(_filePath);
        injector.Write(); // seq 1

        using var reader = new MemoryMappedTelemetryReader(_filePath);
        reader.ReadFrame(); // reads seq 1

        injector.WithPitch(10f).Write(); // seq 2
        var result = reader.ReadFrame();

        result.Should().NotBeNull();
        result!.Value.Payload.PitchAngle.Should().Be(10f);
    }
}
```

- [ ] **Step 2: Run test to verify it fails**

```bash
dotnet test tests/A320Monitor.Tests --filter "FrameValidationTests" --verbosity normal
```

Expected: FAIL — `MemoryMappedTelemetryReader` does not exist.

- [ ] **Step 3: Implement MemoryMappedTelemetryReader**

Create `src/A320Monitor.IPC/MemoryMappedTelemetryReader.cs`:

```csharp
using System.IO.MemoryMappedFiles;
using A320Monitor.Core;
using A320Monitor.Core.Interfaces;
using A320Monitor.Core.Models;

namespace A320Monitor.IPC;

public class MemoryMappedTelemetryReader : ITelemetryReader
{
    private readonly string _filePath;
    private ulong _lastSequenceId;
    private int _stalePollCount;

    public long ErrorCount { get; private set; }
    public event Action? WasmStalled;

    public MemoryMappedTelemetryReader(string filePath)
    {
        _filePath = filePath;
    }

    public (TelemetryHeader Header, TelemetryPayload Payload)? ReadFrame()
    {
        try
        {
            var buffer = File.ReadAllBytes(_filePath);
            if (buffer.Length < TelemetryFrame.FrameSize)
            {
                ErrorCount++;
                return null;
            }

            // Step 1: Validate magic bytes
            var (header, payload, storedCrc) = TelemetryFrame.Deserialize(buffer);
            if (!header.HasValidMagic())
            {
                ErrorCount++;
                return null;
            }

            // Step 2: Validate CRC32
            if (!TelemetryFrame.ValidateCrc(buffer))
            {
                ErrorCount++;
                return null;
            }

            // Step 3: Check for stale data
            if (header.FrameSequenceId <= _lastSequenceId)
            {
                _stalePollCount++;
                if (_stalePollCount >= 4) // 200ms at 20Hz
                    WasmStalled?.Invoke();
                return null;
            }

            _stalePollCount = 0;
            _lastSequenceId = header.FrameSequenceId;
            return (header, payload);
        }
        catch (IOException)
        {
            ErrorCount++;
            return null;
        }
    }

    public void Dispose()
    {
        // No unmanaged resources to clean up for file-based reading
    }
}
```

- [ ] **Step 4: Run tests to verify they pass**

```bash
dotnet test tests/A320Monitor.Tests --filter "FrameValidationTests" --verbosity normal
```

Expected: 5 passed.

- [ ] **Step 5: Commit**

```bash
git add src/A320Monitor.IPC/MemoryMappedTelemetryReader.cs tests/A320Monitor.Tests/IPC/FrameValidationTests.cs
git commit -m "feat: implement MemoryMappedTelemetryReader with CRC32/magic/stale validation"
```

---

### Task 13: Stale Detection — WasmStalled Event

**Files:**
- Create: `tests/A320Monitor.Tests/IPC/StaleDetectionTests.cs`

- [ ] **Step 1: Write the failing test**

Create `tests/A320Monitor.Tests/IPC/StaleDetectionTests.cs`:

```csharp
using A320Monitor.IPC;
using FluentAssertions;

namespace A320Monitor.Tests.IPC;

public class StaleDetectionTests : IDisposable
{
    private readonly string _filePath;

    public StaleDetectionTests()
    {
        _filePath = Path.Combine(Path.GetTempPath(), $"telemetry_test_{Guid.NewGuid()}.bin");
    }

    public void Dispose()
    {
        if (File.Exists(_filePath)) File.Delete(_filePath);
    }

    [Fact]
    public void WasmStalled_FiresAfter4ConsecutiveStaleReads()
    {
        var injector = new MockTelemetryInjector(_filePath);
        injector.Write(); // seq 1

        using var reader = new MemoryMappedTelemetryReader(_filePath);
        bool stalledFired = false;
        reader.WasmStalled += () => stalledFired = true;

        reader.ReadFrame(); // consumes seq 1, returns data

        // 4 consecutive stale reads (same seq 1)
        reader.ReadFrame(); // stale 1
        reader.ReadFrame(); // stale 2
        reader.ReadFrame(); // stale 3
        stalledFired.Should().BeFalse();

        reader.ReadFrame(); // stale 4 — should fire
        stalledFired.Should().BeTrue();
    }

    [Fact]
    public void WasmStalled_ResetsOnNewFrame()
    {
        var injector = new MockTelemetryInjector(_filePath);
        injector.Write(); // seq 1

        using var reader = new MemoryMappedTelemetryReader(_filePath);
        int stalledCount = 0;
        reader.WasmStalled += () => stalledCount++;

        reader.ReadFrame(); // consumes seq 1

        // 3 stale reads
        reader.ReadFrame();
        reader.ReadFrame();
        reader.ReadFrame();

        // New frame arrives — resets counter
        injector.Write(); // seq 2
        reader.ReadFrame();

        // 3 more stale reads — should NOT trigger (counter was reset)
        reader.ReadFrame();
        reader.ReadFrame();
        reader.ReadFrame();

        stalledCount.Should().Be(0);
    }
}
```

- [ ] **Step 2: Run tests to verify they pass**

```bash
dotnet test tests/A320Monitor.Tests --filter "StaleDetectionTests" --verbosity normal
```

Expected: 2 passed (already implemented in Task 12).

- [ ] **Step 3: Commit**

```bash
git add tests/A320Monitor.Tests/IPC/StaleDetectionTests.cs
git commit -m "test: add WasmStalled event tests for stale frame detection"
```

---

## CHECKPOINT: IPC FOUNDATION VERIFIED

At this point, the entire binary contract is proven:
- TelemetryHeader (16B), TelemetryPayload (512B), TelemetryFrame (532B) — serialization roundtrips
- CRC32 checksum — validates known inputs
- MockTelemetryInjector — writes frames with fluent API
- PhysicsSimulator — generates rate-of-change scenarios
- MemoryMappedTelemetryReader — validates magic, CRC, stale detection, fires WasmStalled

**Run full test suite before proceeding:**

```bash
dotnet test tests/A320Monitor.Tests --verbosity normal
```

Expected: All tests pass. If any fail, fix before continuing.

---

## PHASE 5: CORE LOGIC ENGINE

### Task 14: Flight Phase Enum and Core Models

**Files:**
- Create: `src/A320Monitor.Core/Models/FlightPhase.cs`
- Create: `src/A320Monitor.Core/Models/ExceedanceSeverity.cs`
- Create: `src/A320Monitor.Core/Models/ExceedanceEvent.cs`
- Create: `src/A320Monitor.Core/Models/StabilizedApproachGates.cs`
- Create: `src/A320Monitor.Core/Models/DampeningConfig.cs`

- [ ] **Step 1: Create FlightPhase enum**

Create `src/A320Monitor.Core/Models/FlightPhase.cs`:

```csharp
namespace A320Monitor.Core.Models;

public enum FlightPhase
{
    Preflight,
    TaxiOut,
    TakeoffRoll,
    Climb,
    Cruise,
    Descent,
    Approach,
    Landing,
    Rollout,
    TaxiIn
}
```

- [ ] **Step 2: Create ExceedanceSeverity enum**

Create `src/A320Monitor.Core/Models/ExceedanceSeverity.cs`:

```csharp
namespace A320Monitor.Core.Models;

public enum ExceedanceSeverity
{
    Caution,
    Warning
}
```

- [ ] **Step 3: Create ExceedanceEvent**

Create `src/A320Monitor.Core/Models/ExceedanceEvent.cs`:

```csharp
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
```

- [ ] **Step 4: Create StabilizedApproachGates**

Create `src/A320Monitor.Core/Models/StabilizedApproachGates.cs`:

```csharp
namespace A320Monitor.Core.Models;

public sealed record StabilizedApproachGates
{
    public required float ImcAltitudeAal { get; init; }
    public required float VmcAltitudeAal { get; init; }
}
```

- [ ] **Step 5: Create DampeningConfig**

Create `src/A320Monitor.Core/Models/DampeningConfig.cs`:

```csharp
namespace A320Monitor.Core.Models;

public sealed record DampeningConfig
{
    public required double SuppressionDurationSeconds { get; init; }
}
```

- [ ] **Step 6: Verify build**

```bash
dotnet build
```

Expected: Build succeeded.

- [ ] **Step 7: Commit**

```bash
git add src/A320Monitor.Core/Models/FlightPhase.cs src/A320Monitor.Core/Models/ExceedanceSeverity.cs src/A320Monitor.Core/Models/ExceedanceEvent.cs src/A320Monitor.Core/Models/StabilizedApproachGates.cs src/A320Monitor.Core/Models/DampeningConfig.cs
git commit -m "feat: define FlightPhase enum, ExceedanceEvent model, and config records"
```

---

### Task 15: IAircraftProfile Interface and ExceedanceThresholdSet

**Files:**
- Create: `src/A320Monitor.Core/Interfaces/IAircraftProfile.cs`
- Create: `src/A320Monitor.Core/Models/ExceedanceThresholdSet.cs`
- Create: `src/A320Monitor.Core/Models/PhaseTransitionRule.cs`

- [ ] **Step 1: Create ExceedanceThresholdSet**

Create `src/A320Monitor.Core/Models/ExceedanceThresholdSet.cs`:

```csharp
namespace A320Monitor.Core.Models;

public sealed record ParameterThreshold(float CautionThreshold, float WarningThreshold);

public sealed record ExceedanceThresholdSet
{
    // Stabilized Approach
    public required ParameterThreshold PitchHigh { get; init; }         // > threshold
    public required ParameterThreshold PitchLow { get; init; }          // < threshold (negative)
    public required ParameterThreshold SinkRate { get; init; }          // > threshold (absolute)
    public required ParameterThreshold BankAngle { get; init; }         // > threshold (absolute)
    public required ParameterThreshold AirspeedLow { get; init; }       // deviation below VAPP
    public required ParameterThreshold AirspeedHigh { get; init; }      // deviation above VAPP

    // Landing
    public required ParameterThreshold LandingG { get; init; }          // > threshold
    public required ParameterThreshold LandingSinkRate { get; init; }   // > threshold

    // Takeoff
    public required float TailstrikePitchWarning { get; init; }         // pitch > this AND RA < 50ft
    public required float TargetRotationRate { get; init; }             // deg/s
    public required float TargetRotationPitch { get; init; }            // degrees
    public required float NormalTouchdownPitchMin { get; init; }        // degrees
    public required float NormalTouchdownPitchMax { get; init; }        // degrees
}
```

- [ ] **Step 2: Create PhaseTransitionRule**

Create `src/A320Monitor.Core/Models/PhaseTransitionRule.cs`:

```csharp
namespace A320Monitor.Core.Models;

/// <summary>
/// A rule that evaluates a telemetry frame to determine if a phase transition should occur.
/// </summary>
public sealed record PhaseTransitionRule
{
    public required FlightPhase FromPhase { get; init; }
    public required FlightPhase ToPhase { get; init; }
    public required Func<TelemetryPayload, bool> Condition { get; init; }
    public string? Description { get; init; }
}
```

- [ ] **Step 3: Create IAircraftProfile**

Create `src/A320Monitor.Core/Interfaces/IAircraftProfile.cs`:

```csharp
using A320Monitor.Core.Models;

namespace A320Monitor.Core.Interfaces;

public interface IAircraftProfile
{
    string Name { get; }
    ushort ProfileId { get; }
    List<PhaseTransitionRule> PhaseTransitionRules { get; }
    ExceedanceThresholdSet ExceedanceThresholds { get; }
    DampeningConfig CruiseDampeningConfig { get; }
    StabilizedApproachGates StabilizedApproachGates { get; }
    float VappKnots { get; }
}
```

- [ ] **Step 4: Verify build**

```bash
dotnet build
```

Expected: Build succeeded.

- [ ] **Step 5: Commit**

```bash
git add src/A320Monitor.Core/Interfaces/IAircraftProfile.cs src/A320Monitor.Core/Models/ExceedanceThresholdSet.cs src/A320Monitor.Core/Models/PhaseTransitionRule.cs
git commit -m "feat: define IAircraftProfile interface with threshold and transition rule models"
```

---

### Task 16: FenixA320Profile — FCOM/FCTM Thresholds

**Files:**
- Create: `src/A320Monitor.Core/Profiles/FenixA320Profile.cs`
- Create: `tests/A320Monitor.Tests/Core/FenixA320ProfileTests.cs`

- [ ] **Step 1: Write the failing test**

Create `tests/A320Monitor.Tests/Core/FenixA320ProfileTests.cs`:

```csharp
using A320Monitor.Core.Models;
using A320Monitor.Core.Profiles;
using FluentAssertions;

namespace A320Monitor.Tests.Core;

public class FenixA320ProfileTests
{
    private readonly FenixA320Profile _profile = new();

    [Fact]
    public void StabilizedApproachGates_ImcIs1000ft()
    {
        _profile.StabilizedApproachGates.ImcAltitudeAal.Should().Be(1000f);
    }

    [Fact]
    public void StabilizedApproachGates_VmcIs500ft()
    {
        _profile.StabilizedApproachGates.VmcAltitudeAal.Should().Be(500f);
    }

    [Fact]
    public void SinkRate_CautionAt1000fpm()
    {
        _profile.ExceedanceThresholds.SinkRate.CautionThreshold.Should().Be(1000f);
    }

    [Fact]
    public void SinkRate_WarningAt1200fpm()
    {
        _profile.ExceedanceThresholds.SinkRate.WarningThreshold.Should().Be(1200f);
    }

    [Fact]
    public void PitchHigh_CautionAt10Degrees()
    {
        _profile.ExceedanceThresholds.PitchHigh.CautionThreshold.Should().Be(10.0f);
    }

    [Fact]
    public void PitchLow_CautionAtNegative2Point5()
    {
        _profile.ExceedanceThresholds.PitchLow.CautionThreshold.Should().Be(-2.5f);
    }

    [Fact]
    public void BankAngle_CautionAt7Degrees()
    {
        _profile.ExceedanceThresholds.BankAngle.CautionThreshold.Should().Be(7.0f);
    }

    [Fact]
    public void LandingG_WarningAt2Point6G()
    {
        _profile.ExceedanceThresholds.LandingG.WarningThreshold.Should().Be(2.6f);
    }

    [Fact]
    public void LandingSinkRate_WarningAt540fpm()
    {
        _profile.ExceedanceThresholds.LandingSinkRate.WarningThreshold.Should().Be(540f);
    }

    [Fact]
    public void TargetRotationRate_Is3DegreesPerSecond()
    {
        _profile.ExceedanceThresholds.TargetRotationRate.Should().Be(3.0f);
    }

    [Fact]
    public void CruiseDampening_Is10Seconds()
    {
        _profile.CruiseDampeningConfig.SuppressionDurationSeconds.Should().Be(10.0);
    }

    [Fact]
    public void PhaseTransitionRules_HasTransitionsForAllPhases()
    {
        _profile.PhaseTransitionRules.Should().NotBeEmpty();
        _profile.PhaseTransitionRules.Select(r => r.ToPhase).Distinct()
            .Should().Contain(FlightPhase.TaxiOut)
            .And.Contain(FlightPhase.TakeoffRoll)
            .And.Contain(FlightPhase.Climb);
    }
}
```

- [ ] **Step 2: Run test to verify it fails**

```bash
dotnet test tests/A320Monitor.Tests --filter "FenixA320ProfileTests" --verbosity normal
```

Expected: FAIL — `FenixA320Profile` does not exist.

- [ ] **Step 3: Implement FenixA320Profile**

Create `src/A320Monitor.Core/Profiles/FenixA320Profile.cs`:

```csharp
using A320Monitor.Core.Interfaces;
using A320Monitor.Core.Models;

namespace A320Monitor.Core.Profiles;

public sealed class FenixA320Profile : IAircraftProfile
{
    public string Name => "Fenix A320 (BFU)";
    public ushort ProfileId => 1;
    public float VappKnots => 137f; // default VAPP, can be overridden per approach

    public StabilizedApproachGates StabilizedApproachGates { get; } = new()
    {
        ImcAltitudeAal = 1000f,
        VmcAltitudeAal = 500f
    };

    public DampeningConfig CruiseDampeningConfig { get; } = new()
    {
        SuppressionDurationSeconds = 10.0
    };

    public ExceedanceThresholdSet ExceedanceThresholds { get; } = new()
    {
        // Stabilized Approach
        PitchHigh = new ParameterThreshold(CautionThreshold: 10.0f, WarningThreshold: 12.0f),
        PitchLow = new ParameterThreshold(CautionThreshold: -2.5f, WarningThreshold: -5.0f),
        SinkRate = new ParameterThreshold(CautionThreshold: 1000f, WarningThreshold: 1200f),
        BankAngle = new ParameterThreshold(CautionThreshold: 7.0f, WarningThreshold: 10.0f),
        AirspeedLow = new ParameterThreshold(CautionThreshold: 5f, WarningThreshold: 10f),    // deviation below VAPP
        AirspeedHigh = new ParameterThreshold(CautionThreshold: 10f, WarningThreshold: 15f),   // deviation above VAPP

        // Landing
        LandingG = new ParameterThreshold(CautionThreshold: 2.0f, WarningThreshold: 2.6f),
        LandingSinkRate = new ParameterThreshold(CautionThreshold: 360f, WarningThreshold: 540f),

        // Takeoff
        TailstrikePitchWarning = 10.0f,
        TargetRotationRate = 3.0f,
        TargetRotationPitch = 15.0f,
        NormalTouchdownPitchMin = 5.0f,
        NormalTouchdownPitchMax = 7.0f
    };

    public List<PhaseTransitionRule> PhaseTransitionRules { get; } = new()
    {
        // Preflight -> TaxiOut: engines started, parking brake released
        new PhaseTransitionRule
        {
            FromPhase = FlightPhase.Preflight,
            ToPhase = FlightPhase.TaxiOut,
            Description = "Engines started, parking brake released",
            Condition = p => p.EngMaster1 > 0.5f && p.EngMaster2 > 0.5f && p.ParkingBrake < 0.5f
        },
        // TaxiOut -> TakeoffRoll: throttle FLX/TOGA + GS > 90kt + WOW
        new PhaseTransitionRule
        {
            FromPhase = FlightPhase.TaxiOut,
            ToPhase = FlightPhase.TakeoffRoll,
            Description = "Throttle TOGA + GS > 90kt",
            Condition = p => p.ThrottleLeftInput > 0.85f && p.GroundSpeed > 90f
                && p.WeightOnWheelsLeft > 0.5f
        },
        // TakeoffRoll -> Climb: WOW false + positive VS
        new PhaseTransitionRule
        {
            FromPhase = FlightPhase.TakeoffRoll,
            ToPhase = FlightPhase.Climb,
            Description = "Airborne, positive climb",
            Condition = p => p.WeightOnWheelsLeft < 0.5f && p.WeightOnWheelsRight < 0.5f
                && p.VerticalSpeed > 100f
        },
        // Climb -> Cruise: within 200ft of FCU altitude + VS < 300fpm
        new PhaseTransitionRule
        {
            FromPhase = FlightPhase.Climb,
            ToPhase = FlightPhase.Cruise,
            Description = "Near FCU altitude, level flight",
            Condition = p => Math.Abs(p.BaroAltitude - p.FcuAltitudeTarget) < 200f
                && Math.Abs(p.VerticalSpeed) < 300f
        },
        // Cruise -> Descent: VS < -300fpm + altitude decreasing from cruise
        new PhaseTransitionRule
        {
            FromPhase = FlightPhase.Cruise,
            ToPhase = FlightPhase.Descent,
            Description = "Descending from cruise",
            Condition = p => p.VerticalSpeed < -300f
        },
        // Descent -> Approach: ILS captured OR below 3000ft RA in descent
        new PhaseTransitionRule
        {
            FromPhase = FlightPhase.Descent,
            ToPhase = FlightPhase.Approach,
            Description = "ILS captured or below 3000ft RA",
            Condition = p => (p.LocCaptured > 0.5f && p.GsCaptured > 0.5f)
                || (p.RadioAltimeter < 3000f && p.GearLeverPosition > 0.5f)
        },
        // Approach -> Landing: WOW true
        new PhaseTransitionRule
        {
            FromPhase = FlightPhase.Approach,
            ToPhase = FlightPhase.Landing,
            Description = "Weight on wheels",
            Condition = p => p.WeightOnWheelsLeft > 0.5f && p.WeightOnWheelsRight > 0.5f
        },
        // Landing -> Rollout: GS < 80kt
        new PhaseTransitionRule
        {
            FromPhase = FlightPhase.Landing,
            ToPhase = FlightPhase.Rollout,
            Description = "Deceleration below 80kt",
            Condition = p => p.GroundSpeed < 80f
        },
        // Rollout -> TaxiIn: GS < 20kt
        new PhaseTransitionRule
        {
            FromPhase = FlightPhase.Rollout,
            ToPhase = FlightPhase.TaxiIn,
            Description = "Taxi speed",
            Condition = p => p.GroundSpeed < 20f
        },
    };
}
```

- [ ] **Step 4: Run tests to verify they pass**

```bash
dotnet test tests/A320Monitor.Tests --filter "FenixA320ProfileTests" --verbosity normal
```

Expected: All passed.

- [ ] **Step 5: Commit**

```bash
git add src/A320Monitor.Core/Profiles/FenixA320Profile.cs tests/A320Monitor.Tests/Core/FenixA320ProfileTests.cs
git commit -m "feat: implement FenixA320Profile with FCOM/FCTM thresholds and phase rules"
```

---

### Task 17: FlightPhaseEngine

**Files:**
- Create: `src/A320Monitor.Core/Engines/FlightPhaseEngine.cs`
- Create: `tests/A320Monitor.Tests/Core/FlightPhaseEngineTests.cs`

- [ ] **Step 1: Write the failing tests**

Create `tests/A320Monitor.Tests/Core/FlightPhaseEngineTests.cs`:

```csharp
using A320Monitor.Core.Engines;
using A320Monitor.Core.Models;
using A320Monitor.Core.Profiles;
using A320Monitor.IPC;
using FluentAssertions;

namespace A320Monitor.Tests.Core;

public class FlightPhaseEngineTests : IDisposable
{
    private readonly string _filePath;
    private readonly MockTelemetryInjector _injector;
    private readonly FlightPhaseEngine _engine;

    public FlightPhaseEngineTests()
    {
        _filePath = Path.Combine(Path.GetTempPath(), $"telemetry_test_{Guid.NewGuid()}.bin");
        _injector = new MockTelemetryInjector(_filePath);
        _engine = new FlightPhaseEngine(new FenixA320Profile());
    }

    public void Dispose()
    {
        if (File.Exists(_filePath)) File.Delete(_filePath);
    }

    [Fact]
    public void InitialPhase_IsPreflight()
    {
        _engine.CurrentPhase.Should().Be(FlightPhase.Preflight);
    }

    [Fact]
    public void PreflightToTaxiOut_WhenEnginesStartedAndBrakeReleased()
    {
        var payload = new TelemetryPayload
        {
            EngMaster1 = 1.0f,
            EngMaster2 = 1.0f,
            ParkingBrake = 0.0f
        };

        _engine.ProcessFrame(payload);
        _engine.CurrentPhase.Should().Be(FlightPhase.TaxiOut);
    }

    [Fact]
    public void TaxiOutToTakeoffRoll_WhenTogaAndHighSpeed()
    {
        // First get to TaxiOut
        _engine.ProcessFrame(new TelemetryPayload
        {
            EngMaster1 = 1.0f, EngMaster2 = 1.0f, ParkingBrake = 0.0f
        });

        // Then trigger TakeoffRoll
        _engine.ProcessFrame(new TelemetryPayload
        {
            EngMaster1 = 1.0f, EngMaster2 = 1.0f, ParkingBrake = 0.0f,
            ThrottleLeftInput = 0.95f, GroundSpeed = 95f,
            WeightOnWheelsLeft = 1.0f
        });

        _engine.CurrentPhase.Should().Be(FlightPhase.TakeoffRoll);
    }

    [Fact]
    public void TakeoffRollToClimb_WhenAirborne()
    {
        // Advance to TakeoffRoll
        _engine.ProcessFrame(new TelemetryPayload
        {
            EngMaster1 = 1.0f, EngMaster2 = 1.0f, ParkingBrake = 0.0f
        });
        _engine.ProcessFrame(new TelemetryPayload
        {
            ThrottleLeftInput = 0.95f, GroundSpeed = 95f, WeightOnWheelsLeft = 1.0f,
            EngMaster1 = 1.0f, EngMaster2 = 1.0f
        });

        // Airborne
        _engine.ProcessFrame(new TelemetryPayload
        {
            WeightOnWheelsLeft = 0.0f, WeightOnWheelsRight = 0.0f,
            VerticalSpeed = 1500f
        });

        _engine.CurrentPhase.Should().Be(FlightPhase.Climb);
    }

    [Fact]
    public void PhaseChange_FiresEvent()
    {
        FlightPhase? newPhase = null;
        _engine.PhaseChanged += (from, to) => newPhase = to;

        _engine.ProcessFrame(new TelemetryPayload
        {
            EngMaster1 = 1.0f, EngMaster2 = 1.0f, ParkingBrake = 0.0f
        });

        newPhase.Should().Be(FlightPhase.TaxiOut);
    }

    [Fact]
    public void NoTransition_WhenConditionNotMet()
    {
        _engine.ProcessFrame(new TelemetryPayload
        {
            EngMaster1 = 0.0f, EngMaster2 = 0.0f, ParkingBrake = 1.0f
        });

        _engine.CurrentPhase.Should().Be(FlightPhase.Preflight);
    }
}
```

- [ ] **Step 2: Run test to verify it fails**

```bash
dotnet test tests/A320Monitor.Tests --filter "FlightPhaseEngineTests" --verbosity normal
```

Expected: FAIL — `FlightPhaseEngine` does not exist.

- [ ] **Step 3: Implement FlightPhaseEngine**

Create `src/A320Monitor.Core/Engines/FlightPhaseEngine.cs`:

```csharp
using A320Monitor.Core.Interfaces;
using A320Monitor.Core.Models;

namespace A320Monitor.Core.Engines;

public sealed class FlightPhaseEngine
{
    private readonly IAircraftProfile _profile;

    public FlightPhase CurrentPhase { get; private set; } = FlightPhase.Preflight;
    public double PhaseEntrySimTime { get; private set; }

    public event Action<FlightPhase, FlightPhase>? PhaseChanged;

    public FlightPhaseEngine(IAircraftProfile profile)
    {
        _profile = profile;
    }

    public void ProcessFrame(TelemetryPayload payload)
    {
        foreach (var rule in _profile.PhaseTransitionRules)
        {
            if (rule.FromPhase != CurrentPhase)
                continue;

            if (rule.Condition(payload))
            {
                var previous = CurrentPhase;
                CurrentPhase = rule.ToPhase;
                PhaseEntrySimTime = payload.SimulationTime;
                PhaseChanged?.Invoke(previous, CurrentPhase);
                return; // only one transition per frame
            }
        }
    }
}
```

- [ ] **Step 4: Run tests to verify they pass**

```bash
dotnet test tests/A320Monitor.Tests --filter "FlightPhaseEngineTests" --verbosity normal
```

Expected: 5 passed.

- [ ] **Step 5: Commit**

```bash
git add src/A320Monitor.Core/Engines/FlightPhaseEngine.cs tests/A320Monitor.Tests/Core/FlightPhaseEngineTests.cs
git commit -m "feat: implement FlightPhaseEngine 10-phase state machine"
```

---

### Task 17b: Cruise Dampening Logic

**Files:**
- Modify: `src/A320Monitor.Core/Engines/FlightPhaseEngine.cs`
- Modify: `tests/A320Monitor.Tests/Core/FlightPhaseEngineTests.cs`

- [ ] **Step 1: Write the failing test**

Append to `tests/A320Monitor.Tests/Core/FlightPhaseEngineTests.cs`:

```csharp
[Fact]
public void CruiseDampening_IsSuppressedFor10SecondsAfterEntry()
{
    // Advance to Cruise
    _engine.ProcessFrame(new TelemetryPayload { EngMaster1 = 1, EngMaster2 = 1, ParkingBrake = 0 });
    _engine.ProcessFrame(new TelemetryPayload { ThrottleLeftInput = 0.95f, GroundSpeed = 95f, WeightOnWheelsLeft = 1, EngMaster1 = 1, EngMaster2 = 1 });
    _engine.ProcessFrame(new TelemetryPayload { WeightOnWheelsLeft = 0, WeightOnWheelsRight = 0, VerticalSpeed = 1500f });
    _engine.ProcessFrame(new TelemetryPayload { BaroAltitude = 35000, FcuAltitudeTarget = 35000, VerticalSpeed = 0, SimulationTime = 100.0 });

    _engine.CurrentPhase.Should().Be(FlightPhase.Cruise);
    _engine.PhaseEntrySimTime.Should().Be(100.0);

    // Within 10s of cruise entry — dampened
    _engine.IsCruiseDampened(105.0).Should().BeTrue();

    // After 10s — no longer dampened
    _engine.IsCruiseDampened(111.0).Should().BeFalse();
}
```

- [ ] **Step 2: Run test to verify it fails**

```bash
dotnet test tests/A320Monitor.Tests --filter "CruiseDampening" --verbosity normal
```

Expected: FAIL — `IsCruiseDampened` method does not exist.

- [ ] **Step 3: Implement cruise dampening**

Add to `src/A320Monitor.Core/Engines/FlightPhaseEngine.cs`:

```csharp
public bool IsCruiseDampened(double currentSimTime)
{
    if (CurrentPhase != FlightPhase.Cruise)
        return false;

    var elapsed = currentSimTime - PhaseEntrySimTime;
    return elapsed < _profile.CruiseDampeningConfig.SuppressionDurationSeconds;
}
```

- [ ] **Step 4: Run test to verify it passes**

```bash
dotnet test tests/A320Monitor.Tests --filter "CruiseDampening" --verbosity normal
```

Expected: PASS.

- [ ] **Step 5: Commit**

```bash
git add src/A320Monitor.Core/Engines/FlightPhaseEngine.cs tests/A320Monitor.Tests/Core/FlightPhaseEngineTests.cs
git commit -m "feat: add cruise dampening logic to FlightPhaseEngine (10s suppression window)"
```

---

### Task 18: ExceedanceEngine — Stabilized Approach Detection

**Files:**
- Create: `src/A320Monitor.Core/Engines/ExceedanceEngine.cs`
- Create: `tests/A320Monitor.Tests/Core/ExceedanceEngineTests.cs`

- [ ] **Step 1: Write the failing tests**

Create `tests/A320Monitor.Tests/Core/ExceedanceEngineTests.cs`:

```csharp
using A320Monitor.Core.Engines;
using A320Monitor.Core.Models;
using A320Monitor.Core.Profiles;
using FluentAssertions;

namespace A320Monitor.Tests.Core;

public class ExceedanceEngineTests
{
    private readonly FenixA320Profile _profile = new();
    private readonly ExceedanceEngine _engine;
    private readonly List<ExceedanceEvent> _events = new();

    public ExceedanceEngineTests()
    {
        _engine = new ExceedanceEngine(_profile);
        _engine.ExceedanceDetected += e => _events.Add(e);
    }

    [Fact]
    public void SinkRate_999fpm_NoExceedance()
    {
        _engine.ProcessFrame(FlightPhase.Approach, new TelemetryPayload
        {
            VerticalSpeed = -999f,
            RadioAltimeter = 800f,
            SimulationTime = 1.0
        }, isApproachArmed: true);

        _events.Should().BeEmpty();
    }

    [Fact]
    public void SinkRate_1000fpm_CautionTriggered()
    {
        _engine.ProcessFrame(FlightPhase.Approach, new TelemetryPayload
        {
            VerticalSpeed = -1000f,
            RadioAltimeter = 800f,
            SimulationTime = 1.0
        }, isApproachArmed: true);

        _events.Should().ContainSingle()
            .Which.Severity.Should().Be(ExceedanceSeverity.Caution);
        _events[0].Parameter.Should().Be("SinkRate");
    }

    [Fact]
    public void SinkRate_1200fpm_WarningTriggered()
    {
        _engine.ProcessFrame(FlightPhase.Approach, new TelemetryPayload
        {
            VerticalSpeed = -1200f,
            RadioAltimeter = 800f,
            SimulationTime = 1.0
        }, isApproachArmed: true);

        _events.Should().Contain(e => e.Severity == ExceedanceSeverity.Warning && e.Parameter == "SinkRate");
    }

    [Fact]
    public void PitchHigh_10Degrees_CautionTriggered()
    {
        _engine.ProcessFrame(FlightPhase.Approach, new TelemetryPayload
        {
            PitchAngle = 10.0f,
            RadioAltimeter = 800f,
            SimulationTime = 1.0
        }, isApproachArmed: true);

        _events.Should().Contain(e => e.Parameter == "PitchHigh" && e.Severity == ExceedanceSeverity.Caution);
    }

    [Fact]
    public void PitchLow_Negative2Point5_CautionTriggered()
    {
        _engine.ProcessFrame(FlightPhase.Approach, new TelemetryPayload
        {
            PitchAngle = -2.5f,
            RadioAltimeter = 800f,
            SimulationTime = 1.0
        }, isApproachArmed: true);

        _events.Should().Contain(e => e.Parameter == "PitchLow" && e.Severity == ExceedanceSeverity.Caution);
    }

    [Fact]
    public void BankAngle_7Degrees_CautionTriggered()
    {
        _engine.ProcessFrame(FlightPhase.Approach, new TelemetryPayload
        {
            BankAngle = 7.0f,
            RadioAltimeter = 800f,
            SimulationTime = 1.0
        }, isApproachArmed: true);

        _events.Should().Contain(e => e.Parameter == "BankAngle" && e.Severity == ExceedanceSeverity.Caution);
    }

    [Fact]
    public void BankAngle_10Degrees_WarningTriggered()
    {
        _engine.ProcessFrame(FlightPhase.Approach, new TelemetryPayload
        {
            BankAngle = 10.0f,
            RadioAltimeter = 800f,
            SimulationTime = 1.0
        }, isApproachArmed: true);

        _events.Should().Contain(e => e.Parameter == "BankAngle" && e.Severity == ExceedanceSeverity.Warning);
    }

    [Fact]
    public void NotArmed_NoExceedance()
    {
        _engine.ProcessFrame(FlightPhase.Approach, new TelemetryPayload
        {
            VerticalSpeed = -1500f,
            RadioAltimeter = 800f,
            SimulationTime = 1.0
        }, isApproachArmed: false);

        _events.Should().BeEmpty();
    }
}
```

- [ ] **Step 2: Run test to verify it fails**

```bash
dotnet test tests/A320Monitor.Tests --filter "ExceedanceEngineTests" --verbosity normal
```

Expected: FAIL — `ExceedanceEngine` does not exist.

- [ ] **Step 3: Implement ExceedanceEngine**

Create `src/A320Monitor.Core/Engines/ExceedanceEngine.cs`:

```csharp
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

        // Only check at touchdown (WOW just became true — caller should handle this)
        CheckThreshold(phase, payload, "LandingG", payload.VerticalAccelerationG, t.LandingG);
        CheckThreshold(phase, payload, "LandingSinkRate", Math.Abs(payload.VerticalSpeed), t.LandingSinkRate);
    }

    private void CheckTakeoff(FlightPhase phase, TelemetryPayload payload)
    {
        var t = _profile.ExceedanceThresholds;

        // Tailstrike warning: pitch > threshold AND RA < 50ft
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
```

- [ ] **Step 4: Run tests to verify they pass**

```bash
dotnet test tests/A320Monitor.Tests --filter "ExceedanceEngineTests" --verbosity normal
```

Expected: 8 passed.

- [ ] **Step 5: Commit**

```bash
git add src/A320Monitor.Core/Engines/ExceedanceEngine.cs tests/A320Monitor.Tests/Core/ExceedanceEngineTests.cs
git commit -m "feat: implement ExceedanceEngine with tiered CAUTION/WARNING detection"
```

---

### Task 19: Landing Detection Tests

**Files:**
- Create: `tests/A320Monitor.Tests/Core/LandingDetectionTests.cs`

- [ ] **Step 1: Write the tests**

Create `tests/A320Monitor.Tests/Core/LandingDetectionTests.cs`:

```csharp
using A320Monitor.Core.Engines;
using A320Monitor.Core.Models;
using A320Monitor.Core.Profiles;
using FluentAssertions;

namespace A320Monitor.Tests.Core;

public class LandingDetectionTests
{
    private readonly ExceedanceEngine _engine;
    private readonly List<ExceedanceEvent> _events = new();

    public LandingDetectionTests()
    {
        _engine = new ExceedanceEngine(new FenixA320Profile());
        _engine.ExceedanceDetected += e => _events.Add(e);
    }

    [Fact]
    public void HardLanding_GForceAbove2Point6_Warning()
    {
        _engine.ProcessFrame(FlightPhase.Landing, new TelemetryPayload
        {
            VerticalAccelerationG = 2.8f,
            VerticalSpeed = -300f,
            SimulationTime = 1.0
        }, isApproachArmed: false);

        _events.Should().Contain(e =>
            e.Parameter == "LandingG" && e.Severity == ExceedanceSeverity.Warning);
    }

    [Fact]
    public void HardLanding_GForceAbove2Point0_Caution()
    {
        _engine.ProcessFrame(FlightPhase.Landing, new TelemetryPayload
        {
            VerticalAccelerationG = 2.2f,
            VerticalSpeed = -300f,
            SimulationTime = 1.0
        }, isApproachArmed: false);

        _events.Should().Contain(e =>
            e.Parameter == "LandingG" && e.Severity == ExceedanceSeverity.Caution);
    }

    [Fact]
    public void HardLanding_SinkRateAbove540_Warning()
    {
        _engine.ProcessFrame(FlightPhase.Landing, new TelemetryPayload
        {
            VerticalAccelerationG = 1.5f,
            VerticalSpeed = -550f,
            SimulationTime = 1.0
        }, isApproachArmed: false);

        _events.Should().Contain(e =>
            e.Parameter == "LandingSinkRate" && e.Severity == ExceedanceSeverity.Warning);
    }

    [Fact]
    public void NormalLanding_NoExceedance()
    {
        _engine.ProcessFrame(FlightPhase.Landing, new TelemetryPayload
        {
            VerticalAccelerationG = 1.3f,
            VerticalSpeed = -200f,
            SimulationTime = 1.0
        }, isApproachArmed: false);

        _events.Should().BeEmpty();
    }

    [Fact]
    public void TailstrikeWarning_HighPitchLowRA()
    {
        _engine.ProcessFrame(FlightPhase.TakeoffRoll, new TelemetryPayload
        {
            PitchAngle = 11.0f,
            RadioAltimeter = 30f,
            SimulationTime = 1.0
        }, isApproachArmed: false);

        _events.Should().Contain(e =>
            e.Parameter == "Tailstrike" && e.Severity == ExceedanceSeverity.Warning);
    }
}
```

- [ ] **Step 2: Run tests to verify they pass**

```bash
dotnet test tests/A320Monitor.Tests --filter "LandingDetectionTests" --verbosity normal
```

Expected: 5 passed.

- [ ] **Step 3: Commit**

```bash
git add tests/A320Monitor.Tests/Core/LandingDetectionTests.cs
git commit -m "test: add landing detection and tailstrike boundary tests"
```

---

### Task 20: IExceedanceLogger and Serilog Integration

**Files:**
- Create: `src/A320Monitor.Core/Interfaces/IExceedanceLogger.cs`

- [ ] **Step 1: Create IExceedanceLogger interface**

Create `src/A320Monitor.Core/Interfaces/IExceedanceLogger.cs`:

```csharp
using A320Monitor.Core.Models;

namespace A320Monitor.Core.Interfaces;

public interface IExceedanceLogger
{
    void LogExceedance(ExceedanceEvent exceedance);
}
```

- [ ] **Step 2: Commit**

```bash
git add src/A320Monitor.Core/Interfaces/IExceedanceLogger.cs
git commit -m "feat: define IExceedanceLogger interface for Serilog integration"
```

---

## CHECKPOINT: CORE ENGINE VERIFIED

Run the full test suite:

```bash
dotnet test tests/A320Monitor.Tests --verbosity normal
```

Expected: All tests pass. The IPC pipe and Core Logic Engine are proven.

---

## PHASE 6: WEB/SIGNALR LAYER

### Task 21: DTO Definitions

**Files:**
- Create: `src/A320Monitor.Web/Dtos/TelemetryDto.cs`
- Create: `src/A320Monitor.Web/Dtos/ExceedanceDto.cs`
- Create: `src/A320Monitor.Web/Dtos/PhaseChangeDto.cs`
- Create: `src/A320Monitor.Web/Dtos/HealthDto.cs`

- [ ] **Step 1: Create TelemetryDto**

Create `src/A320Monitor.Web/Dtos/TelemetryDto.cs`:

```csharp
using A320Monitor.Core.Models;

namespace A320Monitor.Web.Dtos;

public sealed record TelemetryDto
{
    // Flight Controls
    public float ThrottleL { get; init; }
    public float ThrottleR { get; init; }

    // Primary Flight Data
    public float Ias { get; init; }
    public float Altitude { get; init; }
    public float Ra { get; init; }
    public float Pitch { get; init; }
    public float Bank { get; init; }
    public float Vs { get; init; }
    public float Gs { get; init; }
    public float Mach { get; init; }
    public float HdgMag { get; init; }
    public float LocDev { get; init; }
    public float GsDev { get; init; }
    public float GLoad { get; init; }

    // Engines
    public float N1L { get; init; }
    public float N1R { get; init; }
    public float EgtL { get; init; }
    public float EgtR { get; init; }

    // Autoflight
    public bool Ap1 { get; init; }
    public bool Ap2 { get; init; }
    public bool Athr { get; init; }
    public float FcuAlt { get; init; }
    public float FcuSpd { get; init; }
    public float FcuHdg { get; init; }
    public float FcuVs { get; init; }

    // Gear & Ground
    public float GearLever { get; init; }
    public bool Wow { get; init; }

    // Meta
    public double SimTime { get; init; }
    public ulong FrameId { get; init; }

    public static TelemetryDto FromPayload(TelemetryPayload p, ulong frameId) => new()
    {
        ThrottleL = p.ThrottleLeftInput,
        ThrottleR = p.ThrottleRightInput,
        Ias = p.IndicatedAirspeed,
        Altitude = p.BaroAltitude,
        Ra = p.RadioAltimeter,
        Pitch = p.PitchAngle,
        Bank = p.BankAngle,
        Vs = p.VerticalSpeed,
        Gs = p.GroundSpeed,
        Mach = p.MachNumber,
        HdgMag = p.HeadingMagnetic,
        LocDev = p.LocDeviation,
        GsDev = p.GsDeviation,
        GLoad = p.VerticalAccelerationG,
        N1L = p.Engine1N1,
        N1R = p.Engine2N1,
        EgtL = p.Engine1EGT,
        EgtR = p.Engine2EGT,
        Ap1 = p.Ap1Engaged > 0.5f,
        Ap2 = p.Ap2Engaged > 0.5f,
        Athr = p.AthrEngaged > 0.5f,
        FcuAlt = p.FcuAltitudeTarget,
        FcuSpd = p.FcuSpeedTarget,
        FcuHdg = p.FcuHeadingTarget,
        FcuVs = p.FcuVsTarget,
        GearLever = p.GearLeverPosition,
        Wow = p.WeightOnWheelsLeft > 0.5f || p.WeightOnWheelsRight > 0.5f,
        SimTime = p.SimulationTime,
        FrameId = frameId
    };
}
```

- [ ] **Step 2: Create ExceedanceDto**

Create `src/A320Monitor.Web/Dtos/ExceedanceDto.cs`:

```csharp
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
```

- [ ] **Step 3: Create PhaseChangeDto**

Create `src/A320Monitor.Web/Dtos/PhaseChangeDto.cs`:

```csharp
namespace A320Monitor.Web.Dtos;

public sealed record PhaseChangeDto
{
    public required string FromPhase { get; init; }
    public required string ToPhase { get; init; }
    public required string Timestamp { get; init; }
}
```

- [ ] **Step 4: Create HealthDto**

Create `src/A320Monitor.Web/Dtos/HealthDto.cs`:

```csharp
namespace A320Monitor.Web.Dtos;

public sealed record HealthDto
{
    public required bool WasmAlive { get; init; }
    public required long ErrorCount { get; init; }
    public required ulong LastFrameId { get; init; }
    public required string Timestamp { get; init; }
}
```

- [ ] **Step 5: Verify build**

```bash
dotnet build
```

Expected: Build succeeded.

- [ ] **Step 6: Commit**

```bash
git add src/A320Monitor.Web/Dtos/
git commit -m "feat: define SignalR DTOs for telemetry, exceedance, phase, and health"
```

---

### Task 22: TelemetryHub SignalR Hub

**Files:**
- Create: `src/A320Monitor.Web/Hubs/TelemetryHub.cs`

- [ ] **Step 1: Implement TelemetryHub**

Create `src/A320Monitor.Web/Hubs/TelemetryHub.cs`:

```csharp
using Microsoft.AspNetCore.SignalR;

namespace A320Monitor.Web.Hubs;

public sealed class TelemetryHub : Hub
{
    public async Task Subscribe()
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, "telemetry");
    }

    public async Task Unsubscribe()
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, "telemetry");
    }
}
```

- [ ] **Step 2: Commit**

```bash
git add src/A320Monitor.Web/Hubs/TelemetryHub.cs
git commit -m "feat: implement TelemetryHub SignalR hub with subscribe/unsubscribe"
```

---

### Task 23: TelemetryBroadcastService — BackgroundService Bridge

**Files:**
- Create: `src/A320Monitor.Web/Services/TelemetryBroadcastService.cs`

- [ ] **Step 1: Implement TelemetryBroadcastService**

Create `src/A320Monitor.Web/Services/TelemetryBroadcastService.cs`:

```csharp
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

                // Process phase transitions
                _phaseEngine.ProcessFrame(payload);

                // Arm approach monitoring at gate altitude
                var gates = _profile.StabilizedApproachGates;
                if (_phaseEngine.CurrentPhase == FlightPhase.Approach)
                {
                    var gateAlt = gates.ImcAltitudeAal; // default to IMC
                    _approachArmed = payload.RadioAltimeter <= gateAlt;
                }
                else
                {
                    _approachArmed = false;
                }

                // Process exceedances
                _exceedanceEngine.ProcessFrame(_phaseEngine.CurrentPhase, payload, _approachArmed);

                // Broadcast telemetry at full 20Hz
                var dto = TelemetryDto.FromPayload(payload, _lastFrameId);
                await _hubContext.Clients.Group("telemetry").SendAsync("ReceiveTelemetry", dto, stoppingToken);
            }

            // Health broadcast at 1Hz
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
```

- [ ] **Step 2: Verify build**

```bash
dotnet build
```

Expected: Build succeeded.

- [ ] **Step 3: Commit**

```bash
git add src/A320Monitor.Web/Services/TelemetryBroadcastService.cs
git commit -m "feat: implement TelemetryBroadcastService IPC-to-SignalR bridge at 20Hz"
```

---

### Task 24: Program.cs — Kestrel Configuration

**Files:**
- Modify: `src/A320Monitor.Web/Program.cs`

- [ ] **Step 1: Implement Program.cs**

Replace `src/A320Monitor.Web/Program.cs` with:

```csharp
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

// Configure Kestrel on 0.0.0.0:8084
builder.WebHost.ConfigureKestrel(options =>
{
    options.ListenAnyIP(8084);
});

// Register services
builder.Services.AddSignalR();

var telemetryPath = builder.Configuration.GetValue<string>("TelemetryFilePath")
    ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "telemetry.bin"); // default for dev

builder.Services.AddSingleton<IAircraftProfile, FenixA320Profile>();
builder.Services.AddSingleton<ITelemetryReader>(sp => new MemoryMappedTelemetryReader(telemetryPath));
builder.Services.AddSingleton<FlightPhaseEngine>(sp =>
    new FlightPhaseEngine(sp.GetRequiredService<IAircraftProfile>()));
builder.Services.AddSingleton<ExceedanceEngine>(sp =>
    new ExceedanceEngine(sp.GetRequiredService<IAircraftProfile>()));
builder.Services.AddSingleton<IExceedanceLogger, SerilogExceedanceLogger>();
builder.Services.AddHostedService<TelemetryBroadcastService>();

// CORS for Vite dev server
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

// Serilog exceedance logger implementation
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
```

- [ ] **Step 2: Verify build**

```bash
dotnet build
```

Expected: Build succeeded.

- [ ] **Step 3: Commit**

```bash
git add src/A320Monitor.Web/Program.cs
git commit -m "feat: configure Kestrel on 0.0.0.0:8084 with SignalR, Serilog, and DI"
```

---

## PHASE 7: REACT FRONTEND

### Task 25: Scaffold Vite + React + TypeScript Project

**Files:**
- Create: `src/A320Monitor.Client/` (entire scaffold)

- [ ] **Step 1: Create Vite project**

```bash
cd "F:/Fenix Monitor project/src"
npm create vite@latest A320Monitor.Client -- --template react-ts
cd A320Monitor.Client
npm install
```

- [ ] **Step 2: Install dependencies**

```bash
cd "F:/Fenix Monitor project/src/A320Monitor.Client"
npm install zustand @microsoft/signalr
npm install -D tailwindcss @tailwindcss/vite
```

- [ ] **Step 3: Configure Tailwind CSS**

Replace `src/A320Monitor.Client/src/index.css` with:

```css
@import "tailwindcss";
```

Edit `src/A320Monitor.Client/vite.config.ts`:

```typescript
import { defineConfig } from 'vite';
import react from '@vitejs/plugin-react';
import tailwindcss from '@tailwindcss/vite';

export default defineConfig({
  plugins: [react(), tailwindcss()],
  server: {
    port: 5173,
    proxy: {
      '/hubs': {
        target: 'http://localhost:8084',
        ws: true,
      },
    },
  },
});
```

- [ ] **Step 4: Verify dev server starts**

```bash
cd "F:/Fenix Monitor project/src/A320Monitor.Client"
npx vite --host 0.0.0.0 &
sleep 3
kill %1 2>/dev/null
```

Expected: Vite dev server starts on port 5173.

- [ ] **Step 5: Commit**

```bash
cd "F:/Fenix Monitor project"
git add src/A320Monitor.Client/
git commit -m "chore: scaffold React + TypeScript + Vite + Tailwind frontend"
```

---

### Task 26: TypeScript Types and Zustand Store

**Files:**
- Create: `src/A320Monitor.Client/src/types/telemetry.ts`
- Create: `src/A320Monitor.Client/src/stores/telemetryStore.ts`

- [ ] **Step 1: Create TypeScript types**

Create `src/A320Monitor.Client/src/types/telemetry.ts`:

```typescript
export interface TelemetryDto {
  throttleL: number;
  throttleR: number;
  ias: number;
  altitude: number;
  ra: number;
  pitch: number;
  bank: number;
  vs: number;
  gs: number;
  mach: number;
  hdgMag: number;
  locDev: number;
  gsDev: number;
  gLoad: number;
  n1L: number;
  n1R: number;
  egtL: number;
  egtR: number;
  ap1: boolean;
  ap2: boolean;
  athr: boolean;
  fcuAlt: number;
  fcuSpd: number;
  fcuHdg: number;
  fcuVs: number;
  gearLever: number;
  wow: boolean;
  simTime: number;
  frameId: number;
}

export interface ExceedanceDto {
  timestamp: string;
  simTime: number;
  phase: string;
  severity: 'Caution' | 'Warning';
  parameter: string;
  value: number;
  threshold: number;
  breachMagnitude: number;
}

export interface PhaseChangeDto {
  fromPhase: string;
  toPhase: string;
  timestamp: string;
}

export interface HealthDto {
  wasmAlive: boolean;
  errorCount: number;
  lastFrameId: number;
  timestamp: string;
}
```

- [ ] **Step 2: Create Zustand store**

Create `src/A320Monitor.Client/src/stores/telemetryStore.ts`:

```typescript
import { create } from 'zustand';
import type { TelemetryDto, ExceedanceDto, HealthDto } from '../types/telemetry';

interface TelemetryState {
  // Flight Controls
  throttleL: number;
  throttleR: number;

  // Primary Flight Data
  ias: number;
  altitude: number;
  ra: number;
  pitch: number;
  bank: number;
  vs: number;
  gs: number;
  mach: number;
  hdgMag: number;
  locDev: number;
  gsDev: number;
  gLoad: number;

  // Engines
  n1L: number;
  n1R: number;
  egtL: number;
  egtR: number;

  // Autoflight
  ap1: boolean;
  ap2: boolean;
  athr: boolean;
  fcuAlt: number;
  fcuSpd: number;
  fcuHdg: number;
  fcuVs: number;

  // Gear
  gearLever: number;
  wow: boolean;

  // Meta
  simTime: number;
  frameId: number;

  // Phase
  phase: string;

  // Connection Health
  wasmAlive: boolean;
  signalRConnected: boolean;
  errorCount: number;

  // Exceedances
  exceedances: ExceedanceDto[];

  // Actions
  updateTelemetry: (dto: TelemetryDto) => void;
  addExceedance: (e: ExceedanceDto) => void;
  setPhase: (phase: string) => void;
  setHealth: (h: HealthDto) => void;
  setSignalRConnected: (connected: boolean) => void;
}

export const useTelemetryStore = create<TelemetryState>((set) => ({
  // Initial values
  throttleL: 0, throttleR: 0,
  ias: 0, altitude: 0, ra: 0, pitch: 0, bank: 0, vs: 0, gs: 0,
  mach: 0, hdgMag: 0, locDev: 0, gsDev: 0, gLoad: 1.0,
  n1L: 0, n1R: 0, egtL: 0, egtR: 0,
  ap1: false, ap2: false, athr: false,
  fcuAlt: 0, fcuSpd: 0, fcuHdg: 0, fcuVs: 0,
  gearLever: 0, wow: true,
  simTime: 0, frameId: 0,
  phase: 'Preflight',
  wasmAlive: false, signalRConnected: false, errorCount: 0,
  exceedances: [],

  updateTelemetry: (dto) => set({
    throttleL: dto.throttleL, throttleR: dto.throttleR,
    ias: dto.ias, altitude: dto.altitude, ra: dto.ra,
    pitch: dto.pitch, bank: dto.bank, vs: dto.vs, gs: dto.gs,
    mach: dto.mach, hdgMag: dto.hdgMag,
    locDev: dto.locDev, gsDev: dto.gsDev, gLoad: dto.gLoad,
    n1L: dto.n1L, n1R: dto.n1R, egtL: dto.egtL, egtR: dto.egtR,
    ap1: dto.ap1, ap2: dto.ap2, athr: dto.athr,
    fcuAlt: dto.fcuAlt, fcuSpd: dto.fcuSpd,
    fcuHdg: dto.fcuHdg, fcuVs: dto.fcuVs,
    gearLever: dto.gearLever, wow: dto.wow,
    simTime: dto.simTime, frameId: dto.frameId,
  }),

  addExceedance: (e) => set((state) => ({
    exceedances: [e, ...state.exceedances].slice(0, 100), // keep last 100
  })),

  setPhase: (phase) => set({ phase }),

  setHealth: (h) => set({
    wasmAlive: h.wasmAlive,
    errorCount: h.errorCount,
  }),

  setSignalRConnected: (connected) => set({ signalRConnected: connected }),
}));
```

- [ ] **Step 3: Commit**

```bash
cd "F:/Fenix Monitor project"
git add src/A320Monitor.Client/src/types/ src/A320Monitor.Client/src/stores/
git commit -m "feat: define TypeScript types and Zustand telemetry store with granular state"
```

---

### Task 27: SignalR Connection Hook

**Files:**
- Create: `src/A320Monitor.Client/src/hooks/useSignalR.ts`

- [ ] **Step 1: Implement useSignalR hook**

Create `src/A320Monitor.Client/src/hooks/useSignalR.ts`:

```typescript
import { useEffect, useRef } from 'react';
import { HubConnectionBuilder, HubConnectionState, LogLevel } from '@microsoft/signalr';
import { useTelemetryStore } from '../stores/telemetryStore';
import type { TelemetryDto, ExceedanceDto, PhaseChangeDto, HealthDto } from '../types/telemetry';

export function useSignalR() {
  const connectionRef = useRef<ReturnType<typeof HubConnectionBuilder.prototype.build> | null>(null);
  const { updateTelemetry, addExceedance, setPhase, setHealth, setSignalRConnected } =
    useTelemetryStore.getState();

  useEffect(() => {
    const connection = new HubConnectionBuilder()
      .withUrl('/hubs/telemetry')
      .withAutomaticReconnect([0, 1000, 2000, 5000, 10000])
      .configureLogging(LogLevel.Warning)
      .build();

    connectionRef.current = connection;

    connection.on('ReceiveTelemetry', (dto: TelemetryDto) => {
      useTelemetryStore.getState().updateTelemetry(dto);
    });

    connection.on('ReceiveExceedance', (dto: ExceedanceDto) => {
      useTelemetryStore.getState().addExceedance(dto);
    });

    connection.on('ReceivePhaseChange', (dto: PhaseChangeDto) => {
      useTelemetryStore.getState().setPhase(dto.toPhase);
    });

    connection.on('ReceiveConnectionHealth', (dto: HealthDto) => {
      useTelemetryStore.getState().setHealth(dto);
    });

    connection.onreconnecting(() => setSignalRConnected(false));
    connection.onreconnected(() => {
      setSignalRConnected(true);
      connection.invoke('Subscribe');
    });
    connection.onclose(() => setSignalRConnected(false));

    connection.start().then(() => {
      setSignalRConnected(true);
      connection.invoke('Subscribe');
    });

    return () => {
      connection.stop();
    };
  }, []);
}
```

- [ ] **Step 2: Commit**

```bash
git add src/A320Monitor.Client/src/hooks/useSignalR.ts
git commit -m "feat: implement useSignalR hook with auto-reconnect and Zustand binding"
```

---

### Task 28: Canvas Animation Hook

**Files:**
- Create: `src/A320Monitor.Client/src/hooks/useCanvasAnimation.ts`

- [ ] **Step 1: Implement useCanvasAnimation hook**

Create `src/A320Monitor.Client/src/hooks/useCanvasAnimation.ts`:

```typescript
import { useEffect, useRef } from 'react';

export function useCanvasAnimation(
  draw: (ctx: CanvasRenderingContext2D, width: number, height: number) => void,
  deps: unknown[] = []
) {
  const canvasRef = useRef<HTMLCanvasElement>(null);
  const animFrameRef = useRef<number>(0);

  useEffect(() => {
    const canvas = canvasRef.current;
    if (!canvas) return;

    const ctx = canvas.getContext('2d');
    if (!ctx) return;

    const render = () => {
      const dpr = window.devicePixelRatio || 1;
      const rect = canvas.getBoundingClientRect();

      canvas.width = rect.width * dpr;
      canvas.height = rect.height * dpr;
      ctx.scale(dpr, dpr);

      draw(ctx, rect.width, rect.height);
      animFrameRef.current = requestAnimationFrame(render);
    };

    animFrameRef.current = requestAnimationFrame(render);

    return () => cancelAnimationFrame(animFrameRef.current);
  }, deps);

  return canvasRef;
}
```

- [ ] **Step 2: Commit**

```bash
git add src/A320Monitor.Client/src/hooks/useCanvasAnimation.ts
git commit -m "feat: implement useCanvasAnimation hook with DPR-aware rendering"
```

---

### Task 29: AttitudeIndicator Canvas Component

**Files:**
- Create: `src/A320Monitor.Client/src/components/instruments/AttitudeIndicator.tsx`

- [ ] **Step 1: Implement AttitudeIndicator**

Create `src/A320Monitor.Client/src/components/instruments/AttitudeIndicator.tsx`:

```tsx
import { useCanvasAnimation } from '../../hooks/useCanvasAnimation';
import { useTelemetryStore } from '../../stores/telemetryStore';

export function AttitudeIndicator() {
  const canvasRef = useCanvasAnimation((ctx, w, h) => {
    const pitch = useTelemetryStore.getState().pitch;
    const bank = useTelemetryStore.getState().bank;
    const cx = w / 2;
    const cy = h / 2;
    const radius = Math.min(w, h) / 2 - 4;
    const pitchScale = radius / 30; // 30 degrees visible range

    ctx.clearRect(0, 0, w, h);
    ctx.save();
    ctx.translate(cx, cy);
    ctx.rotate((-bank * Math.PI) / 180);

    // Sky
    ctx.fillStyle = '#1a4d8f';
    ctx.fillRect(-radius, -radius + pitch * pitchScale, radius * 2, radius);

    // Ground
    ctx.fillStyle = '#5c3d1a';
    ctx.fillRect(-radius, pitch * pitchScale, radius * 2, radius);

    // Horizon line
    ctx.strokeStyle = '#fff';
    ctx.lineWidth = 2;
    ctx.beginPath();
    ctx.moveTo(-radius, pitch * pitchScale);
    ctx.lineTo(radius, pitch * pitchScale);
    ctx.stroke();

    // Pitch ladder (every 5 degrees)
    ctx.strokeStyle = '#ffffffaa';
    ctx.lineWidth = 1;
    ctx.font = '10px monospace';
    ctx.fillStyle = '#ffffffcc';
    ctx.textAlign = 'center';
    for (let deg = -20; deg <= 20; deg += 5) {
      if (deg === 0) continue;
      const y = pitch * pitchScale - deg * pitchScale;
      const lineW = deg % 10 === 0 ? 40 : 20;
      ctx.beginPath();
      ctx.moveTo(-lineW, y);
      ctx.lineTo(lineW, y);
      ctx.stroke();
      if (deg % 10 === 0) {
        ctx.fillText(`${Math.abs(deg)}`, -lineW - 14, y + 3);
        ctx.fillText(`${Math.abs(deg)}`, lineW + 14, y + 3);
      }
    }

    ctx.restore();

    // Aircraft reference (fixed)
    ctx.strokeStyle = '#ffcc00';
    ctx.lineWidth = 3;
    ctx.beginPath();
    ctx.moveTo(cx - 50, cy);
    ctx.lineTo(cx - 15, cy);
    ctx.lineTo(cx - 10, cy + 8);
    ctx.stroke();
    ctx.beginPath();
    ctx.moveTo(cx + 50, cy);
    ctx.lineTo(cx + 15, cy);
    ctx.lineTo(cx + 10, cy + 8);
    ctx.stroke();

    // Center dot
    ctx.fillStyle = '#ffcc00';
    ctx.beginPath();
    ctx.arc(cx, cy, 3, 0, Math.PI * 2);
    ctx.fill();

    // Circular mask
    ctx.globalCompositeOperation = 'destination-in';
    ctx.beginPath();
    ctx.arc(cx, cy, radius, 0, Math.PI * 2);
    ctx.fill();
    ctx.globalCompositeOperation = 'source-over';

    // Border
    ctx.strokeStyle = '#333';
    ctx.lineWidth = 2;
    ctx.beginPath();
    ctx.arc(cx, cy, radius, 0, Math.PI * 2);
    ctx.stroke();
  });

  return (
    <canvas
      ref={canvasRef}
      className="w-full h-full"
      style={{ minHeight: '200px' }}
    />
  );
}
```

- [ ] **Step 2: Commit**

```bash
git add src/A320Monitor.Client/src/components/instruments/AttitudeIndicator.tsx
git commit -m "feat: implement AttitudeIndicator Canvas component with pitch ladder"
```

---

### Task 30: Remaining Canvas Instruments (AirspeedTape, AltitudeTape, VSGauge, RadioAlt, N1)

**Files:**
- Create: `src/A320Monitor.Client/src/components/instruments/AirspeedTape.tsx`
- Create: `src/A320Monitor.Client/src/components/instruments/AltitudeTape.tsx`
- Create: `src/A320Monitor.Client/src/components/instruments/VerticalSpeedGauge.tsx`
- Create: `src/A320Monitor.Client/src/components/instruments/RadioAltimeter.tsx`
- Create: `src/A320Monitor.Client/src/components/instruments/N1Gauge.tsx`

- [ ] **Step 1: Implement AirspeedTape**

Create `src/A320Monitor.Client/src/components/instruments/AirspeedTape.tsx`:

```tsx
import { useCanvasAnimation } from '../../hooks/useCanvasAnimation';
import { useTelemetryStore } from '../../stores/telemetryStore';

export function AirspeedTape() {
  const canvasRef = useCanvasAnimation((ctx, w, h) => {
    const ias = useTelemetryStore.getState().ias;
    const pixPerKt = h / 60; // 60kt visible range

    ctx.clearRect(0, 0, w, h);
    ctx.fillStyle = '#1a1a2e';
    ctx.fillRect(0, 0, w, h);

    // Tape
    ctx.strokeStyle = '#555';
    ctx.fillStyle = '#ccc';
    ctx.font = '12px monospace';
    ctx.textAlign = 'right';
    const startKt = Math.floor(ias - 30);
    const endKt = Math.ceil(ias + 30);
    for (let kt = startKt; kt <= endKt; kt++) {
      const y = h / 2 - (kt - ias) * pixPerKt;
      if (kt % 10 === 0) {
        ctx.lineWidth = 1;
        ctx.beginPath();
        ctx.moveTo(w - 10, y);
        ctx.lineTo(w, y);
        ctx.stroke();
        ctx.fillText(`${kt}`, w - 14, y + 4);
      } else if (kt % 5 === 0) {
        ctx.beginPath();
        ctx.moveTo(w - 6, y);
        ctx.lineTo(w, y);
        ctx.stroke();
      }
    }

    // Current value box
    ctx.fillStyle = '#000';
    ctx.fillRect(0, h / 2 - 12, w - 4, 24);
    ctx.strokeStyle = '#ffcc00';
    ctx.lineWidth = 2;
    ctx.strokeRect(0, h / 2 - 12, w - 4, 24);
    ctx.fillStyle = '#0f0';
    ctx.font = 'bold 16px monospace';
    ctx.textAlign = 'center';
    ctx.fillText(`${Math.round(ias)}`, (w - 4) / 2, h / 2 + 5);
  });

  return <canvas ref={canvasRef} className="w-full h-full" style={{ minWidth: '80px' }} />;
}
```

- [ ] **Step 2: Implement AltitudeTape**

Create `src/A320Monitor.Client/src/components/instruments/AltitudeTape.tsx`:

```tsx
import { useCanvasAnimation } from '../../hooks/useCanvasAnimation';
import { useTelemetryStore } from '../../stores/telemetryStore';

export function AltitudeTape() {
  const canvasRef = useCanvasAnimation((ctx, w, h) => {
    const alt = useTelemetryStore.getState().altitude;
    const fcuAlt = useTelemetryStore.getState().fcuAlt;
    const pixPerFt = h / 1000; // 1000ft visible range

    ctx.clearRect(0, 0, w, h);
    ctx.fillStyle = '#1a1a2e';
    ctx.fillRect(0, 0, w, h);

    // Tape
    ctx.strokeStyle = '#555';
    ctx.fillStyle = '#ccc';
    ctx.font = '12px monospace';
    ctx.textAlign = 'left';
    const start = Math.floor((alt - 500) / 100) * 100;
    const end = Math.ceil((alt + 500) / 100) * 100;
    for (let ft = start; ft <= end; ft += 100) {
      const y = h / 2 - (ft - alt) * pixPerFt;
      ctx.lineWidth = 1;
      ctx.beginPath();
      ctx.moveTo(0, y);
      ctx.lineTo(8, y);
      ctx.stroke();
      if (ft % 500 === 0) {
        ctx.fillText(`${ft}`, 12, y + 4);
      }
    }

    // FCU altitude bug
    const bugY = h / 2 - (fcuAlt - alt) * pixPerFt;
    if (bugY > 0 && bugY < h) {
      ctx.fillStyle = '#00bfff';
      ctx.beginPath();
      ctx.moveTo(0, bugY);
      ctx.lineTo(8, bugY - 6);
      ctx.lineTo(8, bugY + 6);
      ctx.fill();
    }

    // Current value box
    ctx.fillStyle = '#000';
    ctx.fillRect(4, h / 2 - 12, w - 4, 24);
    ctx.strokeStyle = '#ffcc00';
    ctx.lineWidth = 2;
    ctx.strokeRect(4, h / 2 - 12, w - 4, 24);
    ctx.fillStyle = '#0f0';
    ctx.font = 'bold 14px monospace';
    ctx.textAlign = 'center';
    ctx.fillText(`${Math.round(alt)}`, w / 2 + 2, h / 2 + 5);
  });

  return <canvas ref={canvasRef} className="w-full h-full" style={{ minWidth: '90px' }} />;
}
```

- [ ] **Step 3: Implement VerticalSpeedGauge**

Create `src/A320Monitor.Client/src/components/instruments/VerticalSpeedGauge.tsx`:

```tsx
import { useCanvasAnimation } from '../../hooks/useCanvasAnimation';
import { useTelemetryStore } from '../../stores/telemetryStore';

export function VerticalSpeedGauge() {
  const canvasRef = useCanvasAnimation((ctx, w, h) => {
    const vs = useTelemetryStore.getState().vs;
    const cx = w / 2;
    const cy = h / 2;
    const radius = Math.min(w, h) / 2 - 8;

    ctx.clearRect(0, 0, w, h);
    ctx.fillStyle = '#1a1a2e';
    ctx.beginPath();
    ctx.arc(cx, cy, radius, 0, Math.PI * 2);
    ctx.fill();

    // Scale markings (arc from -150deg to +150deg, covering -6000 to +6000 fpm)
    const maxFpm = 6000;
    const startAngle = (210 * Math.PI) / 180;
    const endAngle = (-30 * Math.PI) / 180;
    const totalAngle = endAngle - startAngle + 2 * Math.PI;

    ctx.strokeStyle = '#555';
    ctx.fillStyle = '#ccc';
    ctx.font = '10px monospace';
    ctx.textAlign = 'center';

    for (let fpm = -6000; fpm <= 6000; fpm += 1000) {
      const ratio = (fpm + maxFpm) / (2 * maxFpm);
      const angle = startAngle + ratio * totalAngle;
      const inner = radius - 12;
      const outer = radius - 4;
      ctx.lineWidth = fpm % 2000 === 0 ? 2 : 1;
      ctx.beginPath();
      ctx.moveTo(cx + inner * Math.cos(angle), cy + inner * Math.sin(angle));
      ctx.lineTo(cx + outer * Math.cos(angle), cy + outer * Math.sin(angle));
      ctx.stroke();
    }

    // Needle
    const clampedVs = Math.max(-maxFpm, Math.min(maxFpm, vs));
    const needleRatio = (clampedVs + maxFpm) / (2 * maxFpm);
    const needleAngle = startAngle + needleRatio * totalAngle;
    ctx.strokeStyle = vs > 0 ? '#0f0' : vs < -1000 ? '#ff4444' : '#fff';
    ctx.lineWidth = 2;
    ctx.beginPath();
    ctx.moveTo(cx, cy);
    ctx.lineTo(cx + (radius - 16) * Math.cos(needleAngle), cy + (radius - 16) * Math.sin(needleAngle));
    ctx.stroke();

    // Digital readout
    ctx.fillStyle = '#0f0';
    ctx.font = 'bold 14px monospace';
    ctx.textAlign = 'center';
    ctx.fillText(`${Math.round(vs)}`, cx, cy + radius * 0.35);
    ctx.fillStyle = '#888';
    ctx.font = '9px monospace';
    ctx.fillText('FPM', cx, cy + radius * 0.5);

    // Border
    ctx.strokeStyle = '#333';
    ctx.lineWidth = 2;
    ctx.beginPath();
    ctx.arc(cx, cy, radius, 0, Math.PI * 2);
    ctx.stroke();
  });

  return <canvas ref={canvasRef} className="w-full h-full" style={{ minHeight: '120px' }} />;
}
```

- [ ] **Step 4: Implement RadioAltimeter**

Create `src/A320Monitor.Client/src/components/instruments/RadioAltimeter.tsx`:

```tsx
import { useCanvasAnimation } from '../../hooks/useCanvasAnimation';
import { useTelemetryStore } from '../../stores/telemetryStore';

export function RadioAltimeter() {
  const canvasRef = useCanvasAnimation((ctx, w, h) => {
    const ra = useTelemetryStore.getState().ra;
    const flash = ra < 500 && ra > 0 && Math.floor(Date.now() / 500) % 2 === 0;

    ctx.clearRect(0, 0, w, h);
    ctx.fillStyle = '#1a1a2e';
    ctx.fillRect(0, 0, w, h);

    // Label
    ctx.fillStyle = '#888';
    ctx.font = '10px monospace';
    ctx.textAlign = 'center';
    ctx.fillText('RADIO ALT', w / 2, 16);

    // Value
    const color = ra < 200 ? '#ff4444' : ra < 500 ? '#ffaa00' : '#0f0';
    ctx.fillStyle = flash ? '#ff0000' : color;
    ctx.font = 'bold 28px monospace';
    ctx.textAlign = 'center';
    ctx.fillText(`${Math.round(ra)}`, w / 2, h / 2 + 10);

    // Unit
    ctx.fillStyle = '#666';
    ctx.font = '10px monospace';
    ctx.fillText('FT', w / 2, h - 8);

    // Border when below 500ft
    if (ra < 500 && ra > 0) {
      ctx.strokeStyle = '#ffaa00';
      ctx.lineWidth = 2;
      ctx.strokeRect(1, 1, w - 2, h - 2);
    }
  });

  return <canvas ref={canvasRef} className="w-full h-full" style={{ minHeight: '80px' }} />;
}
```

- [ ] **Step 5: Implement N1Gauge**

Create `src/A320Monitor.Client/src/components/instruments/N1Gauge.tsx`:

```tsx
import { useCanvasAnimation } from '../../hooks/useCanvasAnimation';
import { useTelemetryStore } from '../../stores/telemetryStore';

interface N1GaugeProps {
  engine: 'left' | 'right';
}

export function N1Gauge({ engine }: N1GaugeProps) {
  const canvasRef = useCanvasAnimation((ctx, w, h) => {
    const state = useTelemetryStore.getState();
    const n1 = engine === 'left' ? state.n1L : state.n1R;
    const cx = w / 2;
    const cy = h * 0.55;
    const radius = Math.min(w, h) * 0.4;

    ctx.clearRect(0, 0, w, h);

    // Label
    ctx.fillStyle = '#888';
    ctx.font = '10px monospace';
    ctx.textAlign = 'center';
    ctx.fillText(`N1 ${engine === 'left' ? 'L' : 'R'}`, cx, 14);

    // Arc background
    const startAngle = (135 * Math.PI) / 180;
    const endAngle = (45 * Math.PI) / 180;
    ctx.strokeStyle = '#333';
    ctx.lineWidth = 6;
    ctx.beginPath();
    ctx.arc(cx, cy, radius, startAngle, endAngle);
    ctx.stroke();

    // Arc value
    const ratio = Math.min(n1 / 100, 1);
    const totalSweep = endAngle - startAngle + 2 * Math.PI;
    const valueAngle = startAngle + ratio * totalSweep;
    ctx.strokeStyle = n1 > 95 ? '#ff4444' : n1 > 80 ? '#ffaa00' : '#0f0';
    ctx.lineWidth = 6;
    ctx.beginPath();
    ctx.arc(cx, cy, radius, startAngle, valueAngle);
    ctx.stroke();

    // Digital value
    ctx.fillStyle = '#0f0';
    ctx.font = 'bold 18px monospace';
    ctx.textAlign = 'center';
    ctx.fillText(`${n1.toFixed(1)}`, cx, cy + 6);
    ctx.fillStyle = '#666';
    ctx.font = '9px monospace';
    ctx.fillText('%', cx, cy + 20);
  });

  return <canvas ref={canvasRef} className="w-full h-full" style={{ minHeight: '100px' }} />;
}
```

- [ ] **Step 6: Commit**

```bash
cd "F:/Fenix Monitor project"
git add src/A320Monitor.Client/src/components/instruments/
git commit -m "feat: implement Canvas instruments (AirspeedTape, AltitudeTape, VS, RA, N1)"
```

---

### Task 31: DOM Shell Components (Header, ExceedancePanel, StatusBar)

**Files:**
- Create: `src/A320Monitor.Client/src/components/Header.tsx`
- Create: `src/A320Monitor.Client/src/components/ExceedancePanel.tsx`
- Create: `src/A320Monitor.Client/src/components/StatusBar.tsx`

- [ ] **Step 1: Implement Header**

Create `src/A320Monitor.Client/src/components/Header.tsx`:

```tsx
import { useTelemetryStore } from '../stores/telemetryStore';

export function Header() {
  const phase = useTelemetryStore((s) => s.phase);
  const wasmAlive = useTelemetryStore((s) => s.wasmAlive);
  const signalRConnected = useTelemetryStore((s) => s.signalRConnected);
  const simTime = useTelemetryStore((s) => s.simTime);

  const phaseColors: Record<string, string> = {
    Preflight: 'bg-gray-600',
    TaxiOut: 'bg-blue-600',
    TakeoffRoll: 'bg-orange-500',
    Climb: 'bg-green-600',
    Cruise: 'bg-sky-600',
    Descent: 'bg-yellow-600',
    Approach: 'bg-amber-500',
    Landing: 'bg-red-500',
    Rollout: 'bg-orange-600',
    TaxiIn: 'bg-blue-600',
  };

  return (
    <header className="flex items-center justify-between px-4 py-2 bg-gray-900 border-b border-gray-700">
      <div className="flex items-center gap-3">
        <span className={`px-3 py-1 rounded text-xs font-bold text-white ${phaseColors[phase] ?? 'bg-gray-600'}`}>
          {phase.replace(/([A-Z])/g, ' $1').trim().toUpperCase()}
        </span>
      </div>
      <div className="flex items-center gap-4 text-xs">
        <div className="flex items-center gap-1.5">
          <div className={`w-2 h-2 rounded-full ${wasmAlive ? 'bg-green-400' : 'bg-red-500 animate-pulse'}`} />
          <span className="text-gray-400">WASM</span>
        </div>
        <div className="flex items-center gap-1.5">
          <div className={`w-2 h-2 rounded-full ${signalRConnected ? 'bg-green-400' : 'bg-red-500 animate-pulse'}`} />
          <span className="text-gray-400">LINK</span>
        </div>
        <span className="text-gray-500 font-mono">{simTime.toFixed(1)}s</span>
      </div>
    </header>
  );
}
```

- [ ] **Step 2: Implement ExceedancePanel**

Create `src/A320Monitor.Client/src/components/ExceedancePanel.tsx`:

```tsx
import { useTelemetryStore } from '../stores/telemetryStore';

export function ExceedancePanel() {
  const exceedances = useTelemetryStore((s) => s.exceedances);

  return (
    <div className="flex flex-col h-full bg-gray-900 border-l border-gray-700">
      <div className="px-3 py-2 border-b border-gray-700">
        <span className="text-xs font-bold text-gray-400 uppercase tracking-wider">Exceedances</span>
      </div>
      <div className="flex-1 overflow-y-auto">
        {exceedances.length === 0 && (
          <div className="p-4 text-center text-gray-600 text-xs">No exceedances</div>
        )}
        {exceedances.map((e, i) => (
          <div
            key={`${e.timestamp}-${i}`}
            className={`px-3 py-2 border-b border-gray-800 ${
              e.severity === 'Warning'
                ? 'bg-red-950 border-l-4 border-l-red-500'
                : 'bg-amber-950 border-l-4 border-l-amber-500'
            }`}
          >
            <div className="flex items-center justify-between">
              <span
                className={`text-xs font-bold ${
                  e.severity === 'Warning' ? 'text-red-400' : 'text-amber-400'
                }`}
              >
                [{e.severity.toUpperCase()}] {e.parameter}
              </span>
            </div>
            <div className="text-xs text-gray-400 mt-0.5">
              {e.value.toFixed(1)} (limit: {e.threshold.toFixed(1)}) &middot; {e.phase}
            </div>
            <div className="text-xs text-gray-600">
              {new Date(e.timestamp).toLocaleTimeString('en-GB', { hour12: false })} UTC
            </div>
          </div>
        ))}
      </div>
    </div>
  );
}
```

- [ ] **Step 3: Implement StatusBar**

Create `src/A320Monitor.Client/src/components/StatusBar.tsx`:

```tsx
import { useTelemetryStore } from '../stores/telemetryStore';
import { N1Gauge } from './instruments/N1Gauge';

export function StatusBar() {
  const throttleL = useTelemetryStore((s) => s.throttleL);
  const throttleR = useTelemetryStore((s) => s.throttleR);
  const gearLever = useTelemetryStore((s) => s.gearLever);
  const wow = useTelemetryStore((s) => s.wow);

  return (
    <footer className="flex items-center justify-between px-4 py-2 bg-gray-900 border-t border-gray-700">
      <div className="flex items-center gap-4 text-xs">
        <div className="text-gray-400">
          THR L: <span className="text-green-400 font-mono">{(throttleL * 100).toFixed(0)}%</span>
        </div>
        <div className="text-gray-400">
          THR R: <span className="text-green-400 font-mono">{(throttleR * 100).toFixed(0)}%</span>
        </div>
        <div className="text-gray-400">
          GEAR: <span className={`font-mono ${gearLever > 0.5 ? 'text-green-400' : 'text-gray-500'}`}>
            {gearLever > 0.5 ? 'DN' : 'UP'}
          </span>
        </div>
        <div className="text-gray-400">
          GND: <span className={`font-mono ${wow ? 'text-green-400' : 'text-gray-500'}`}>
            {wow ? 'WOW' : 'AIR'}
          </span>
        </div>
      </div>
      <div className="flex items-center gap-2" style={{ height: '50px', width: '180px' }}>
        <N1Gauge engine="left" />
        <N1Gauge engine="right" />
      </div>
    </footer>
  );
}
```

- [ ] **Step 4: Commit**

```bash
cd "F:/Fenix Monitor project"
git add src/A320Monitor.Client/src/components/Header.tsx src/A320Monitor.Client/src/components/ExceedancePanel.tsx src/A320Monitor.Client/src/components/StatusBar.tsx
git commit -m "feat: implement Header, ExceedancePanel, and StatusBar DOM components"
```

---

### Task 32: App Shell Layout + PWA Manifest

**Files:**
- Modify: `src/A320Monitor.Client/src/App.tsx`
- Create: `src/A320Monitor.Client/public/manifest.json`
- Modify: `src/A320Monitor.Client/index.html`

- [ ] **Step 1: Implement App shell**

Replace `src/A320Monitor.Client/src/App.tsx`:

```tsx
import { useSignalR } from './hooks/useSignalR';
import { Header } from './components/Header';
import { ExceedancePanel } from './components/ExceedancePanel';
import { StatusBar } from './components/StatusBar';
import { AttitudeIndicator } from './components/instruments/AttitudeIndicator';
import { AirspeedTape } from './components/instruments/AirspeedTape';
import { AltitudeTape } from './components/instruments/AltitudeTape';
import { VerticalSpeedGauge } from './components/instruments/VerticalSpeedGauge';
import { RadioAltimeter } from './components/instruments/RadioAltimeter';

export default function App() {
  useSignalR();

  return (
    <div className="flex flex-col h-screen bg-black text-white select-none">
      <Header />

      <div className="flex flex-1 overflow-hidden">
        {/* Primary Flight Display */}
        <div className="flex-1 flex flex-col p-2 gap-2">
          <div className="flex flex-1 gap-2">
            {/* Airspeed Tape */}
            <div className="w-20">
              <AirspeedTape />
            </div>

            {/* Attitude Indicator */}
            <div className="flex-1">
              <AttitudeIndicator />
            </div>

            {/* Altitude Tape */}
            <div className="w-24">
              <AltitudeTape />
            </div>
          </div>

          {/* Bottom instruments row */}
          <div className="flex gap-2" style={{ height: '120px' }}>
            <div className="flex-1">
              <VerticalSpeedGauge />
            </div>
            <div className="flex-1">
              <RadioAltimeter />
            </div>
          </div>
        </div>

        {/* Exceedance Panel */}
        <div className="w-72">
          <ExceedancePanel />
        </div>
      </div>

      <StatusBar />
    </div>
  );
}
```

- [ ] **Step 2: Create PWA manifest**

Create `src/A320Monitor.Client/public/manifest.json`:

```json
{
  "name": "A320 Monitor",
  "short_name": "A320Mon",
  "description": "Fenix A320 Pilot Performance Monitor",
  "start_url": "/",
  "display": "standalone",
  "background_color": "#000000",
  "theme_color": "#0a0a0a",
  "icons": []
}
```

- [ ] **Step 3: Update index.html**

Edit `src/A320Monitor.Client/index.html` — add manifest link and viewport meta in `<head>`:

```html
<meta name="viewport" content="width=device-width, initial-scale=1.0, maximum-scale=1.0, user-scalable=no" />
<meta name="apple-mobile-web-app-capable" content="yes" />
<meta name="apple-mobile-web-app-status-bar-style" content="black-translucent" />
<link rel="manifest" href="/manifest.json" />
```

- [ ] **Step 4: Update main.tsx**

Replace `src/A320Monitor.Client/src/main.tsx`:

```tsx
import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import './index.css';
import App from './App';

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <App />
  </StrictMode>
);
```

- [ ] **Step 5: Verify build**

```bash
cd "F:/Fenix Monitor project/src/A320Monitor.Client"
npx vite build
```

Expected: Build succeeds, output in `dist/`.

- [ ] **Step 6: Commit**

```bash
cd "F:/Fenix Monitor project"
git add src/A320Monitor.Client/
git commit -m "feat: implement EFB dashboard layout with PFD, exceedance panel, and PWA manifest"
```

---

## PHASE 8: WASM MODULE (C++ STUB)

### Task 33: C Header — TelemetryPayload.h

**Files:**
- Create: `wasm/A320Monitor.Wasm/TelemetryPayload.h`

- [ ] **Step 1: Create C struct header**

Create `wasm/A320Monitor.Wasm/TelemetryPayload.h`:

```c
#ifndef TELEMETRY_PAYLOAD_H
#define TELEMETRY_PAYLOAD_H

#include <stdint.h>

#pragma pack(push, 1)

typedef struct {
    uint8_t  magic[4];          // "FNXM" = {0x46, 0x4E, 0x58, 0x4D}
    uint16_t structVersion;
    uint16_t aircraftProfileId;
    uint64_t frameSequenceId;
} TelemetryHeader;             // 16 bytes

typedef struct {
    // SimulationTime (offset 0)
    double simulationTime;

    // Flight Controls (offset 8)
    float throttleLeftInput;
    float throttleRightInput;
    float sidestickPitchInput;
    float sidestickRollInput;
    float rudderPedalInput;
    float speedbrakeLever;
    float flapLeverPosition;
    float captainTiller;
    float throttleLeftAngle;
    float throttleRightAngle;

    // Primary Flight Data (offset 48)
    float indicatedAirspeed;
    float trueAirspeed;
    float groundSpeed;
    float machNumber;
    float baroAltitude;
    float radioAltimeter;
    float pitchAngle;
    float bankAngle;
    float headingMagnetic;
    float headingTrue;
    float verticalSpeed;
    float locDeviation;
    float gsDeviation;
    float flightPathAngle;
    float verticalAccelerationG;

    // Engine Parameters (offset 108)
    float engine1N1;
    float engine1N2;
    float engine1EGT;
    float engine1FuelFlow;
    float engine2N1;
    float engine2N2;
    float engine2EGT;
    float engine2FuelFlow;
    float thrustLeverAngleLeft;
    float thrustLeverAngleRight;
    float engMaster1;
    float engMaster2;

    // Autoflight/FCU (offset 156)
    float ap1Engaged;
    float ap2Engaged;
    float athrEngaged;
    float fcuAltitudeTarget;
    float fcuSpeedTarget;
    float fcuHeadingTarget;
    float fcuVsTarget;
    float lateralModeActive;
    float verticalModeActive;
    float locCaptured;
    float gsCaptured;
    float athrMode;
    float fcuExpedite;
    float managedSpeedFlag;
    float managedAltitudeFlag;

    // Landing Gear & Ground (offset 216)
    float gearLeverPosition;
    float noseGearPosition;
    float leftGearPosition;
    float rightGearPosition;
    float weightOnWheelsLeft;
    float weightOnWheelsRight;
    float weightOnWheelsNose;
    float groundSpeedGear;

    // Phase Trigger Switches (offset 248)
    float extPowerSwitch;
    float parkingBrake;
    float beaconLight;
    float landingMemoActive;
    float seatbeltSign;

    // Reserved Padding (offset 268)
    uint8_t reservedPadding[244]; // [0] = WASM error bitmask
} TelemetryPayload;            // 512 bytes

typedef struct {
    TelemetryHeader header;    // 16 bytes
    TelemetryPayload payload;  // 512 bytes
    uint32_t crc32;            // 4 bytes
} TelemetryFrame;              // 532 bytes

#pragma pack(pop)

#endif
```

- [ ] **Step 2: Commit**

```bash
cd "F:/Fenix Monitor project"
mkdir -p wasm/A320Monitor.Wasm
git add wasm/A320Monitor.Wasm/TelemetryPayload.h
git commit -m "feat: define C header struct mirroring the 532-byte binary contract"
```

---

### Task 34: CRC32 C Implementation and VarMappings

**Files:**
- Create: `wasm/A320Monitor.Wasm/Crc32.h`
- Create: `wasm/A320Monitor.Wasm/VarMappings.h`

- [ ] **Step 1: Create CRC32 header**

Create `wasm/A320Monitor.Wasm/Crc32.h`:

```c
#ifndef CRC32_H
#define CRC32_H

#include <stdint.h>
#include <stddef.h>

static uint32_t crc32_table[256];
static int crc32_table_initialized = 0;

static void crc32_init_table() {
    for (uint32_t i = 0; i < 256; i++) {
        uint32_t crc = i;
        for (int j = 0; j < 8; j++)
            crc = (crc & 1) ? (crc >> 1) ^ 0xEDB88320u : crc >> 1;
        crc32_table[i] = crc;
    }
    crc32_table_initialized = 1;
}

static uint32_t crc32_compute(const uint8_t* data, size_t length) {
    if (!crc32_table_initialized) crc32_init_table();
    uint32_t crc = 0xFFFFFFFFu;
    for (size_t i = 0; i < length; i++)
        crc = crc32_table[(crc ^ data[i]) & 0xFF] ^ (crc >> 8);
    return crc ^ 0xFFFFFFFFu;
}

#endif
```

- [ ] **Step 2: Create VarMappings header**

Create `wasm/A320Monitor.Wasm/VarMappings.h`:

```c
#ifndef VAR_MAPPINGS_H
#define VAR_MAPPINGS_H

#include <stddef.h>

typedef enum { VAR_FLOAT32, VAR_FLOAT64, VAR_BOOL } VarType;

typedef struct {
    const char* lvarName;
    size_t      payloadOffset;
    VarType     type;
} VarMapping;

// Offsets are relative to the start of TelemetryPayload
static const VarMapping VAR_MAPPINGS[] = {
    // Flight Controls
    {"L:A_FC_THROTTLE_LEFT_INPUT",   8,   VAR_FLOAT32},
    {"L:A_FC_THROTTLE_RIGHT_INPUT",  12,  VAR_FLOAT32},
    {"L:A_FC_SIDESTICK_PITCH",       16,  VAR_FLOAT32},
    {"L:A_FC_SIDESTICK_ROLL",        20,  VAR_FLOAT32},
    {"L:A_FC_RUDDER_PEDAL",          24,  VAR_FLOAT32},
    {"L:A_FC_SPEEDBRAKE_LEVER",      28,  VAR_FLOAT32},
    {"L:A_FC_FLAP_LEVER",            32,  VAR_FLOAT32},
    {"L:N_FC_CAPT_TILLER",           36,  VAR_FLOAT32},

    // Primary Flight Data
    {"L:A_ASI_IAS",                  48,  VAR_FLOAT32},
    {"L:A_ASI_TAS",                  52,  VAR_FLOAT32},
    {"L:A_ASI_GS",                   56,  VAR_FLOAT32},
    {"L:A_ASI_MACH",                 60,  VAR_FLOAT32},
    {"L:A_ALT_BARO",                 64,  VAR_FLOAT32},
    {"L:A_RA_ALTITUDE",              68,  VAR_FLOAT32},
    {"L:A_ADI_PITCH",                72,  VAR_FLOAT32},
    {"L:A_ADI_BANK",                 76,  VAR_FLOAT32},
    {"L:A_HDG_MAG",                  80,  VAR_FLOAT32},
    {"L:A_HDG_TRUE",                 84,  VAR_FLOAT32},
    {"L:A_VSI_VS",                   88,  VAR_FLOAT32},
    {"L:A_LOC_DEVIATION",            92,  VAR_FLOAT32},
    {"L:A_GS_DEVIATION",             96,  VAR_FLOAT32},
    {"L:A_FPA",                      100, VAR_FLOAT32},
    {"L:A_VERT_ACCEL_G",             104, VAR_FLOAT32},

    // Engine Parameters
    {"L:A_ENG1_N1",                  108, VAR_FLOAT32},
    {"L:A_ENG1_N2",                  112, VAR_FLOAT32},
    {"L:A_ENG1_EGT",                116, VAR_FLOAT32},
    {"L:A_ENG1_FF",                  120, VAR_FLOAT32},
    {"L:A_ENG2_N1",                  124, VAR_FLOAT32},
    {"L:A_ENG2_N2",                  128, VAR_FLOAT32},
    {"L:A_ENG2_EGT",                132, VAR_FLOAT32},
    {"L:A_ENG2_FF",                  136, VAR_FLOAT32},
    {"L:S_ENG_MASTER_1",             148, VAR_FLOAT32},
    {"L:S_ENG_MASTER_2",             152, VAR_FLOAT32},

    // Autoflight/FCU
    {"L:A_FC_AP1",                   156, VAR_FLOAT32},
    {"L:A_FC_AP2",                   160, VAR_FLOAT32},
    {"L:A_FC_ATHR",                  164, VAR_FLOAT32},
    {"L:E_FCU_ALTITUDE",             168, VAR_FLOAT32},
    {"L:E_FCU_SPEED",                172, VAR_FLOAT32},
    {"L:E_FCU_HEADING",              176, VAR_FLOAT32},
    {"L:E_FCU_VS",                   180, VAR_FLOAT32},
    {"L:A_FC_LOC",                   192, VAR_FLOAT32},
    {"L:A_FC_GS",                    196, VAR_FLOAT32},

    // Landing Gear
    {"L:S_MIP_GEAR",                 216, VAR_FLOAT32},
    {"L:A_GEAR_NOSE",                220, VAR_FLOAT32},
    {"L:A_GEAR_LEFT",                224, VAR_FLOAT32},
    {"L:A_GEAR_RIGHT",               228, VAR_FLOAT32},
    {"L:A_WOW_LEFT",                 232, VAR_FLOAT32},
    {"L:A_WOW_RIGHT",                236, VAR_FLOAT32},
    {"L:A_WOW_NOSE",                 240, VAR_FLOAT32},

    // Phase Triggers
    {"L:S_OH_ELEC_EXT_PWR",          248, VAR_FLOAT32},
    {"L:A_FC_PARK_BRAKE",            252, VAR_FLOAT32},
    {"L:S_OH_EXT_LT_BEACON",         256, VAR_FLOAT32},
};

#define VAR_MAPPINGS_COUNT (sizeof(VAR_MAPPINGS) / sizeof(VAR_MAPPINGS[0]))

#endif
```

- [ ] **Step 3: Commit**

```bash
git add wasm/A320Monitor.Wasm/Crc32.h wasm/A320Monitor.Wasm/VarMappings.h
git commit -m "feat: add CRC32 C implementation and LVAR-to-offset mapping table"
```

---

### Task 35: WASM Module Entry Point (Stub)

**Files:**
- Create: `wasm/A320Monitor.Wasm/A320Monitor.Wasm.cpp`

- [ ] **Step 1: Create WASM module stub**

Create `wasm/A320Monitor.Wasm/A320Monitor.Wasm.cpp`:

```cpp
// A320Monitor WASM Module for MSFS 2024
// Reads Fenix LVARs via Vars API v2 and writes telemetry.bin at 20Hz
//
// NOTE: This is a structural stub. Full compilation requires the MSFS 2024 SDK
// headers (MSFS/MSFS.h, MSFS/MSFS_Render.h) which are not available in this
// dev environment. The C# MockTelemetryInjector replaces this module for testing.

#include <cstdio>
#include <cstring>
#include "TelemetryPayload.h"
#include "Crc32.h"
#include "VarMappings.h"

// MSFS SDK stubs — replace with actual SDK includes for production build:
// #include <MSFS/MSFS.h>
// #include <MSFS/MSFS_Render.h>

static TelemetryFrame g_frame;
static FILE* g_file = nullptr;
static uint64_t g_sequenceId = 0;

// Forward declarations for MSFS SDK functions (stubbed)
// void register_timer_event(float interval_seconds, void(*callback)(float));
// double fsVarsAircraftVarGet(int handle);

void write_frame() {
    if (!g_file) return;

    g_frame.header.magic[0] = 0x46;
    g_frame.header.magic[1] = 0x4E;
    g_frame.header.magic[2] = 0x58;
    g_frame.header.magic[3] = 0x4D;
    g_frame.header.structVersion = 1;
    g_frame.header.aircraftProfileId = 1;
    g_frame.header.frameSequenceId = ++g_sequenceId;

    // TODO: Read actual LVARs via Vars API v2 handles
    // For each VarMapping, call fsVarsAircraftVarGet and write to payload offset

    // Compute CRC32 over header + payload (528 bytes)
    g_frame.crc32 = crc32_compute(
        (const uint8_t*)&g_frame,
        sizeof(TelemetryHeader) + sizeof(TelemetryPayload)
    );

    fseek(g_file, 0, SEEK_SET);
    fwrite(&g_frame, sizeof(TelemetryFrame), 1, g_file);
    fflush(g_file);
}

// Called by MSFS on module load
extern "C" void module_init() {
    memset(&g_frame, 0, sizeof(g_frame));

    // Open telemetry.bin in the WASM work folder
    g_file = fopen("telemetry.bin", "wb");

    // TODO: Subscribe to LVARs via Vars API v2
    // TODO: Register 20Hz timer: register_timer_event(0.05f, timer_callback);
}

// Called by MSFS on module unload
extern "C" void module_deinit() {
    if (g_file) {
        fclose(g_file);
        g_file = nullptr;
    }
}

// 20Hz timer callback — called by MSFS every 50ms
void timer_callback(float dt) {
    // TODO: Read all LVAR handles via fsVarsAircraftVarGet
    // Pack values into g_frame.payload
    // g_frame.payload.simulationTime = get_simulation_time();

    write_frame();
}
```

- [ ] **Step 2: Commit**

```bash
git add wasm/A320Monitor.Wasm/A320Monitor.Wasm.cpp
git commit -m "feat: add WASM module stub with frame write logic and MSFS SDK integration points"
```

---

## PHASE 9: INTEGRATION TEST

### Task 36: Full Pipeline Integration Test

**Files:**
- Create: `tests/A320Monitor.Tests/Integration/FullPipelineTests.cs`

- [ ] **Step 1: Write the integration test**

Create `tests/A320Monitor.Tests/Integration/FullPipelineTests.cs`:

```csharp
using A320Monitor.Core.Engines;
using A320Monitor.Core.Interfaces;
using A320Monitor.Core.Models;
using A320Monitor.Core.Profiles;
using A320Monitor.IPC;
using FluentAssertions;

namespace A320Monitor.Tests.Integration;

public class FullPipelineTests : IDisposable
{
    private readonly string _filePath;
    private readonly MockTelemetryInjector _injector;
    private readonly MemoryMappedTelemetryReader _reader;
    private readonly FlightPhaseEngine _phaseEngine;
    private readonly ExceedanceEngine _exceedanceEngine;
    private readonly List<ExceedanceEvent> _exceedances = new();

    public FullPipelineTests()
    {
        _filePath = Path.Combine(Path.GetTempPath(), $"telemetry_integration_{Guid.NewGuid()}.bin");
        _injector = new MockTelemetryInjector(_filePath);
        _reader = new MemoryMappedTelemetryReader(_filePath);

        var profile = new FenixA320Profile();
        _phaseEngine = new FlightPhaseEngine(profile);
        _exceedanceEngine = new ExceedanceEngine(profile);
        _exceedanceEngine.ExceedanceDetected += e => _exceedances.Add(e);
    }

    public void Dispose()
    {
        _reader.Dispose();
        if (File.Exists(_filePath)) File.Delete(_filePath);
    }

    [Fact]
    public void FullPipeline_UnstableApproach_DetectsExceedance()
    {
        // Simulate: Engines on, taxi, takeoff, climb, cruise, descent, approach with high sink rate

        // 1. Preflight -> TaxiOut
        _injector.WithEngMasters(true, true).WithParkingBrake(false).Write();
        ProcessFrame();
        _phaseEngine.CurrentPhase.Should().Be(FlightPhase.TaxiOut);

        // 2. TaxiOut -> TakeoffRoll
        _injector.WithThrottleLeft(0.95f).WithThrottleRight(0.95f)
            .WithGroundSpeed(100f).WithWeightOnWheels(true, true, true).Write();
        ProcessFrame();
        _phaseEngine.CurrentPhase.Should().Be(FlightPhase.TakeoffRoll);

        // 3. TakeoffRoll -> Climb
        _injector.WithWeightOnWheels(false, false, false).WithVerticalSpeed(1500f).Write();
        ProcessFrame();
        _phaseEngine.CurrentPhase.Should().Be(FlightPhase.Climb);

        // 4. Climb -> Cruise
        _injector.WithAltitude(35000f).WithFcuAltitude(35000f)
            .WithVerticalSpeed(0f).Write();
        ProcessFrame();
        _phaseEngine.CurrentPhase.Should().Be(FlightPhase.Cruise);

        // 5. Cruise -> Descent
        _injector.WithVerticalSpeed(-500f).Write();
        ProcessFrame();
        _phaseEngine.CurrentPhase.Should().Be(FlightPhase.Descent);

        // 6. Descent -> Approach (ILS captured + gear down)
        _injector.WithLocCaptured(true).WithGsCaptured(true)
            .WithGearLever(1.0f).WithRadioAltimeter(2500f).Write();
        ProcessFrame();
        _phaseEngine.CurrentPhase.Should().Be(FlightPhase.Approach);

        // 7. Approach with high sink rate at 800ft RA (below 1000ft gate)
        _injector.WithRadioAltimeter(800f).WithVerticalSpeed(-1100f)
            .WithSimulationTime(100.0).Write();
        ProcessFrame(approachArmed: true);

        // Verify exceedance detected
        _exceedances.Should().Contain(e =>
            e.Parameter == "SinkRate" && e.Severity == ExceedanceSeverity.Caution);
    }

    private void ProcessFrame(bool approachArmed = false)
    {
        var frame = _reader.ReadFrame();
        if (frame.HasValue)
        {
            _phaseEngine.ProcessFrame(frame.Value.Payload);

            if (_phaseEngine.CurrentPhase == FlightPhase.Approach)
            {
                var gates = new FenixA320Profile().StabilizedApproachGates;
                approachArmed = frame.Value.Payload.RadioAltimeter <= gates.ImcAltitudeAal;
            }

            _exceedanceEngine.ProcessFrame(_phaseEngine.CurrentPhase, frame.Value.Payload, approachArmed);
        }
    }
}
```

- [ ] **Step 2: Run the integration test**

```bash
dotnet test tests/A320Monitor.Tests --filter "FullPipelineTests" --verbosity normal
```

Expected: 1 passed.

- [ ] **Step 3: Commit**

```bash
git add tests/A320Monitor.Tests/Integration/FullPipelineTests.cs
git commit -m "test: add full pipeline integration test (MockInjector -> IPC -> Core -> Exceedance)"
```

---

## PHASE 10: TEST SCENARIOS

### Task 37: Pre-Built JSON Scenario Files

**Files:**
- Create: `tests/A320Monitor.Tests/Scenarios/normal-approach-ilscat1.json`
- Create: `tests/A320Monitor.Tests/Scenarios/unstable-approach-high-sink.json`
- Create: `tests/A320Monitor.Tests/Scenarios/hard-landing-2.8g.json`
- Create: `tests/A320Monitor.Tests/Scenarios/takeoff-rotation-3dps.json`

- [ ] **Step 1: Create normal approach scenario**

Create `tests/A320Monitor.Tests/Scenarios/normal-approach-ilscat1.json`:

```json
{
  "name": "Normal ILS CAT I Approach",
  "description": "Clean approach from 3000ft to touchdown, all parameters within limits",
  "frames": [
    { "simTime": 0.0,  "ra": 3000, "vs": -700, "ias": 145, "pitch": 3.0, "bank": 0.0, "gs": 155, "gLoad": 1.0, "locCaptured": true, "gsCaptured": true, "gearDown": true },
    { "simTime": 5.0,  "ra": 2400, "vs": -720, "ias": 143, "pitch": 2.8, "bank": 1.0, "gs": 153, "gLoad": 1.0 },
    { "simTime": 10.0, "ra": 1800, "vs": -710, "ias": 140, "pitch": 2.5, "bank": -0.5, "gs": 150, "gLoad": 1.0 },
    { "simTime": 15.0, "ra": 1200, "vs": -700, "ias": 138, "pitch": 2.5, "bank": 0.0, "gs": 148, "gLoad": 1.0 },
    { "simTime": 20.0, "ra": 800,  "vs": -700, "ias": 137, "pitch": 2.3, "bank": 0.0, "gs": 147, "gLoad": 1.0 },
    { "simTime": 25.0, "ra": 400,  "vs": -680, "ias": 137, "pitch": 2.0, "bank": 0.0, "gs": 147, "gLoad": 1.0 },
    { "simTime": 30.0, "ra": 50,   "vs": -400, "ias": 136, "pitch": 3.0, "bank": 0.0, "gs": 146, "gLoad": 1.0 },
    { "simTime": 31.0, "ra": 0,    "vs": -180, "ias": 135, "pitch": 5.5, "bank": 0.0, "gs": 145, "gLoad": 1.4, "wow": true }
  ]
}
```

- [ ] **Step 2: Create unstable approach scenario**

Create `tests/A320Monitor.Tests/Scenarios/unstable-approach-high-sink.json`:

```json
{
  "name": "Unstable Approach - High Sink Rate",
  "description": "Sink rate exceeds 1000fpm at 800ft AAL, triggers CAUTION",
  "frames": [
    { "simTime": 0.0,  "ra": 1200, "vs": -800,  "ias": 142, "pitch": 2.0, "bank": 0.0, "gLoad": 1.0 },
    { "simTime": 2.0,  "ra": 1000, "vs": -900,  "ias": 145, "pitch": 1.5, "bank": 2.0, "gLoad": 1.0 },
    { "simTime": 4.0,  "ra": 800,  "vs": -1050, "ias": 148, "pitch": 0.5, "bank": 3.0, "gLoad": 1.0 },
    { "simTime": 6.0,  "ra": 600,  "vs": -1100, "ias": 150, "pitch": 0.0, "bank": 2.0, "gLoad": 1.0 },
    { "simTime": 8.0,  "ra": 400,  "vs": -1250, "ias": 152, "pitch": -1.0, "bank": 1.0, "gLoad": 1.0 }
  ],
  "expectedExceedances": [
    { "parameter": "SinkRate", "severity": "Caution", "atFrame": 2 },
    { "parameter": "SinkRate", "severity": "Warning", "atFrame": 4 }
  ]
}
```

- [ ] **Step 3: Create hard landing scenario**

Create `tests/A320Monitor.Tests/Scenarios/hard-landing-2.8g.json`:

```json
{
  "name": "Hard Landing - 2.8G",
  "description": "Touchdown at 2.8G vertical acceleration, triggers WARNING",
  "frames": [
    { "simTime": 0.0, "ra": 100, "vs": -600, "ias": 140, "pitch": 3.0, "bank": 0.0, "gLoad": 1.0, "wow": false },
    { "simTime": 1.0, "ra": 50,  "vs": -500, "ias": 139, "pitch": 4.0, "bank": 0.0, "gLoad": 1.0, "wow": false },
    { "simTime": 2.0, "ra": 10,  "vs": -400, "ias": 138, "pitch": 5.0, "bank": 0.0, "gLoad": 1.0, "wow": false },
    { "simTime": 2.5, "ra": 0,   "vs": -350, "ias": 137, "pitch": 5.5, "bank": 0.0, "gLoad": 2.8, "wow": true }
  ],
  "expectedExceedances": [
    { "parameter": "LandingG", "severity": "Warning", "atFrame": 3 }
  ]
}
```

- [ ] **Step 4: Create takeoff rotation scenario**

Create `tests/A320Monitor.Tests/Scenarios/takeoff-rotation-3dps.json`:

```json
{
  "name": "Takeoff Rotation - 3 deg/s",
  "description": "Normal rotation at exactly 3 degrees per second to 15 degrees",
  "frames": [
    { "simTime": 0.0,  "pitch": 0.0,  "ra": 0,  "gs": 150, "throttleL": 0.95, "wow": true },
    { "simTime": 0.5,  "pitch": 1.5,  "ra": 0,  "gs": 152, "throttleL": 0.95, "wow": true },
    { "simTime": 1.0,  "pitch": 3.0,  "ra": 2,  "gs": 155, "throttleL": 0.95, "wow": false },
    { "simTime": 2.0,  "pitch": 6.0,  "ra": 20, "gs": 158, "throttleL": 0.95, "wow": false },
    { "simTime": 3.0,  "pitch": 9.0,  "ra": 45, "gs": 160, "throttleL": 0.95, "wow": false },
    { "simTime": 4.0,  "pitch": 12.0, "ra": 80, "gs": 162, "throttleL": 0.95, "wow": false },
    { "simTime": 5.0,  "pitch": 15.0, "ra": 130, "gs": 165, "throttleL": 0.95, "wow": false }
  ],
  "expectedExceedances": []
}
```

- [ ] **Step 5: Create go-around scenario**

Create `tests/A320Monitor.Tests/Scenarios/go-around-from-500ft.json`:

```json
{
  "name": "Go-Around from 500ft",
  "description": "TOGA thrust initiated at 500ft RA, transition from Approach to Climb",
  "frames": [
    { "simTime": 0.0,  "ra": 600,  "vs": -700, "ias": 138, "pitch": 2.5, "bank": 0.0, "gLoad": 1.0, "throttleL": 0.5 },
    { "simTime": 1.0,  "ra": 500,  "vs": -700, "ias": 137, "pitch": 2.0, "bank": 0.0, "gLoad": 1.0, "throttleL": 0.5 },
    { "simTime": 2.0,  "ra": 480,  "vs": -200, "ias": 140, "pitch": 8.0, "bank": 0.0, "gLoad": 1.3, "throttleL": 0.95 },
    { "simTime": 3.0,  "ra": 500,  "vs": 500,  "ias": 145, "pitch": 12.0, "bank": 0.0, "gLoad": 1.2, "throttleL": 0.95, "wow": false },
    { "simTime": 5.0,  "ra": 800,  "vs": 1500, "ias": 155, "pitch": 15.0, "bank": 0.0, "gLoad": 1.0, "throttleL": 0.95, "wow": false }
  ],
  "expectedExceedances": []
}
```

- [ ] **Step 6: Create tailstrike risk scenario**

Create `tests/A320Monitor.Tests/Scenarios/tailstrike-risk.json`:

```json
{
  "name": "Tailstrike Risk - Over-Rotation",
  "description": "Pitch exceeds 10 degrees below 50ft RA during takeoff, triggers WARNING",
  "frames": [
    { "simTime": 0.0,  "pitch": 0.0,  "ra": 0,  "gs": 150, "throttleL": 0.95, "wow": true },
    { "simTime": 1.0,  "pitch": 3.0,  "ra": 0,  "gs": 155, "throttleL": 0.95, "wow": true },
    { "simTime": 2.0,  "pitch": 7.0,  "ra": 5,  "gs": 158, "throttleL": 0.95, "wow": false },
    { "simTime": 2.5,  "pitch": 9.0,  "ra": 15, "gs": 160, "throttleL": 0.95, "wow": false },
    { "simTime": 3.0,  "pitch": 11.0, "ra": 25, "gs": 162, "throttleL": 0.95, "wow": false },
    { "simTime": 3.5,  "pitch": 13.0, "ra": 40, "gs": 163, "throttleL": 0.95, "wow": false }
  ],
  "expectedExceedances": [
    { "parameter": "Tailstrike", "severity": "Warning", "atFrame": 4 },
    { "parameter": "Tailstrike", "severity": "Warning", "atFrame": 5 }
  ]
}
```

- [ ] **Step 7: Create engine failure scenario**

Create `tests/A320Monitor.Tests/Scenarios/engine-failure-after-v1.json`:

```json
{
  "name": "Engine Failure After V1",
  "description": "Single engine failure after V1, asymmetric thrust with bank",
  "frames": [
    { "simTime": 0.0,  "pitch": 0.0,  "ra": 0,  "gs": 145, "throttleL": 0.95, "throttleR": 0.95, "n1L": 92, "n1R": 92, "wow": true },
    { "simTime": 1.0,  "pitch": 2.0,  "ra": 5,  "gs": 150, "throttleL": 0.95, "throttleR": 0.95, "n1L": 93, "n1R": 93, "wow": false },
    { "simTime": 2.0,  "pitch": 8.0,  "ra": 30, "gs": 148, "throttleL": 0.95, "throttleR": 0.95, "n1L": 0, "n1R": 93, "bank": 5.0, "wow": false },
    { "simTime": 3.0,  "pitch": 10.0, "ra": 60, "gs": 145, "throttleL": 0.95, "throttleR": 0.95, "n1L": 0, "n1R": 95, "bank": 3.0, "wow": false },
    { "simTime": 5.0,  "pitch": 12.0, "ra": 150, "gs": 150, "throttleL": 0.0, "throttleR": 0.95, "n1L": 0, "n1R": 95, "bank": 2.0, "wow": false }
  ],
  "expectedExceedances": []
}
```

- [ ] **Step 8: Create cruise altitude change scenario**

Create `tests/A320Monitor.Tests/Scenarios/cruise-altitude-change.json`:

```json
{
  "name": "Cruise Altitude Change - Soft Cruise Dampening",
  "description": "Step climb in cruise phase, validates dampening suppresses false positives",
  "frames": [
    { "simTime": 0.0,  "altitude": 35000, "fcuAlt": 37000, "vs": 0,    "ias": 250, "pitch": 2.0, "bank": 0.0, "gLoad": 1.0 },
    { "simTime": 2.0,  "altitude": 35000, "fcuAlt": 37000, "vs": 1000, "ias": 248, "pitch": 4.0, "bank": 0.0, "gLoad": 1.0 },
    { "simTime": 10.0, "altitude": 36000, "fcuAlt": 37000, "vs": 800,  "ias": 245, "pitch": 3.5, "bank": 0.0, "gLoad": 1.0 },
    { "simTime": 20.0, "altitude": 36800, "fcuAlt": 37000, "vs": 200,  "ias": 250, "pitch": 2.0, "bank": 0.0, "gLoad": 1.0 },
    { "simTime": 25.0, "altitude": 37000, "fcuAlt": 37000, "vs": 0,    "ias": 250, "pitch": 2.0, "bank": 0.0, "gLoad": 1.0 }
  ],
  "expectedExceedances": []
}
```

- [ ] **Step 9: Commit**

```bash
cd "F:/Fenix Monitor project"
mkdir -p tests/A320Monitor.Tests/Scenarios
git add tests/A320Monitor.Tests/Scenarios/
git commit -m "feat: add all 8 pre-built JSON test scenarios"
```

---

### Task 38: StabilizedApproachTests, RateOfChangeTests, and TelemetryHubTests

**Files:**
- Create: `tests/A320Monitor.Tests/Core/StabilizedApproachTests.cs`
- Create: `tests/A320Monitor.Tests/Core/RateOfChangeTests.cs`
- Create: `tests/A320Monitor.Tests/Web/TelemetryHubTests.cs`

- [ ] **Step 1: Create StabilizedApproachTests**

Create `tests/A320Monitor.Tests/Core/StabilizedApproachTests.cs`:

```csharp
using A320Monitor.Core.Engines;
using A320Monitor.Core.Models;
using A320Monitor.Core.Profiles;
using FluentAssertions;

namespace A320Monitor.Tests.Core;

public class StabilizedApproachTests
{
    private readonly ExceedanceEngine _engine;
    private readonly FenixA320Profile _profile = new();
    private readonly List<ExceedanceEvent> _events = new();

    public StabilizedApproachTests()
    {
        _engine = new ExceedanceEngine(_profile);
        _engine.ExceedanceDetected += e => _events.Add(e);
    }

    [Theory]
    [InlineData(999f, false)]  // below gate — not armed
    [InlineData(1000f, true)]  // at gate — armed
    [InlineData(800f, true)]   // below gate — armed
    public void ApproachArming_AtImcGate1000ft(float radioAlt, bool shouldArm)
    {
        var armed = radioAlt <= _profile.StabilizedApproachGates.ImcAltitudeAal;
        armed.Should().Be(shouldArm);
    }

    [Theory]
    [InlineData(499f, false)]  // below VMC gate — not armed for VMC-only
    [InlineData(500f, true)]   // at VMC gate — armed
    public void ApproachArming_AtVmcGate500ft(float radioAlt, bool shouldArm)
    {
        var armed = radioAlt <= _profile.StabilizedApproachGates.VmcAltitudeAal;
        armed.Should().Be(shouldArm);
    }

    [Fact]
    public void Airspeed_BelowVappMinus5_CautionTriggered()
    {
        _engine.ProcessFrame(FlightPhase.Approach, new TelemetryPayload
        {
            IndicatedAirspeed = _profile.VappKnots - 5.1f,
            RadioAltimeter = 800f,
            SimulationTime = 1.0
        }, isApproachArmed: true);

        _events.Should().Contain(e => e.Parameter == "AirspeedLow" && e.Severity == ExceedanceSeverity.Caution);
    }

    [Fact]
    public void Airspeed_AboveVappPlus10_CautionTriggered()
    {
        _engine.ProcessFrame(FlightPhase.Approach, new TelemetryPayload
        {
            IndicatedAirspeed = _profile.VappKnots + 10.1f,
            RadioAltimeter = 800f,
            SimulationTime = 1.0
        }, isApproachArmed: true);

        _events.Should().Contain(e => e.Parameter == "AirspeedHigh" && e.Severity == ExceedanceSeverity.Caution);
    }

    [Fact]
    public void Pitch_9Point9Degrees_NoExceedance()
    {
        _engine.ProcessFrame(FlightPhase.Approach, new TelemetryPayload
        {
            PitchAngle = 9.9f,
            RadioAltimeter = 800f,
            SimulationTime = 1.0
        }, isApproachArmed: true);

        _events.Where(e => e.Parameter == "PitchHigh").Should().BeEmpty();
    }

    [Fact]
    public void Bank_6Point9Degrees_NoExceedance()
    {
        _engine.ProcessFrame(FlightPhase.Approach, new TelemetryPayload
        {
            BankAngle = 6.9f,
            RadioAltimeter = 800f,
            SimulationTime = 1.0
        }, isApproachArmed: true);

        _events.Where(e => e.Parameter == "BankAngle").Should().BeEmpty();
    }
}
```

- [ ] **Step 2: Create RateOfChangeTests**

Create `tests/A320Monitor.Tests/Core/RateOfChangeTests.cs`:

```csharp
using A320Monitor.Core.Models;
using A320Monitor.IPC;
using FluentAssertions;

namespace A320Monitor.Tests.Core;

public class RateOfChangeTests : IDisposable
{
    private readonly string _filePath;

    public RateOfChangeTests()
    {
        _filePath = Path.Combine(Path.GetTempPath(), $"telemetry_test_{Guid.NewGuid()}.bin");
    }

    public void Dispose()
    {
        if (File.Exists(_filePath)) File.Delete(_filePath);
    }

    [Fact]
    public void PitchRate_CalculatedFromSimulationTimeDelta()
    {
        var injector = new MockTelemetryInjector(_filePath);
        var simulator = new PhysicsSimulator(injector);

        var frames = simulator.SimulateRotation(
            startPitch: 0f, targetPitch: 3f,
            rateDegreesPerSecond: 3.0f, startSimTime: 100.0);

        // Verify rate between consecutive frames
        for (int i = 1; i < frames.Count; i++)
        {
            var dt = frames[i].SimulationTime - frames[i - 1].SimulationTime;
            var dPitch = frames[i].PitchAngle - frames[i - 1].PitchAngle;
            var rate = dPitch / (float)dt;
            rate.Should().BeApproximately(3.0f, 0.1f);
        }
    }

    [Fact]
    public void RollRate_CalculatedFromSimulationTimeDelta()
    {
        var injector = new MockTelemetryInjector(_filePath);
        var simulator = new PhysicsSimulator(injector);

        var frames = simulator.SimulateBankTurn(
            startBank: 0f, targetBank: 10f,
            rateDegreesPerSecond: 5.0f, startSimTime: 50.0);

        for (int i = 1; i < frames.Count; i++)
        {
            var dt = frames[i].SimulationTime - frames[i - 1].SimulationTime;
            var dBank = frames[i].BankAngle - frames[i - 1].BankAngle;
            var rate = dBank / (float)dt;
            rate.Should().BeApproximately(5.0f, 0.1f);
        }
    }

    [Fact]
    public void SimulationTime_MonotonicallyIncreasing()
    {
        var injector = new MockTelemetryInjector(_filePath);
        var simulator = new PhysicsSimulator(injector);

        var frames = simulator.SimulateDescentRate(
            startVS: 0f, targetVS: -1200f,
            rampDurationSeconds: 3f, startSimTime: 0.0);

        for (int i = 1; i < frames.Count; i++)
        {
            frames[i].SimulationTime.Should().BeGreaterThan(frames[i - 1].SimulationTime);
        }
    }
}
```

- [ ] **Step 3: Create TelemetryHubTests**

Create `tests/A320Monitor.Tests/Web/TelemetryHubTests.cs`:

```csharp
using A320Monitor.Core.Models;
using A320Monitor.Web.Dtos;
using FluentAssertions;

namespace A320Monitor.Tests.Web;

public class TelemetryHubTests
{
    [Fact]
    public void TelemetryDto_FromPayload_MapsAllFields()
    {
        var payload = new TelemetryPayload
        {
            IndicatedAirspeed = 142f,
            BaroAltitude = 3500f,
            PitchAngle = 5.0f,
            BankAngle = -2.0f,
            VerticalSpeed = -700f,
            RadioAltimeter = 800f,
            Engine1N1 = 85.5f,
            Engine2N1 = 86.0f,
            Ap1Engaged = 1.0f,
            FcuAltitudeTarget = 4000f,
            WeightOnWheelsLeft = 0.0f,
            SimulationTime = 500.0
        };

        var dto = TelemetryDto.FromPayload(payload, 42);

        dto.Ias.Should().Be(142f);
        dto.Altitude.Should().Be(3500f);
        dto.Pitch.Should().Be(5.0f);
        dto.Bank.Should().Be(-2.0f);
        dto.Vs.Should().Be(-700f);
        dto.Ra.Should().Be(800f);
        dto.N1L.Should().Be(85.5f);
        dto.N1R.Should().Be(86.0f);
        dto.Ap1.Should().BeTrue();
        dto.FcuAlt.Should().Be(4000f);
        dto.Wow.Should().BeFalse();
        dto.FrameId.Should().Be(42);
    }

    [Fact]
    public void ExceedanceDto_FromEvent_FormatsCorrectly()
    {
        var evt = new ExceedanceEvent
        {
            Timestamp = new DateTime(2026, 3, 29, 12, 0, 0, DateTimeKind.Utc),
            SimulationTime = 100.5,
            FlightPhase = FlightPhase.Approach,
            Severity = ExceedanceSeverity.Warning,
            Parameter = "SinkRate",
            Value = 1250f,
            Threshold = 1200f
        };

        var dto = ExceedanceDto.FromEvent(evt);

        dto.Severity.Should().Be("Warning");
        dto.Parameter.Should().Be("SinkRate");
        dto.Value.Should().Be(1250f);
        dto.Threshold.Should().Be(1200f);
        dto.BreachMagnitude.Should().Be(50f);
        dto.Phase.Should().Be("Approach");
    }

    [Fact]
    public void TelemetryDto_WowFlag_TrueWhenEitherMainGearOnGround()
    {
        var payload = new TelemetryPayload
        {
            WeightOnWheelsLeft = 1.0f,
            WeightOnWheelsRight = 0.0f,
        };

        var dto = TelemetryDto.FromPayload(payload, 1);
        dto.Wow.Should().BeTrue();
    }
}
```

- [ ] **Step 4: Run tests**

```bash
dotnet test tests/A320Monitor.Tests --filter "StabilizedApproachTests|RateOfChangeTests|TelemetryHubTests" --verbosity normal
```

Expected: All pass.

- [ ] **Step 5: Commit**

```bash
git add tests/A320Monitor.Tests/Core/StabilizedApproachTests.cs tests/A320Monitor.Tests/Core/RateOfChangeTests.cs tests/A320Monitor.Tests/Web/TelemetryHubTests.cs
git commit -m "test: add stabilized approach boundary, rate-of-change, and SignalR hub tests"
```

---

### Task 39: Service Worker for PWA Offline Caching

**Files:**
- Create: `src/A320Monitor.Client/src/sw.ts`
- Modify: `src/A320Monitor.Client/src/main.tsx`

- [ ] **Step 1: Create service worker**

Create `src/A320Monitor.Client/src/sw.ts`:

```typescript
/// <reference lib="webworker" />

const CACHE_NAME = 'a320-monitor-v1';
const STATIC_ASSETS = [
  '/',
  '/index.html',
  '/manifest.json',
];

self.addEventListener('install', (event: ExtendableEvent) => {
  event.waitUntil(
    caches.open(CACHE_NAME).then((cache) => cache.addAll(STATIC_ASSETS))
  );
  (self as unknown as ServiceWorkerGlobalScope).skipWaiting();
});

self.addEventListener('activate', (event: ExtendableEvent) => {
  event.waitUntil(
    caches.keys().then((keys) =>
      Promise.all(
        keys.filter((key) => key !== CACHE_NAME).map((key) => caches.delete(key))
      )
    )
  );
  (self as unknown as ServiceWorkerGlobalScope).clients.claim();
});

self.addEventListener('fetch', (event: FetchEvent) => {
  // Network-first for API/SignalR, cache-first for static assets
  if (event.request.url.includes('/hubs/') || event.request.url.includes('/api/')) {
    return; // let network handle SignalR and API calls
  }

  event.respondWith(
    caches.match(event.request).then((cached) => {
      return cached || fetch(event.request).then((response) => {
        const clone = response.clone();
        caches.open(CACHE_NAME).then((cache) => cache.put(event.request, clone));
        return response;
      });
    })
  );
});
```

- [ ] **Step 2: Register service worker in main.tsx**

Add to the bottom of `src/A320Monitor.Client/src/main.tsx`, after the `createRoot` call:

```typescript
// Register service worker for PWA
if ('serviceWorker' in navigator) {
  window.addEventListener('load', () => {
    navigator.serviceWorker.register('/sw.js').catch(() => {
      // SW registration failed — app still works without it
    });
  });
}
```

- [ ] **Step 3: Commit**

```bash
git add src/A320Monitor.Client/src/sw.ts src/A320Monitor.Client/src/main.tsx
git commit -m "feat: add service worker for PWA offline caching of static assets"
```

---

### Task 40: Final Full Suite Verification (all 42 tasks complete)

- [ ] **Step 1: Run all .NET tests**

```bash
cd "F:\Fenix Monitor project"
dotnet test tests/A320Monitor.Tests --verbosity normal
```

Expected: ALL tests pass.

- [ ] **Step 2: Verify frontend builds**

```bash
cd "F:/Fenix Monitor project/src/A320Monitor.Client"
npx vite build
```

Expected: Build succeeds.

- [ ] **Step 3: Verify full .NET build**

```bash
cd "F:\Fenix Monitor project"
dotnet build --configuration Release
```

Expected: Build succeeded with 0 errors.

- [ ] **Step 4: Final commit**

```bash
cd "F:\Fenix Monitor project"
git add -A
git commit -m "chore: verify full build and test suite passes"
```

---

## Verification

### How to test end-to-end without MSFS:

1. **Start the MockTelemetryInjector** (from a test or console app) writing to a local `telemetry.bin`
2. **Start A320Monitor.Web** — it reads from the same file and broadcasts via SignalR
3. **Open the React client** at `http://localhost:5173` — gauges should animate with mock data
4. **Trigger exceedances** by injecting frames with values beyond thresholds — alerts should appear in the ExceedancePanel

### Key test commands:

```bash
# Run all tests
dotnet test tests/A320Monitor.Tests --verbosity normal

# Run specific test category
dotnet test tests/A320Monitor.Tests --filter "ExceedanceEngineTests"
dotnet test tests/A320Monitor.Tests --filter "FlightPhaseEngineTests"
dotnet test tests/A320Monitor.Tests --filter "FullPipelineTests"

# Build everything
dotnet build
cd src/A320Monitor.Client && npx vite build
```
