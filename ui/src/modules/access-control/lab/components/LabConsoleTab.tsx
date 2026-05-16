import { useState, useEffect, useRef, useCallback } from 'react';
import { labService } from '../services/labService';
import { PacketViewer } from './PacketViewer';
import { ConnectionTimeline } from './ConnectionTimeline';
import type { TraceEvent, TraceDirection, TraceProtocol, Controladora } from '../types';

// =============================================================================
// LabConsoleTab — console de logs TCP/UDP extraído do LabConsolePage
//
// Props:
//   filterIp — quando fornecido, exibe apenas eventos cujo endpoint
//              começa com esse IP. Útil para isolar logs por controladora.
// =============================================================================

const POLL_INTERVAL_MS = 800;

type FilterProtocol  = 'All' | TraceProtocol;
type FilterDirection = 'All' | TraceDirection;

const directionLabel: Record<TraceDirection, string> = {
  Send:     '↗ Enviado',
  Receive:  '↙ Recebido',
  Internal: '● Sistema',
};

const directionColor: Record<string, string> = {
  Send:     '#60a5fa',
  Receive:  '#34d399',
  Internal: '#94a3b8',
};

const protocolColor: Record<string, string> = {
  UDP:  '#f59e0b',
  TCP1: '#a78bfa',
  TCP2: '#f472b6',
  None: '#64748b',
};

const protocolDisplayName: Record<string, string> = {
  UDP:  'Controle',
  TCP1: 'Leitura',
  TCP2: 'Monitor',
  None: 'Sistema',
};

const operationMap: Record<string, string> = {
  'ServerSession:Start':              'Sessão iniciada',
  'ServerSession:ConnectingTcp1':     'Conectando canal de leitura...',
  'ServerSession:ConnectingTcp2':     'Conectando canal de eventos...',
  'ServerSession:Connected':          'Controladora conectada',
  'ServerSession:KeepAlive':          'Verificação de conexão',
  'ServerSession:KeepAliveError':     'Falha na verificação de conexão',
  'ServerSession:Tcp1Disconnected':   'Canal de leitura desconectado',
  'ServerSession:Tcp2Disconnected':   'Canal de eventos desconectado',
  'ServerSession:Tcp1Reconnected':    'Canal de leitura reconectado',
  'ServerSession:Tcp2Reconnected':    'Canal de eventos reconectado',
  'ServerSession:Tcp1ReconnectFailed':'Falha ao reconectar canal de leitura',
  'ServerSession:Tcp2ReconnectFailed':'Falha ao reconectar canal de eventos',
  'ServerSession:FatalError':         'Erro fatal — servidor parou',
  'ServerSession:Stopped':            'Sessão encerrada',
  'XmlMonitor:Started':               'Monitor de integração XML iniciado',
  'KeepAlive':                        'Verificação de conexão',
  'Relay1_On':                        'Relé 1 — ligar',
  'Relay1_Off':                       'Relé 1 — desligar',
  'Relay1_Pulse':                     'Relé 1 — pulso de acesso',
  'Relay2_On':                        'Relé 2 — ligar',
  'Relay2_Off':                       'Relé 2 — desligar',
  'Relay2_Pulse':                     'Relé 2 — pulso de acesso',
};

function translateOperation(op: string): string {
  return operationMap[op] ?? op.replace('ServerSession:', '');
}

function formatTimestamp(iso: string): string {
  try {
    const d = new Date(iso);
    return [
      d.getHours().toString().padStart(2, '0'),
      d.getMinutes().toString().padStart(2, '0'),
      d.getSeconds().toString().padStart(2, '0'),
    ].join(':') + '.' + d.getMilliseconds().toString().padStart(3, '0');
  } catch {
    return iso;
  }
}

function hexPreview(hex: string, maxChars = 48): string {
  if (!hex) return '—';
  return hex.length > maxChars ? hex.slice(0, maxChars) + '...' : hex;
}

function isBarcodeEvent(event: TraceEvent): boolean {
  if (event.direction !== 'Receive') return false;
  if (event.protocol !== 'TCP1' && event.protocol !== 'TCP2') return false;
  if (!event.payloadText || event.payloadSize === 0) return false;
  const printable = event.payloadText.replace(/\./g, '').length;
  return printable >= 4 && printable / event.payloadSize >= 0.6;
}

interface LabConsoleTabProps {
  controllerId:     string;
  filterIp?:        string;
  controladora?:    Controladora;
  isServerRunning?: boolean;
}

