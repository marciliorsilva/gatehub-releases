export type RealtimeRole = 'server' | 'client' | 'connecting' | 'reconnecting' | 'discovering' | 'error' | 'disabled';

/** "sent" = this machine sent | "received" = received from remote | "info" = system | "error" = error */
export type RealtimeLogLevel = 'info' | 'sent' | 'received' | 'error';

export interface RealtimeLogEntry {
  timestamp: string;
  level: RealtimeLogLevel;
  message: string;
}

export interface RealtimeStatusInfo {
  enabled: boolean;
  role: RealtimeRole;
  localIp: string | null;
  port: number;
  serverAddress: string | null;
  connectedClients: number;
  connectedAt: string | null;
  error: string | null;
  suggestion: string | null;
  sentEventsCount: number;
  receivedEventsCount: number;
  lastEventAt: string | null;
  recentLogs: RealtimeLogEntry[];
}

export interface ComandaStatusChangedPayload {
  comandaId: number;
  numeroComanda: number;
  newStatus: string;
  origin: string;
  correlationId: string;
  machineName: string;
}

export type RealtimePushEvent =
  | { type: 'realtimeStatusChanged'; data: RealtimeStatusInfo }
  | { type: 'realtimeComandaStatusChanged'; data: ComandaStatusChangedPayload };
