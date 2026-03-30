import { useEffect, useRef } from 'react';
import { HubConnectionBuilder, LogLevel } from '@microsoft/signalr';
import { useTelemetryStore } from '../stores/telemetryStore';
import type { TelemetryDto, ExceedanceDto, PhaseChangeDto, HealthDto } from '../types/telemetry';

export function useSignalR() {
  const connectionRef = useRef<ReturnType<typeof HubConnectionBuilder.prototype.build> | null>(null);
  const { setSignalRConnected } = useTelemetryStore.getState();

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
