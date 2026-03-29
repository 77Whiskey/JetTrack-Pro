# A320 Pilot Performance Monitor — Design Specification

**Date:** 2026-03-29
**Status:** Approved
**Approach:** Bottom-Up IPC-First (Approach A)

## 1. Overview

A professional-grade, modular pilot performance monitoring system for the Fenix A320 (BFU update) in MSFS 2024. The system captures real-time telemetry from the simulator via a C++ WASM module, transports it through a RAM-disk backed memory-mapped file bridge to an external C#/.NET 8 application, and presents it on a dark-mode EFB dashboard optimized for iPad.

### Hard Architectural Constraints

1. **ZERO SimConnect** — all telemetry flows through memory-mapped files, never SimConnect.
2. **IPC via Memory-Mapped File** — WASM writes `telemetry.bin` to the MSFS Work Folder; C# reads it via `MemoryMappedFile`.
3. **Evidence-Based Variables** — exclusively Fenix LVARs (e.g., `A_FC_THROTTLE_LEFT_INPUT`, `S_MIP_GEAR`, `E_FCU_ALTITUDE`).
4. **Strict FCOM/FCTM Thresholds** — stabilized approach gates at 1000ft AAL (IMC) / 500ft AAL (VMC).

### Solution Topology

| Project | Type | Purpose |
|---------|------|---------|
| `A320Monitor.Core` | C# Class Library | Logic Engine, Interfaces, Models |
| `A320Monitor.IPC` | C# Class Library | Memory-Mapped File Reader, Checksum Validator, MockTelemetryInjector |
| `A320Monitor.Web` | ASP.NET Core | Kestrel Server + SignalR WebSocket API (0.0.0.0:8084) |
| `A320Monitor.Tests` | xUnit | TDD test project |
| `A320Monitor.Client` | React/TypeScript | Vite + Tailwind CSS + Zustand + HTML5 Canvas frontend |
| `A320Monitor.Wasm` | C++ WASM | MSFS 2024 WASM Module |

### Build Order (Bottom-Up IPC-First)

