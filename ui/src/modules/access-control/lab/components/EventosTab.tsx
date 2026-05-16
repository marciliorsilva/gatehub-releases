import { useState, useEffect, useRef, useCallback } from 'react';
import { labService } from '../services/labService';
import { extractNewComandaEvents } from '../services/eventParser';
import type { ComandaEvent, Controladora } from '../types';

// =============================================================================
// EventosTab — exibe eventos de negócio (comandas lidas) em tempo real
// =============================================================================

const POLL_INTERVAL_MS = 800;

function formatTime(iso: string): string {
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

function formatDate(iso: string): string {
  try {
    return new Date(iso).toLocaleDateString('pt-BR', {
      day: '2-digit', month: '2-digit', year: 'numeric',
    });
  } catch {
    return '';
  }
}

// Retorna true se o tipo de acesso requer validação de status (saída)
function isSaidaType(tipoAcesso: string): boolean {
  return tipoAcesso === 'Saída' || tipoAcesso === 'Entrada/Saída';
}

interface EventosTabProps {
  controllerId:    string;
  tipoAcesso:      string;
  filterIp?:       string;
  isServerRunning: boolean;
  controladora?:   Controladora;
}

function parseRelayNumber(relayStr: string): 1 | 2 | null {
  const m = relayStr.match(/\d+/);
  const n = m ? parseInt(m[0], 10) : 0;
  return n === 1 || n === 2 ? n : null;
}

export function EventosTab({ controllerId, tipoAcesso, filterIp, isServerRunning, controladora }: EventosTabProps) {
  const [comandas,        setComandas]        = useState<ComandaEvent[]>([]);
  const [paused,          setPaused]          = useState(false);
  const [lastSeen,        setLastSeen]        = useState<Date | null>(null);
  // Chaveado por ev.id (único por evento), não por ev.comanda
  // Evita que o estado de um evento contamine outros eventos da mesma comanda
  const [newlyRegistered, setNewlyRegistered] = useState<Set<string>>(new Set());
  const [blockedEventIds, setBlockedEventIds] = useState<Set<string>>(new Set());
  const [relaySentIds,    setRelaySentIds]    = useState<Set<string>>(new Set());
  const [serverBanner,    setServerBanner]    = useState(false);

  const seenIdsRef       = useRef<Set<number>>(new Set());
  const prevRunningRef   = useRef(false);
  const isInitializedRef = useRef(false);

  // Detecta quando servidor é iniciado — exibe banner informativo
  useEffect(() => {
    if (isServerRunning && !prevRunningRef.current) {
      setServerBanner(true);
      const t = setTimeout(() => setServerBanner(false), 6000);
      prevRunningRef.current = true;
      return () => clearTimeout(t);
    }
    if (!isServerRunning) {
      prevRunningRef.current = false;
      isInitializedRef.current = false;
      seenIdsRef.current = new Set();
      setComandas([]);
      setLastSeen(null);
      setNewlyRegistered(new Set());
      setBlockedEventIds(new Set());
      setRelaySentIds(new Set());
      setRelaySentIds(new Set());
      setServerBanner(false);
    }
  }, [isServerRunning]);

  // Reset ao trocar de controladora
  useEffect(() => {
    isInitializedRef.current = false;
    seenIdsRef.current = new Set();
    setComandas([]);
    setLastSeen(null);
    setNewlyRegistered(new Set());
    setBlockedEventIds(new Set());
  }, [filterIp]);

  // ── Polling ──────────────────────────────────────────────────────────────────
  const poll = useCallback(async () => {
    if (paused) return;
    try {
      const result = await labService.getEvents(controllerId, {
        direction: 'Receive',
        limit: 500,
      });

      const filtered = filterIp
        ? result.events.filter(e => e.endpoint.startsWith(filterIp))
        : result.events;

      const newEvents = extractNewComandaEvents(filtered, seenIdsRef.current);

      if (newEvents.length > 0) {
        if (!isInitializedRef.current) {
          isInitializedRef.current = true;
          setComandas(newEvents.slice().reverse());
          // Restaura status bloqueado a partir do accessStatus gravado no backend —
          // sem consulta ao banco, sem depender do status_atual atual da comanda.
          if (isSaidaType(tipoAcesso)) {
            const blocked = new Set(
              newEvents
                .filter(ev => ev.accessStatus != null && ev.accessStatus !== 'LIBERADA')
                .map(ev => ev.id)
            );
            if (blocked.size > 0) setBlockedEventIds(blocked);
          }
        } else {
          // Eventos genuinamente novos — processa
          setLastSeen(new Date());
          for (const ev of newEvents) {
            const num = parseInt(ev.comanda, 10);
            if (!isNaN(num)) {
              labService.autoRegisterComanda(num).then(res => {
                const status = res.statusAtual ?? 'LIBERADA';

                // Persiste no backend para que navegações futuras restaurem o status correto
                labService.setEventAccessStatus(controllerId, ev.traceEventId, status).catch(() => {});

                if (res.registered) {
                  setNewlyRegistered(prev => {
                    const next = new Set(prev);
                    next.add(ev.comanda);
                    return next;
                  });
                }
                if (isSaidaType(tipoAcesso) && status !== 'LIBERADA') {
                  setBlockedEventIds(prev => {
                    const next = new Set(prev);
                    next.add(ev.id);
                    return next;
                  });
                }

                // Auto-relay: pulsa o relé configurado quando a comanda é LIBERADA
                if (status === 'LIBERADA' && isServerRunning && controladora) {
                  const relayStr = isSaidaType(tipoAcesso)
                    ? controladora.relayRetroAcesso
                    : controladora.relayAcesso;
                  const relayNum = parseRelayNumber(relayStr);
                  if (relayNum !== null) {
                    labService.sendRelayCommand(
                      controllerId, relayNum, 'pulse', controladora.tempoRelay,
                    ).then(() => {
                      setRelaySentIds(prev => { const n = new Set(prev); n.add(ev.id); return n; });
                    }).catch(() => {});
                  }
                }
              }).catch(() => {});
            }
          }
          setComandas(prev => [...newEvents.reverse(), ...prev]);
        }
      } else if (!isInitializedRef.current) {
        isInitializedRef.current = true;
      }
    } catch {
      // silencia erros de polling
    }
  }, [paused, filterIp, tipoAcesso, isServerRunning, controladora]);

  useEffect(() => {
    poll();
    const id = window.setInterval(poll, POLL_INTERVAL_MS);
    return () => clearInterval(id);
  }, [poll]);

  // ── Helpers ──────────────────────────────────────────────────────────────────
  function handleClear() {
    // NÃO zera seenIdsRef — eventos já no buffer do backend continuam rastreados
    // como "vistos", impedindo que reapareçam no próximo poll
    setComandas([]);
    setLastSeen(null);
    setNewlyRegistered(new Set());
    setBlockedEventIds(new Set());
    setRelaySentIds(new Set());
  }

  // ── Render ───────────────────────────────────────────────────────────────────
  return (
    <div style={s.container}>

      {/* Banner: servidor recém-iniciado */}
      {serverBanner && (
        <div style={s.serverBanner}>
          <span style={{ fontSize: 13 }}>▶</span>
          <span>Servidor iniciado — aguardando leituras de comanda na catraca...</span>
        </div>
      )}

      {/* Barra superior */}
      <div style={s.toolbar}>
        <div style={{ display: 'flex', alignItems: 'center', gap: 10 }}>
          <span style={s.count}>
            {comandas.length} evento{comandas.length !== 1 ? 's' : ''}
          </span>
          {lastSeen && (
            <span style={s.lastSeen}>
              Última leitura: {formatTime(lastSeen.toISOString())}
            </span>
          )}
        </div>
        <div style={{ display: 'flex', gap: 6 }}>
          <button
            style={{ ...s.btn, ...(paused ? s.btnPrimary : {}) }}
            onClick={() => setPaused(p => !p)}
          >
            {paused ? '▶ Retomar' : '⏸ Pausar'}
          </button>
          <button
            style={s.btn}
            onClick={handleClear}
            disabled={comandas.length === 0}
          >
            Limpar
          </button>
        </div>
      </div>

      {/* Lista de eventos */}
      {comandas.length === 0 ? (
        <EmptyState filterIp={filterIp} />
      ) : (
        <div style={s.list}>
          {comandas.map((ev, idx) => (
            <EventItem
              key={ev.id}
              event={ev}
              isFirst={idx === 0}
              wasRegistered={newlyRegistered.has(ev.comanda)}
              isBlocked={blockedEventIds.has(ev.id)}
              relaySent={relaySentIds.has(ev.id)}
              tipoAcesso={tipoAcesso}
            />
          ))}
        </div>
      )}
    </div>
  );
}

// ── Item de evento ────────────────────────────────────────────────────────────

function EventItem({
  event, isFirst, wasRegistered, isBlocked, relaySent, tipoAcesso,
}: {
  event: ComandaEvent;
  isFirst: boolean;
  wasRegistered: boolean;
  isBlocked: boolean;
  relaySent: boolean;
  tipoAcesso: string;
}) {
  const showStatus = isSaidaType(tipoAcesso);

  return (
    <div style={{
      ...s.item,
      ...(isFirst && !isBlocked ? s.itemFirst : {}),
      ...(isBlocked ? s.itemBlocked : {}),
    }}>

      {/* Ícone */}
      <div style={{ ...s.iconWrap, ...(isBlocked ? s.iconWrapBlocked : s.iconWrapOk) }}>
        <span style={{ ...s.icon, color: isBlocked ? '#b91c1c' : '#16a34a' }}>
          {isBlocked ? '✕' : '✓'}
        </span>
      </div>

      {/* Conteúdo principal */}
      <div style={s.itemBody}>
        <div style={s.message}>
          Comanda{' '}
          <strong style={{ ...s.comandaNum, color: isBlocked ? '#b91c1c' : '#16a34a' }}>
            {event.comanda}
          </strong>
          {' '}
          {showStatus
            ? (isBlocked ? 'bloqueada — acesso de saída negado' : 'liberada com sucesso')
            : 'liberada com sucesso'}
        </div>
        <div style={s.meta}>
          <span style={s.time}>{formatTime(event.timestamp)}</span>
          <span style={s.metaDot} />
          <span style={s.metaDate}>{formatDate(event.timestamp)}</span>
          <span style={s.metaDot} />
          <span style={s.protocol}>{event.protocol}</span>
          <span style={s.metaDot} />
          <span style={s.endpoint}>{event.endpoint}</span>
          {wasRegistered && (
            <>
              <span style={s.metaDot} />
              <span style={s.dbBadge}>✦ Registrada no banco</span>
            </>
          )}
          {relaySent && (
            <>
              <span style={s.metaDot} />
              <span style={s.relayBadge}>↗ Catraca acionada</span>
            </>
          )}
        </div>
      </div>

      {/* Badge */}
      <span style={{ ...s.badge, ...(isBlocked ? s.badgeBlocked : s.badgeOk) }}>
        {isBlocked ? 'Bloqueada' : 'Liberada'}
      </span>
    </div>
  );
}

// ── Empty state ───────────────────────────────────────────────────────────────

function EmptyState({ filterIp }: { filterIp?: string }) {
  return (
    <div style={s.empty}>
      <div style={s.emptyIcon}>📋</div>
      <p style={s.emptyTitle}>Nenhum evento ainda</p>
      <p style={s.emptyHint}>
        {filterIp
          ? `Aguardando leituras de comanda em ${filterIp}...`
          : 'Aguardando leituras de comanda...'}
      </p>
      <p style={s.emptyHint}>
        Apresente uma comanda no leitor para que o evento apareça aqui.
      </p>
    </div>
  );
}

// =============================================================================
// Estilos — paleta clara (padrão da aplicação)
// =============================================================================

const s: Record<string, React.CSSProperties> = {
  container: {
    display: 'flex',
    flexDirection: 'column',
    height: '100%',
    gap: 0,
  },
  toolbar: {
    display: 'flex',
    justifyContent: 'space-between',
    alignItems: 'center',
    marginBottom: 12,
    flexWrap: 'wrap',
    gap: 8,
  },
  serverBanner: {
    display: 'flex',
    alignItems: 'center',
    gap: 8,
    padding: '7px 12px',
    marginBottom: 10,
    backgroundColor: '#f0fdf4',
    border: '1px solid #86efac',
    borderRadius: 6,
    color: '#15803d',
    fontSize: 11,
    fontWeight: 500,
    flexShrink: 0,
  },
  count: {
    color: '#64748b',
    fontSize: 12,
    fontWeight: 500,
  },
  lastSeen: {
    color: '#16a34a',
    fontSize: 11,
  },
  btn: {
    backgroundColor: '#ffffff',
    color: '#374151',
    border: '1px solid #d1d5db',
    borderRadius: 6,
    padding: '4px 10px',
    cursor: 'pointer',
    fontSize: 11,
    fontWeight: 500,
  },
  btnPrimary: {
    backgroundColor: '#2563eb',
    color: '#ffffff',
    border: '1px solid #2563eb',
  },
  list: {
    display: 'flex',
    flexDirection: 'column',
    gap: 6,
    overflowY: 'auto',
  },
  item: {
    display: 'flex',
    alignItems: 'flex-start',
    gap: 12,
    padding: '10px 14px',
    backgroundColor: '#f8fafc',
    border: '1px solid #e2e8f0',
    borderRadius: 7,
    transition: 'border-color 0.15s',
  },
  itemFirst: {
    borderColor: '#86efac',
    backgroundColor: '#f0fdf4',
  },
  itemBlocked: {
    borderColor: '#fca5a5',
    backgroundColor: '#fef2f2',
  },
  iconWrap: {
    display: 'flex',
    alignItems: 'center',
    justifyContent: 'center',
    width: 28,
    height: 28,
    borderRadius: '50%',
    flexShrink: 0,
    marginTop: 1,
  },
  iconWrapOk: {
    backgroundColor: '#dcfce7',
    border: '1px solid #86efac',
  },
  iconWrapBlocked: {
    backgroundColor: '#fee2e2',
    border: '1px solid #fca5a5',
  },
  icon: {
    fontSize: 13,
    fontWeight: 700,
  },
  itemBody: {
    flex: 1,
    display: 'flex',
    flexDirection: 'column',
    gap: 4,
  },
  message: {
    color: '#1e293b',
    fontSize: 13,
    fontWeight: 500,
    lineHeight: '1.4',
  },
  comandaNum: {
    fontSize: 15,
    fontFamily: 'monospace',
    letterSpacing: '0.05em',
  },
  meta: {
    display: 'flex',
    alignItems: 'center',
    gap: 5,
    flexWrap: 'wrap',
  },
  time: {
    color: '#94a3b8',
    fontSize: 11,
    fontFamily: 'monospace',
  },
  metaDate: {
    color: '#94a3b8',
    fontSize: 11,
  },
  metaDot: {
    width: 3,
    height: 3,
    borderRadius: '50%',
    backgroundColor: '#cbd5e1',
    display: 'inline-block',
    flexShrink: 0,
  },
  protocol: {
    color: '#7c3aed',
    fontSize: 10,
    fontWeight: 700,
    backgroundColor: '#ede9fe',
    padding: '1px 5px',
    borderRadius: 3,
  },
  endpoint: {
    color: '#94a3b8',
    fontSize: 10,
    fontFamily: 'monospace',
  },
  dbBadge: {
    color: '#1d4ed8',
    fontSize: 10,
    fontWeight: 600,
    backgroundColor: '#eff6ff',
    padding: '1px 6px',
    borderRadius: 3,
    border: '1px solid #93c5fd',
  },
  relayBadge: {
    color: '#15803d',
    fontSize: 10,
    fontWeight: 600,
    backgroundColor: '#f0fdf4',
    padding: '1px 6px',
    borderRadius: 3,
    border: '1px solid #86efac',
  },
  badge: {
    flexShrink: 0,
    borderRadius: 4,
    padding: '2px 8px',
    fontSize: 10,
    fontWeight: 700,
    alignSelf: 'center',
  },
  badgeOk: {
    backgroundColor: '#dcfce7',
    color: '#15803d',
    border: '1px solid #86efac',
  },
  badgeBlocked: {
    backgroundColor: '#fee2e2',
    color: '#b91c1c',
    border: '1px solid #fca5a5',
  },
  empty: {
    display: 'flex',
    flexDirection: 'column',
    alignItems: 'center',
    justifyContent: 'center',
    flex: 1,
    gap: 8,
    paddingTop: 40,
    textAlign: 'center',
  },
  emptyIcon: {
    fontSize: 32,
    opacity: 0.25,
    marginBottom: 4,
  },
  emptyTitle: {
    color: '#64748b',
    fontSize: 14,
    fontWeight: 600,
    margin: 0,
  },
  emptyHint: {
    color: '#94a3b8',
    fontSize: 12,
    margin: 0,
    maxWidth: 320,
    lineHeight: 1.5,
  },
};