function parseRelayNumber(relayStr: string): 1 | 2 | null {
  const m = relayStr.match(/\d+/);
  const n = m ? parseInt(m[0], 10) : 0;
  return n === 1 || n === 2 ? n : null;
}

export function LabConsoleTab({ controllerId, filterIp, controladora, isServerRunning = false }: LabConsoleTabProps) {
  const [allEvents,       setAllEvents]      = useState<TraceEvent[]>([]);
  const [labEnabled,      setLabEnabled]     = useState(false);
  const [paused,          setPaused]         = useState(false);
  const [totalCount,      setTotalCount]     = useState(0);
  const [maxEvents,       setMaxEvents]      = useState(500);
  const [filterProtocol,  setFilterProtocol] = useState<FilterProtocol>('All');
  const [filterDirection, setFilterDirection]= useState<FilterDirection>('All');
  const [expandedId,      setExpandedId]     = useState<number | null>(null);
  const [selectedId,      setSelectedId]     = useState<number | null>(null);
  const [error,           setError]          = useState<string | null>(null);

  const [relayLoading, setRelayLoading] = useState<string | null>(null);
  const [relayFeedback, setRelayFeedback] = useState<{ msg: string; ok: boolean } | null>(null);

  const pollRef = useRef<number | null>(null);

  // ── Polling de eventos ──────────────────────────────────────────────────────
  const fetchEvents = useCallback(async () => {
    if (paused) return;
    try {
      const result = await labService.getEvents(controllerId, {
        protocol:  filterProtocol  !== 'All' ? filterProtocol  : undefined,
        direction: filterDirection !== 'All' ? filterDirection : undefined,
        limit:     500,
      });
      setAllEvents(result.events);
      setLabEnabled(result.isEnabled);
      setTotalCount(result.totalCount);
      setMaxEvents(result.maxEvents);
    } catch {
      // silencia erros de polling
    }
  }, [paused, filterProtocol, filterDirection]);

  useEffect(() => {
    if (paused) {
      if (pollRef.current) clearInterval(pollRef.current);
      return;
    }
    fetchEvents();
    pollRef.current = window.setInterval(fetchEvents, POLL_INTERVAL_MS);
    return () => { if (pollRef.current) clearInterval(pollRef.current); };
  }, [paused, fetchEvents]);

  // ── Filtro client-side por IP da controladora ───────────────────────────────
  const events = filterIp
    ? allEvents.filter(e => e.endpoint.startsWith(filterIp))
    : allEvents;

  // ── Ações ───────────────────────────────────────────────────────────────────
  async function handleToggleLab() {
    try {
      if (labEnabled) {
        await labService.disable(controllerId);
        setLabEnabled(false);
      } else {
        await labService.enable(controllerId);
        setLabEnabled(true);
        fetchEvents();
      }
    } catch (e) {
      setError(e instanceof Error ? e.message : String(e));
    }
  }

  async function handleClear() {
    try {
      await labService.clearEvents(controllerId);
      setAllEvents([]);
      setTotalCount(0);
      setExpandedId(null);
      setSelectedId(null);
    } catch (e) {
      setError(e instanceof Error ? e.message : String(e));
    }
  }

  function handleSelectEvent(id: number) {
    setSelectedId(id);
    setExpandedId(prev => (prev === id ? null : id));
  }

  async function handleRelay(relay: 1 | 2, action: 'on' | 'off' | 'pulse') {
    const key = `${relay}-${action}`;
    setRelayLoading(key);
    setRelayFeedback(null);
    try {
      const tempo = controladora?.tempoRelay ?? 0;
      await labService.sendRelayCommand(controllerId, relay, action, tempo);
      setRelayFeedback({ msg: `Relé ${relay} — ${action === 'on' ? 'ligado' : action === 'off' ? 'desligado' : 'pulsado'}`, ok: true });
    } catch (e) {
      setRelayFeedback({ msg: e instanceof Error ? e.message : String(e), ok: false });
    } finally {
      setRelayLoading(null);
      setTimeout(() => setRelayFeedback(null), 3000);
    }
  }

  const relayAcessoNum  = controladora ? parseRelayNumber(controladora.relayAcesso) : null;
  const relayRetroNum   = controladora ? parseRelayNumber(controladora.relayRetroAcesso) : null;

  // ── Render ──────────────────────────────────────────────────────────────────
  return (
    <div style={s.container}>

      {/* Barra de controles */}
      <div style={s.controlBar}>
        <div style={{ display: 'flex', alignItems: 'center', gap: 10 }}>
          <span style={{ color: labEnabled ? '#86efac' : '#475569', fontSize: 11, fontWeight: 600 }}>
            {labEnabled ? '● Captura ativa' : '○ Captura inativa'}
          </span>
          <span style={{ color: '#475569', fontSize: 11 }}>
            {filterIp ? `${events.length} eventos desta controladora` : `${totalCount} / ${maxEvents} total`}
          </span>
        </div>

        <div style={{ display: 'flex', gap: 6 }}>
          <button style={s.btn} onClick={() => setPaused(p => !p)} disabled={!labEnabled}>
            {paused ? '▶ Retomar' : '⏸ Pausar'}
          </button>
          <button style={s.btn} onClick={handleClear} disabled={allEvents.length === 0}>
            🗑 Limpar
          </button>
        </div>
      </div>

      {error && (
        <div style={s.errorBanner}>
          ⚠ {error}
          <button style={s.btnClose} onClick={() => setError(null)}>✕</button>
        </div>
      )}

      {/* Painel de Relés */}
      {controladora && (
        <div style={s.relayPanel}>
          <div style={s.relayTitle}>Controle de Relés</div>
          <div style={s.relayGroups}>
            {([1, 2] as const).map(relay => {
              const isAcesso  = relayAcessoNum === relay;
              const isRetro   = relayRetroNum  === relay;
              const label     = isAcesso ? ' — Acesso' : isRetro ? ' — Retroacesso' : '';
              return (
                <div key={relay} style={s.relayGroup}>
                  <span style={s.relayGroupLabel}>
                    Relé {relay}{label}
                  </span>
                  <div style={{ display: 'flex', gap: 4 }}>
                    {(['on', 'off', 'pulse'] as const).map(act => {
                      const key  = `${relay}-${act}`;
                      const busy = relayLoading === key;
                      return (
                        <button
                          key={act}
                          style={{
                            ...s.relayBtn,
                            ...(act === 'on'    ? s.relayBtnOn    : {}),
                            ...(act === 'off'   ? s.relayBtnOff   : {}),
                            ...(act === 'pulse' ? s.relayBtnPulse : {}),
                            ...(!isServerRunning || busy ? s.relayBtnDisabled : {}),
                          }}
                          disabled={!isServerRunning || busy}
                          onClick={() => handleRelay(relay, act)}
                        >
                          {busy ? '...' : act === 'on' ? 'Ligar' : act === 'off' ? 'Desligar' : 'Pulsar'}
                        </button>
                      );
                    })}
                  </div>
                </div>
              );
            })}
          </div>
          {relayFeedback && (
            <div style={{ ...s.relayFeedback, color: relayFeedback.ok ? '#86efac' : '#fca5a5' }}>
              {relayFeedback.ok ? '✓' : '✗'} {relayFeedback.msg}
            </div>
          )}
          {!isServerRunning && (
            <div style={s.relayOffline}>Inicie o servidor para usar o controle de relés</div>
          )}
        </div>
      )}

      {/* Filtros */}
      <div style={s.filterBar}>
        <label style={s.filterLabel}>Canal:</label>
        {(['All', 'UDP', 'TCP1', 'TCP2', 'None'] as FilterProtocol[]).map(p => (
          <button
            key={p}
            style={{ ...s.filterBtn, ...(filterProtocol === p ? s.filterBtnActive : {}) }}
            onClick={() => setFilterProtocol(p)}
          >
            {p === 'All' ? 'Todos' : protocolDisplayName[p] ?? p}
          </button>
        ))}
        <div style={{ width: 1, height: 16, backgroundColor: '#1e293b', margin: '0 4px' }} />
        <label style={s.filterLabel}>Direção:</label>
        {(['All', 'Send', 'Receive', 'Internal'] as FilterDirection[]).map(d => (
          <button
            key={d}
            style={{ ...s.filterBtn, ...(filterDirection === d ? s.filterBtnActive : {}) }}
            onClick={() => setFilterDirection(d)}
          >
            {d === 'All' ? 'Todos' : d === 'Send' ? '↗ Enviado' : d === 'Receive' ? '↙ Recebido' : '● Sistema'}
          </button>
        ))}
      </div>

      {/* Timeline */}
      <div style={{ marginBottom: 10 }}>
        <ConnectionTimeline
          events={events}
          selectedEventId={selectedId}
          onSelectEvent={handleSelectEvent}
        />
      </div>

      {/* Lista de eventos */}
      {events.length === 0 ? (
        <div style={s.empty}>
          {labEnabled
            ? filterIp
              ? `Nenhum evento capturado para ${filterIp}. Execute uma operação nesta controladora.`
              : 'Aguardando eventos...'
            : 'Conecte a controladora para iniciar a captura de pacotes.'}
        </div>
      ) : (
        <div style={s.eventList}>
          {[...events].reverse().map(event => {
            const barcode = isBarcodeEvent(event);
            return (
              <div key={event.id} style={{
                ...s.eventRow,
                ...(event.id === selectedId ? s.eventRowSelected : {}),
                ...(barcode ? s.eventRowBarcode : {}),
                ...(!event.success ? s.eventRowError : {}),
              }}>
                <div style={s.eventSummary} onClick={() => handleSelectEvent(event.id)}>
                  <span style={{ color: '#475569', minWidth: 36, fontSize: 10 }}>#{event.id}</span>
                  <span style={{ color: '#475569', minWidth: 85, fontSize: 10 }}>
                    {formatTimestamp(event.timestamp)}
                  </span>
                  <span style={{ minWidth: 68, fontSize: 10, fontWeight: 600, color: directionColor[event.direction] ?? '#94a3b8' }}>
                    {directionLabel[event.direction]}
                  </span>
                  <span style={{
                    ...s.protocolBadge,
                    backgroundColor: (protocolColor[event.protocol] ?? '#64748b') + '22',
                    color: protocolColor[event.protocol] ?? '#64748b',
                  }}>
                    {protocolDisplayName[event.protocol] ?? event.protocol}
                  </span>
                  {barcode && <span style={s.barcodeBadge}>LEITURA</span>}
                  <span style={{ color: '#cbd5e1', flex: 1, fontSize: 11 }}>
                    {translateOperation(event.operation)}
                  </span>
                  {event.payloadSize > 0 && (
                    <span style={{ color: '#64748b', minWidth: 40, textAlign: 'right', fontSize: 10 }}>
                      {event.payloadSize}B{event.durationMs != null ? ` · ${event.durationMs.toFixed(1)}ms` : ''}
                    </span>
                  )}
                  {barcode && (
                    <span style={{ color: '#FACC15', flex: 2, fontSize: 11, fontFamily: 'monospace', fontWeight: 700 }}>
                      {event.payloadText.replace(/\./g, '').trim()}
                    </span>
                  )}
                  {!event.success && (
                    <span style={{ color: '#f87171', fontSize: 10 }}>✗ {event.errorMessage}</span>
                  )}
                  <span style={{ color: '#475569', fontSize: 10 }}>{expandedId === event.id ? '▲' : '▼'}</span>
                </div>

                {expandedId === event.id && (
                  <div style={s.eventDetail}>
                    <div style={{ display: 'flex', gap: 20, marginBottom: 8, fontSize: 10, color: '#94a3b8', flexWrap: 'wrap' }}>
                      <span><strong>Controladora:</strong> {event.endpoint || '—'}</span>
                      <span><strong>Horário:</strong> {formatTimestamp(event.timestamp)}</span>
                      {event.durationMs != null && <span><strong>Tempo de resposta:</strong> {event.durationMs.toFixed(2)}ms</span>}
                      {barcode && <span style={{ color: '#FACC15' }}><strong>Cartão lido:</strong> {event.payloadText.replace(/\./g, '').trim()}</span>}
                      {event.errorMessage && <span style={{ color: '#f87171' }}><strong>Erro:</strong> {event.errorMessage}</span>}
                    </div>
                    {event.payloadSize > 0 && (
                      <PacketViewer hex={event.payloadHex} text={event.payloadText} size={event.payloadSize} />
                    )}
                  </div>
                )}
              </div>
            );
          })}
        </div>
      )}
    </div>
  );
}