1. Binary struct contract (C header + C# mirror)
2. MockTelemetryInjector + PhysicsSimulator
3. IPC Reader with CRC32 validation
4. Core Logic Engine (FlightPhaseEngine + ExceedanceEngine)
5. Web/SignalR layer
6. React Client
7. WASM Module (last — tested via MockInjector until then)

---

## 2. Binary Telemetry Contract

### Frame Structure (532 bytes total)

| Segment | Offset | Size | Contents |
|---------|--------|------|----------|
| **Header** | 0 | 16B | See below |
| **Payload** | 16 | 512B | Fixed-width packed C-struct, zero-padded |
| **Footer** | 528 | 4B | CRC32 checksum of bytes 0–527 |

### Header (16 bytes)

| Field | Type | Size | Description |
|-------|------|------|-------------|
| `MagicBytes` | uint8[4] | 4B | `0x46 0x4E 0x58 0x4D` ("FNXM") |
| `StructVersion` | uint16 | 2B | Starts at 1, incremented on layout changes |
| `AircraftProfileID` | uint16 | 2B | Identifies the aircraft profile (1 = Fenix A320) |
| `FrameSequenceID` | uint64 | 8B | Monotonically incrementing, detects stale data and WASM crashes |

### Payload Layout (512 bytes)

| Offset | Group | Fields | Size |
|--------|-------|--------|------|
| 0 | **SimulationTime** | float64 — high-precision sim time for rate-of-change dt calculations | 8B |
| 8 | **Flight Controls** (~10 fields) | `A_FC_THROTTLE_LEFT_INPUT`, `A_FC_THROTTLE_RIGHT_INPUT`, sidestick pitch/roll, rudder pedals, `A_FC_SPEEDBRAKE_LEVER`, flap lever, `N_FC_CAPT_TILLER` | ~40B |
| 48 | **Primary Flight Data** (~14 fields) | IAS, TAS, GS, Mach, baro altitude, **radio altimeter (RA)**, pitch, bank, heading mag/true, vertical speed, **LOC deviation**, **GS deviation**, flight path angle, **vertical acceleration (G-load)** | ~56B |
| 104 | **Engine Parameters** (~12 fields) | N1/N2/EGT/FF per engine, thrust lever angle L/R, `S_ENG_MASTER_1`, `S_ENG_MASTER_2` | ~48B |
| 152 | **Autoflight/FCU** (~14 fields) | AP1/AP2 engaged, A/THR engaged, **FCU ALT target**, FCU SPD/HDG/VS targets, lateral/vertical modes, LOC/GS captured, ATHR mode, expedite, managed speed/altitude flags | ~56B |
| 208 | **Landing Gear & Ground** (~8 fields) | `S_MIP_GEAR`, nose/left/right gear position, WOW L/R/nose, ground speed | ~32B |
| 240 | **Phase Trigger Switches** (~5 fields) | `S_OH_ELEC_EXT_PWR`, parking brake, beacon light, landing memo, seatbelt sign (note: `S_ENG_MASTER_1/2` read from Engine Parameters group) | ~20B |
| 260 | **ReservedPadding** | byte[252] — first byte is WASM error status bitmask, remainder is zero-padded expansion zone for future emergency LVARs | 252B |
| 512 | *(end of payload)* | | |

### Footer (4 bytes)

CRC32 checksum computed over bytes 0–527 (header + payload). Detects torn reads when the C# client reads while the WASM module is mid-write.

### Versioning Strategy

`StructVersion` starts at 1. New fields are added into `ReservedPadding`. The C# reader checks the version and uses the matching `[StructLayout]`. Old readers ignore unknown versions gracefully.

---

## 3. IPC Layer (A320Monitor.IPC)

### ITelemetryReader Interface

Abstracts the source of telemetry frames. Two implementations:

- **`MemoryMappedTelemetryReader`** — production reader, opens `telemetry.bin` via `MemoryMappedFile.CreateFromFile()`
- **`MockTelemetryInjector`** — test harness, writes synthetic frames to a local `telemetry.bin`

### Frame Validation Pipeline

1. Read 532 bytes from the mapped file
2. Validate magic bytes (`0x464E584D`)
3. Compute CRC32 of bytes 0–527, compare to footer at offset 528
4. Verify `FrameSequenceID` > last seen ID (reject stale/duplicate frames)
5. If all checks pass: deserialize via `unsafe` pointer cast to `TelemetryFrame` struct
6. If any check fails: discard frame, increment error counter, retry on next poll

### Stale Data Detection

If `FrameSequenceID` hasn't changed in 200ms (4 consecutive polls at 20Hz), emit a `WasmStalled` event to the Core Logic Engine.

### TelemetryFrame C# Struct

Uses `[StructLayout(LayoutKind.Explicit)]` with exact byte offsets matching the C header. Includes all field groups and the `ReservedPadding` byte array.

### MockTelemetryInjector

The critical TDD enabler. Simulates the WASM module by writing binary telemetry to a local file.

**Fluent API:**
```
injector.WithPitch(5.0f).WithAltitude(3000f).WithPhase(FlightPhase.Approach).Write()
```

**Scenario Playback:**
Load a sequence of frames from JSON files to simulate entire flight segments.

**PhysicsSimulator** (for rate-of-change testing):
- `SimulateRotation(targetPitch: 15f, rateDegreesPerSecond: 3.0f)` — generates interpolated frames with exact 3 degrees/s pitch increase using `SimulationTime` deltas
- `SimulateDescentRate(targetVS: -1200f, rampDurationSeconds: 5.0f)` — smooth VS ramp
- `SimulateBankTurn(targetBank: 25f, rateDegreesPerSecond: 5.0f)` — roll rate simulation
- All physics methods produce frame sequences with monotonically increasing `SimulationTime` and correct `FrameSequenceID` increments

---

## 4. Core Logic Engine (A320Monitor.Core)

### IAircraftProfile Interface

Defines variable sets, phase transition rules, and exceedance thresholds per aircraft type.

```
IAircraftProfile
  ├── PhaseTransitionRules: Dictionary<FlightPhase, PhaseTransitionRule[]>
  ├── ExceedanceThresholds: ExceedanceThresholdSet
  ├── CruiseDampeningConfig: DampeningConfig
  └── StabilizedApproachGates: { ImcAltitudeAal: 1000, VmcAltitudeAal: 500 }
```

The `FenixA320Profile` is the first and currently only implementation.

### Flight Phase State Machine (FlightPhaseEngine)

**10 phases:** `Preflight` → `TaxiOut` → `TakeoffRoll` → `Climb` → `Cruise` → `Descent` → `Approach` → `Landing` → `Rollout` → `TaxiIn`

Each transition is evaluated per frame against `PhaseTransitionRule[]` from the active profile. Example transitions:

- **TakeoffRoll:** `A_FC_THROTTLE_LEFT_INPUT >= FLX/TOGA` AND `GroundSpeed > 90kt` AND `WeightOnWheels == true`
- **Approach:** Activates when descending through a configurable altitude with ILS captured or manual approach criteria met

**Cruise Dampening:** When phase is `Cruise`, altitude and speed exceedance checks are suppressed for a configurable window (default 10 seconds) after phase entry. Prevents false positives during Fenix BFU "Soft Cruise" transition.

**Approach Arming:** Entering `Approach` phase arms the stabilized approach alerting matrix. Rigid exceedance monitoring activates at exactly 1000ft AAL (IMC) or 500ft AAL (VMC) radio altimeter gates.

### Exceedance Detection Engine (ExceedanceEngine)

Evaluates every incoming frame against the active `ExceedanceThresholdSet`.

**FenixA320Profile Baseline Thresholds (FCOM/FCTM):**

#### Takeoff Rotation Limits
- Target rotation rate: 3.0 degrees/second
- Target pitch: 15.0 degrees
- Tailstrike severe WARNING: pitch > 10.0 degrees AND radio altimeter < 50ft

#### Stabilized Approach (Armed at gate altitude)
| Parameter | CAUTION Threshold | WARNING Threshold |
|-----------|-------------------|-------------------|
| Pitch | > 10.0 degrees or < -2.5 degrees | > 12.0 degrees or < -5.0 degrees |
| Sink Rate | > 1000 fpm | > 1200 fpm |
| Bank Angle | > 7.0 degrees | > 10.0 degrees |
| Airspeed | < VAPP - 5kt or > VAPP + 10kt | < VAPP - 10kt or > VAPP + 15kt |

#### Landing (at Weight-On-Wheels == true)
- Hard landing CAUTION: vertical acceleration > 2.0G or sink rate > 360 fpm
- Hard landing WARNING: vertical acceleration > 2.6G or sink rate > 540 fpm
- Normal touchdown pitch: 5.0 to 7.0 degrees

**Rate-of-Change Detection:**
Uses `SimulationTime` deltas between consecutive frames to compute pitch rate, roll rate, and VS acceleration. Can alert on rates (e.g., pitch rate > 5 degrees/s).

### Alert Event Model

```
ExceedanceEvent {
    Timestamp: DateTime (UTC)
    SimulationTime: float64
    FlightPhase: FlightPhase
    Severity: Caution | Warning
    Parameter: string (e.g., "SinkRate")
    Value: float
    Threshold: float
    BreachMagnitude: float (value - threshold)
    FrameSnapshot: TelemetryFrame
}
```

### Serilog Integration

Every `ExceedanceEvent` is permanently written to disk in real-time via Serilog structured JSON logging.

- **Sink:** Rolling JSON file at `logs/exceedances-{date}.json`
- **Content:** Full `ExceedanceEvent` including UTC timestamp, flight phase, raw LVAR values, and breach magnitude
- **Purpose:** Rigorous post-flight debriefing

---

## 5. Web API Layer (A320Monitor.Web)

### Kestrel Server

ASP.NET Core self-hosted on `0.0.0.0:8084`. No IIS dependency. Serves the built React app from `wwwroot/` via static file middleware.

### SignalR Hub (TelemetryHub)

**Endpoint:** `/hubs/telemetry`

**Server → Client events:**
| Event | Rate | Description |
|-------|------|-------------|
| `ReceiveTelemetry(TelemetryDto)` | **20Hz** (full rate, no throttling) | Frame data for all gauges |
| `ReceivePhaseChange(PhaseChangeDto)` | On transition | Flight phase change event |
| `ReceiveExceedance(ExceedanceDto)` | Immediate | Tiered CAUTION/WARNING alert |
| `ReceiveConnectionHealth(HealthDto)` | 1Hz | WASM heartbeat status |

**Client → Server:** `Subscribe()` / `Unsubscribe()` for connection lifecycle.

### DTO Projection

- `TelemetryDto` — flat JSON with only frontend-needed fields (no binary padding or reserved bytes)
- `ExceedanceDto`, `PhaseChangeDto`, `HealthDto` — separate DTOs
- All DTOs use camelCase naming for JavaScript consumption

### CORS

Configured to allow `localhost:5173` (Vite dev) and same-origin (production).

---

## 6. React Frontend (A320Monitor.Client)

**Stack:** React 18 + TypeScript + Vite + Tailwind CSS + Zustand + HTML5 Canvas + SignalR client

### Hybrid Rendering Architecture

**CRITICAL:** Primary flight instruments use HTML5 Canvas for 60fps GPU-accelerated rendering. The EFB shell uses React DOM + Tailwind CSS.

| Component | Renderer | Data Source |
|-----------|----------|-------------|
| `<AttitudeIndicator>` | **Canvas** | `useTelemetryStore(s => s.primaryFlight.pitch, s.primaryFlight.bank)` |
| `<AirspeedTape>` | **Canvas** | `useTelemetryStore(s => s.primaryFlight.ias)` |
| `<AltitudeTape>` | **Canvas** | `useTelemetryStore(s => s.primaryFlight.altitude)` |
| `<VerticalSpeedGauge>` | **Canvas** | `useTelemetryStore(s => s.primaryFlight.vs)` |
| `<RadioAltimeter>` | **Canvas** | `useTelemetryStore(s => s.primaryFlight.ra)` |
| `<N1Gauge>` (x2) | **Canvas** | `useTelemetryStore(s => s.engines.n1L)` / `n1R` |
| `<Header>` | React DOM | Phase, connection health, sim time |
| `<ExceedancePanel>` | React DOM | Scrolling alert log (amber/red) |
| `<StatusBar>` | React DOM | Throttle, gear, flaps, speedbrake |

Canvas components subscribe to specific Zustand slices and draw directly on their canvas via `requestAnimationFrame`, avoiding React DOM re-renders at 20Hz.

### Zustand Store Architecture

```
useTelemetryStore (single store, granular selectors)
  ├── flightControls: { throttleL, throttleR, ... }
  ├── primaryFlight: { ias, altitude, pitch, bank, vs, ra, locDev, gsDev, gLoad, ... }
  ├── engines: { n1L, n1R, egtL, egtR, ... }
  ├── autoflight: { ap1, ap2, athr, fcuAlt, fcuSpd, ... }
  ├── gear: { leverPos, noseGear, wowL, wowR, ... }
  ├── phase: FlightPhase
  ├── connectionHealth: { wasmAlive, signalRConnected, lastFrameId }
  └── exceedances: ExceedanceEvent[]
```

### Dashboard Layout (iPad 2048x1536, dark mode)

```
+----------------------------------------------------------+
|  HEADER: Phase Badge | Connection Status | SimTime/UTC    |
+------------------------------------+---------------------+
|                                    |                     |
|  PRIMARY FLIGHT DISPLAY (Canvas)   |  EXCEEDANCE PANEL   |
|  +----------+ +-----------+        |  (React DOM)        |
|  | Airspeed | |  Altitude |        |                     |
|  |   Tape   | |    Tape   |        |  [CAUTION] Pitch    |
|  +----------+ +-----------+        |  10.2 deg (> 10.0)  |
|                                    |  @ 08:42:31 UTC     |
|  +--------------------+            |                     |
|  |   Attitude Ind.    |            |  [WARNING] SinkRate |
|  |   (Pitch / Bank)   |            |  1250fpm (> 1200)   |
|  +--------------------+            |  @ 08:42:28 UTC     |
|                                    |                     |
|  +----------+ +-----------+        |  --- scroll ---     |
|  |   V/S    | |  Radio    |        |                     |
|  |  Gauge   | |   Alt     |        |                     |
|  +----------+ +-----------+        |                     |
+------------------------------------+---------------------+
|  FOOTER: Throttle | Gear | Flaps | SPD BRK | N1 Gauges  |
+----------------------------------------------------------+
```

### PWA Configuration

- `manifest.json`: `display: "standalone"`, `theme_color: "#0a0a0a"`
- Service worker for offline static asset caching
- Touch-friendly hit targets (minimum 44px)
- No browser chrome when added to iPad home screen

### SignalR Client

- `@microsoft/signalr` package
- Auto-reconnect with exponential backoff
- Connection state reflected in header health indicator
- On `ReceiveTelemetry` → single atomic `setState` update to Zustand store per frame

---

## 7. WASM Module (A320Monitor.Wasm)

### Module Lifecycle

- **`module_init()`**: Subscribe to all ~65 Fenix LVARs/HVARs via **MSFS 2024 Vars API v2** (`fsVarsAircraftVarGet`). Store compiled handles. Register 20Hz timer via `register_timer_event`.
- **`module_deinit()`**: Close file handle, unregister timer.

### Timer Callback (20Hz — every 50ms)

1. Read all cached variable handles via `fsVarsAircraftVarGet`
2. Pack values into `TelemetryPayload` C-struct (512 bytes)
3. Set `SimulationTime` from MSFS absolute simulation time
4. Increment `FrameSequenceID`
5. Compute CRC32 of header + payload (bytes 0–527)
6. Write full 532-byte frame via `fwrite` to `telemetry.bin` in WASM Work folder
7. `fflush` to ensure data reaches disk/RAM-disk

### File Path

`%LOCALAPPDATA%\Packages\Microsoft.Limitless_<hash>\LocalState\packages\<module>\work\telemetry.bin`

### Variable Registration Table

Static array mapping LVAR names to struct offsets:
```c
struct VarMapping {
    const char* lvarName;    // e.g., "L:A_FC_THROTTLE_LEFT_INPUT"
    size_t payloadOffset;    // byte offset within 512B payload
    VarType type;            // FLOAT32, FLOAT64, BOOL
};
```

### Error Handling

- Unresolved variable handle: write `0.0` for that field, set `ReservedPadding[0]` as a bitmask error status byte (bit 0 = any variable unresolved)
- File I/O failure: increment error counter, retry next tick, never crash

---

## 8. Testing Strategy (A320Monitor.Tests)

### TDD with MockTelemetryInjector

All tests run in total isolation from MSFS 2024. The `MockTelemetryInjector` with `PhysicsSimulator` is the sole data source.

### Test Categories

| Category | What It Tests | Data Source |
|----------|--------------|-------------|
| IPC Unit Tests | CRC32, magic bytes, stale detection, torn-read rejection | MockTelemetryInjector raw bytes |
| Core Logic Unit Tests | All 10 phase transitions, exceedance detection, rate calculations, cruise dampening | MockTelemetryInjector.PhysicsSimulator |
| Stabilized Approach Tests | Arming at 1000ft/500ft gates, boundary values for all parameters | Pre-built scenario sequences |
| Landing Tests | Hard landing (G > 2.6, VS > 540fpm), touchdown pitch (5-7 deg), WOW transition | MockTelemetryInjector |
| Integration Tests | Full pipeline: MockInjector → IPC → Core → SignalR | In-memory test server |
| SignalR Hub Tests | DTO serialization, 20Hz timing, reconnection | Microsoft.AspNetCore.SignalR.Testing |

### Pre-Built Scenario Files (tests/scenarios/)

- `normal-approach-ilscat1.json` — clean ILS CAT I approach, 3000ft to touchdown
- `unstable-approach-high-sink.json` — sink rate > 1000fpm at 800ft AAL
- `go-around-from-500ft.json` — TOGA thrust at 500ft
- `hard-landing-2.8g.json` — touchdown exceeding 2.6G
- `takeoff-rotation-3dps.json` — normal rotation at 3 deg/s to 15 deg pitch
- `tailstrike-risk.json` — over-rotation > 10 deg below 50ft RA
- `engine-failure-after-v1.json` — single engine failure after V1
- `cruise-altitude-change.json` — Soft Cruise dampening validation

### Boundary Value Testing

Every FCOM threshold gets explicit boundary tests at threshold-1, threshold, and threshold+1:
- `SinkRate_999fpm_NoExceedance()`
- `SinkRate_1000fpm_CautionTriggered()`
- `SinkRate_1001fpm_CautionTriggered()`
- `SinkRate_1200fpm_WarningTriggered()`

### RED-GREEN-REFACTOR Workflow

1. **RED:** Write failing test asserting expected behavior
2. **GREEN:** Implement minimum code to pass
3. **REFACTOR:** Clean up while keeping tests green
