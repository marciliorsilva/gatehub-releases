// =============================================================================
// ConnectionTimeline — faixa horizontal de eventos recentes
//
// Cada evento é um bloco colorido por protocolo/direção.
// Os últimos MAX_VISIBLE eventos são exibidos da esquerda para a direita.
// =============================================================================

import type { TraceEvent } from '../types';

interface ConnectionTimelineProps {
  events:          TraceEvent[];
  selectedEventId?: number | null;
  onSelectEvent?:  (id: number) => void;
}

const MAX_VISIBLE = 60;

function getEventColor(event: TraceEvent): string {
  if (!event.success) return '#ef4444'; // erro → vermelho
  if (event.direction === 'Internal') return '#6b7280'; // info → cinza
  if (event.protocol === 'TCP1')      return '#a78bfa'; // TCP1 → roxo
  if (event.protocol === 'TCP2')      return '#f472b6'; // TCP2 → rosa
  // UDP
  return event.direction === 'Send' ? '#60a5fa' : '#34d399'; // azul / verde
}

function getEventTitle(event: TraceEvent): string {
  const dir = event.direction === 'Send' ? '→' : event.direction === 'Receive' ? '←' : '○';
  const latency = event.durationMs != null ? ` ${event.durationMs.toFixed(1)}ms` : '';
  const err = event.success ? '' : ` ✗ ${event.errorMessage ?? 'erro'}`;
  return `[${event.id}] ${dir} ${event.protocol} ${event.operation}${latency}${err}\n${event.endpoint}\n${new Date(event.timestamp).toLocaleTimeString()}`;
}

export function ConnectionTimeline({ events, selectedEventId, onSelectEvent }: ConnectionTimelineProps) {
  const visible = events.slice(-MAX_VISIBLE);

  if (visible.length === 0) {
    return (
      <div style={{
        backgroundColor: '#0f172a',
        borderRadius: 6,
        padding: '10px 14px',
        color: '#64748b',
        fontSize: 12,
        fontStyle: 'italic',
      }}>
        Nenhum evento capturado. Conecte a controladora e execute uma operação.
      </div>
    );
  }

  return (
    <div style={{
      backgroundColor: '#0f172a',
      borderRadius: 6,
      padding: '8px 12px',
    }}>
      {/* Legenda */}
      <div style={{ display: 'flex', gap: 12, fontSize: 11, color: '#64748b', marginBottom: 6 }}>
        <span><span style={{ color: '#60a5fa' }}>■</span> UDP SEND</span>
        <span><span style={{ color: '#34d399' }}>■</span> UDP RECV</span>
        <span><span style={{ color: '#a78bfa' }}>■</span> TCP1</span>
        <span><span style={{ color: '#f472b6' }}>■</span> TCP2</span>
        <span><span style={{ color: '#6b7280' }}>■</span> INFO</span>
        <span><span style={{ color: '#ef4444' }}>■</span> ERRO</span>
      </div>

      {/* Timeline de blocos */}
      <div style={{
        display: 'flex',
        gap: 2,
        alignItems: 'center',
        flexWrap: 'wrap',
        minHeight: 24,
      }}>
        {visible.map(event => (
          <div
            key={event.id}
            title={getEventTitle(event)}
            onClick={() => onSelectEvent?.(event.id)}
            style={{
              width: 10,
              height: 22,
              borderRadius: 2,
              backgroundColor: getEventColor(event),
              cursor: 'pointer',
              border: event.id === selectedEventId ? '2px solid #fff' : '2px solid transparent',
              boxSizing: 'border-box',
              opacity: event.success ? 1 : 0.85,
              transition: 'opacity 0.1s',
            }}
          />
        ))}
      </div>

      <div style={{ fontSize: 11, color: '#475569', marginTop: 4 }}>
        {visible.length} de {events.length} evento{events.length !== 1 ? 's' : ''} (últimos {MAX_VISIBLE} visíveis)
      </div>
    </div>
  );
}
