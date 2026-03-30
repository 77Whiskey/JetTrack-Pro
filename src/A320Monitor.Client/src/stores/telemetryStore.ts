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