// =============================================================================
// Estilos
// =============================================================================

const s: Record<string, React.CSSProperties> = {
  container: {
    display: 'flex',
    flexDirection: 'column',
    gap: 0,
    height: '100%',
  },
  controlBar: {
    display: 'flex',
    justifyContent: 'space-between',
    alignItems: 'center',
    marginBottom: 8,
    flexWrap: 'wrap',
    gap: 8,
  },
  filterBar: {
    display: 'flex',
    gap: 5,
    alignItems: 'center',
    marginBottom: 8,
    flexWrap: 'wrap',
  },
  filterLabel: { color: '#64748b', fontSize: 11, marginRight: 2 },
  filterBtn: {
    backgroundColor: '#1e293b',
    color: '#94a3b8',
    border: '1px solid #334155',
    borderRadius: 4,
    padding: '2px 8px',
    cursor: 'pointer',
    fontSize: 10,
  },
  filterBtnActive: {
    backgroundColor: '#1d4ed8',
    color: '#eff6ff',
    border: '1px solid #3b82f6',
  },
  btn: {
    backgroundColor: '#1e293b',
    color: '#cbd5e1',
    border: '1px solid #334155',
    borderRadius: 6,
    padding: '4px 10px',
    cursor: 'pointer',
    fontSize: 11,
  },
  btnPrimary: { backgroundColor: '#1d4ed8', color: '#eff6ff', border: '1px solid #2563eb' },
  btnDanger:  { backgroundColor: '#7f1d1d', color: '#fecaca', border: '1px solid #991b1b' },
  btnClose: { background: 'none', border: 'none', color: '#fca5a5', cursor: 'pointer', marginLeft: 8, fontSize: 12 },
  errorBanner: {
    backgroundColor: '#450a0a', border: '1px solid #991b1b', borderRadius: 6,
    padding: '6px 12px', color: '#fca5a5', marginBottom: 8, fontSize: 12,
    display: 'flex', justifyContent: 'space-between', alignItems: 'center',
  },
  empty: { color: '#475569', textAlign: 'center', padding: '24px 0', fontSize: 12 },
  eventList: { display: 'flex', flexDirection: 'column', gap: 2, overflowY: 'auto' },
  eventRow: { backgroundColor: '#0F172A', border: '1px solid #1e293b', borderRadius: 4 },
  eventRowSelected: { border: '1px solid #3b82f6', backgroundColor: '#0f1d35' },
  eventRowError:    { border: '1px solid #7f1d1d', backgroundColor: '#1a0a0a' },
  eventRowBarcode:  { border: '1px solid #EAB308', backgroundColor: '#1c1a06' },
  eventSummary: {
    display: 'flex', gap: 8, alignItems: 'center',
    padding: '5px 8px', cursor: 'pointer', userSelect: 'none',
  },
  protocolBadge: {
    borderRadius: 3, padding: '1px 5px', fontSize: 9,
    fontWeight: 700, minWidth: 32, textAlign: 'center',
  },
  barcodeBadge: {
    borderRadius: 3, padding: '1px 5px', fontSize: 8, fontWeight: 700,
    backgroundColor: '#1c1a06', color: '#FACC15', border: '1px solid #EAB308',
  },
  eventDetail: { borderTop: '1px solid #1e293b', padding: '8px 10px', backgroundColor: '#070b14' },
  relayPanel: {
    backgroundColor: '#0f172a',
    border: '1px solid #1e293b',
    borderRadius: 6,
    padding: '8px 10px',
    marginBottom: 8,
    display: 'flex',
    flexDirection: 'column' as const,
    gap: 6,
  },
  relayTitle: { color: '#94a3b8', fontSize: 10, fontWeight: 700, textTransform: 'uppercase' as const, letterSpacing: '0.06em' },
  relayGroups: { display: 'flex', gap: 12, flexWrap: 'wrap' as const },
  relayGroup: { display: 'flex', alignItems: 'center', gap: 8 },
  relayGroupLabel: { color: '#64748b', fontSize: 10, minWidth: 90 },
  relayBtn: {
    borderRadius: 4,
    padding: '3px 8px',
    fontSize: 10,
    fontWeight: 600,
    cursor: 'pointer',
    border: '1px solid transparent',
    transition: 'opacity 0.15s',
  },
  relayBtnOn:       { backgroundColor: '#14532d', color: '#86efac', border: '1px solid #166534' },
  relayBtnOff:      { backgroundColor: '#450a0a', color: '#fca5a5', border: '1px solid #7f1d1d' },
  relayBtnPulse:    { backgroundColor: '#1e1b4b', color: '#a5b4fc', border: '1px solid #312e81' },
  relayBtnDisabled: { opacity: 0.35, cursor: 'not-allowed' },
  relayFeedback:    { fontSize: 10, fontFamily: 'monospace' },
  relayOffline:     { color: '#475569', fontSize: 10, fontStyle: 'italic' as const },
};
