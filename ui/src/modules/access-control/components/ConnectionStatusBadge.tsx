import type { TurnstileConnectionState } from '../types';

interface Props {
  state: TurnstileConnectionState | null;
  udpReachable?: boolean;
  tcp1Reachable?: boolean;
  tcp2Reachable?: boolean;
  latencyMs?: number | null;
}

const stateConfig: Record<TurnstileConnectionState, { label: string; color: string }> = {
  Disconnected:    { label: 'Desconectado',   color: 'bg-gray-100 text-gray-500' },
  UdpOnly:         { label: 'UDP Ativo',       color: 'bg-yellow-100 text-yellow-700' },
  Tcp1Connected:   { label: 'TCP1 Conectado',  color: 'bg-blue-100 text-blue-700' },
  Tcp2Connected:   { label: 'TCP2 Conectado',  color: 'bg-blue-100 text-blue-700' },
  FullyConnected:  { label: 'Conectado',       color: 'bg-green-100 text-green-700' },
};

export function ConnectionStatusBadge({ state, udpReachable, tcp1Reachable, tcp2Reachable, latencyMs }: Props) {
  if (!state) {
    return (
      <span className="inline-flex items-center gap-1 px-2 py-1 rounded-full text-xs font-medium bg-gray-100 text-gray-500">
        <span className="w-2 h-2 rounded-full bg-gray-400" />
        Não testado
      </span>
    );
  }

  const cfg = stateConfig[state];
  const dotColor = state === 'Disconnected' ? 'bg-gray-400'
    : state === 'UdpOnly' ? 'bg-yellow-500'
    : 'bg-green-500';

  return (
    <div className="flex flex-col gap-1">
      <span className={`inline-flex items-center gap-1 px-2 py-1 rounded-full text-xs font-medium ${cfg.color}`}>
        <span className={`w-2 h-2 rounded-full ${dotColor}`} />
        {cfg.label}
        {latencyMs != null && state !== 'Disconnected' && (
          <span className="ml-1 opacity-70">{latencyMs.toFixed(1)}ms</span>
        )}
      </span>

      {(udpReachable != null || tcp1Reachable != null || tcp2Reachable != null) && (
        <div className="flex gap-2 text-xs text-gray-500">
          {udpReachable != null && (
            <span className={udpReachable ? 'text-green-600' : 'text-red-500'}>
              UDP {udpReachable ? '✓' : '✗'}
            </span>
          )}
          {tcp1Reachable != null && (
            <span className={tcp1Reachable ? 'text-green-600' : 'text-red-500'}>
              TCP1 {tcp1Reachable ? '✓' : '✗'}
            </span>
          )}
          {tcp2Reachable != null && (
            <span className={tcp2Reachable ? 'text-green-600' : 'text-red-500'}>
              TCP2 {tcp2Reachable ? '✓' : '✗'}
            </span>
          )}
        </div>
      )}
    </div>
  );
}
