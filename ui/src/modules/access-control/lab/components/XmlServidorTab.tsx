import { useState, useEffect, useRef, useCallback } from 'react';
import { labService } from '../services/labService';
import type { XmlServerEvent } from '../types';

// =============================================================================
// XmlServidorTab — exibe eventos de XML processados pelo monitor de pasta
//
// Props:
//   isServerRunning — se false, exibe aviso de que o servidor (e monitor) está parado
//
// Fluxo:
//   1. Polling de XmlEventsResult a cada 2s
//   2. Exibe lista de eventos (mais recente no topo)
//   3. Badge verde = liberada / vermelho = bloqueada / amarelo = desconhecido / cinza = erro
// =============================================================================

const POLL_INTERVAL_MS = 2000;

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

interface XmlServidorTabProps {
  controllerId:    string;
  isServerRunning: boolean;
}

export function XmlServidorTab({ controllerId, isServerRunning }: XmlServidorTabProps) {
  const [events,        setEvents]        = useState<XmlServerEvent[]>([]);
  const [monitorActive, setMonitorActive] = useState(false);
  const [folderPath,    setFolderPath]    = useState<string | null>(null);
  const [paused,        setPaused]        = useState(false);
  const [lastPoll,      setLastPoll]      = useState<Date | null>(null);
  const [serverBanner,  setServerBanner]  = useState(false);
  const [dbUpdatedIds,  setDbUpdatedIds]  = useState<Set<number>>(new Set());

  const lastCountRef     = useRef(0);
  const prevRunningRef   = useRef(false);
  const isInitializedRef = useRef(false);

  // Banner quando servidor inicia
  useEffect(() => {
    if (isServerRunning && !prevRunningRef.current) {
      setServerBanner(true);
      const t = setTimeout(() => setServerBanner(false), 6000);
      prevRunningRef.current = true;
      return () => clearTimeout(t);
    }
    if (!isServerRunning) {
      prevRunningRef.current = false;
    }
  }, [isServerRunning]);

  // ── Polling ──────────────────────────────────────────────────────────────────
  const poll = useCallback(async () => {
    if (paused || !isServerRunning) return;
    try {
      const result = await labService.getXmlEvents(controllerId);
      setMonitorActive(result.monitorActive);
      setFolderPath(result.folderPath);

      // Detecta eventos novos e atualiza status da comanda no banco
      const prevCount = lastCountRef.current;
      if (result.events.length > prevCount) {
        const newEvents = result.events.slice(prevCount);
        if (isInitializedRef.current) {
          // Eventos genuinamente novos — atualiza banco
          for (const ev of newEvents) {
            if (ev.success && ev.comandaId) {
              const num = parseInt(ev.comandaId, 10);
              const dbStatus = ev.eventoText === 'liberada' ? 'LIBERADA' : ev.eventoText === 'bloqueada' ? 'BLOQUEADA' : null;
              if (!isNaN(num) && dbStatus) {
                labService.updateXmlComandaStatus(num, dbStatus).then(res => {
                  if (res.updated) {
                    setDbUpdatedIds(prev => {
                      const next = new Set(prev);
                      next.add(ev.id);
                      return next;
                    });
                  }
                }).catch(() => {});
              }
            }
          }
        }
      }

      if (!isInitializedRef.current) isInitializedRef.current = true;

      setEvents(result.events);
      setLastPoll(new Date());
      lastCountRef.current = result.events.length;
    } catch {
      // silencia erros de polling
    }
  }, [paused, isServerRunning]);

  useEffect(() => {
    poll();
    const id = window.setInterval(poll, POLL_INTERVAL_MS);
    return () => clearInterval(id);
  }, [poll]);

  // Reset ao parar o servidor
  useEffect(() => {
    if (!isServerRunning) {
      isInitializedRef.current = false;
      lastCountRef.current = 0;
      setEvents([]);
      setMonitorActive(false);
      setFolderPath(null);
      setLastPoll(null);
      setDbUpdatedIds(new Set());
    }
  }, [isServerRunning]);

  // ── Helpers ──────────────────────────────────────────────────────────────────
  async function handleClear() {
    try {
      await labService.clearXmlEvents(controllerId);
      setEvents([]);
      setDbUpdatedIds(new Set());
      lastCountRef.current = 0;
    } catch {
      // silencia
    }
  }

  // ── Render ───────────────────────────────────────────────────────────────────

  if (!isServerRunning) {
    return (
      <div style={s.empty}>
        <div style={s.emptyIcon}>🗄</div>
        <p style={s.emptyTitle}>Servidor parado</p>
        <p style={s.emptyHint}>
          Inicie o servidor da controladora para ativar o monitor de XML.
        </p>
      </div>
    );
  }

  return (
    <div style={s.container}>

      {/* Banner: servidor recém-iniciado */}
      {serverBanner && (
        <div style={s.serverBanner}>
          <span style={{ fontSize: 13 }}>▶</span>
          <span>Servidor iniciado — monitorando XMLs da pasta configurada...</span>
        </div>
      )}

      {/* ── Barra superior ── */}
      <div style={s.toolbar}>
        <div style={{ display: 'flex', flexDirection: 'column', gap: 3 }}>
          <div style={{ display: 'flex', alignItems: 'center', gap: 10 }}>
            {/* Indicador de status do monitor */}
            <span style={{
              ...s.monitorDot,
              backgroundColor: monitorActive ? '#22c55e' : '#374151',
              animation: monitorActive ? 'pulse-green 1.8s ease-in-out infinite' : 'none',
            }} />
            <span style={s.monitorLabel}>
              {monitorActive ? 'Monitor ativo' : 'Monitor inativo'}
            </span>
            <span style={s.count}>
              {events.length} evento{events.length !== 1 ? 's' : ''}
            </span>
          </div>
          {folderPath && (
            <span style={s.folderPath} title={folderPath}>
              {folderPath}
            </span>
          )}
          {lastPoll && (
            <span style={s.lastPoll}>
              Última verificação: {formatTime(lastPoll.toISOString())}
            </span>
          )}
        </div>

        <div style={{ display: 'flex', gap: 6, alignSelf: 'flex-start' }}>
          <button
            style={{ ...s.btn, ...(paused ? s.btnPrimary : {}) }}
            onClick={() => setPaused(p => !p)}
          >
            {paused ? '▶ Retomar' : '⏸ Pausar'}
          </button>
          <button
            style={s.btn}
            onClick={handleClear}
            disabled={events.length === 0}
          >
            🗑 Limpar
          </button>
        </div>
      </div>

      {/* ── Aviso se monitor inativo mas servidor ativo ── */}
      {!monitorActive && (
        <div style={s.warningBanner}>
          <span>⚠</span>
          <span>
            Monitor XML inativo — pasta XML não configurada ou inacessível.
            Configure em <strong>Configurações → Pasta XML</strong>.
          </span>
        </div>
      )}

      {/* ── Lista de eventos ── */}
      {events.length === 0 ? (
        <EmptyState monitorActive={monitorActive} folderPath={folderPath} />
      ) : (
        <div style={s.list}>
          {events.map((ev, idx) => (
            <XmlEventItem key={ev.id} event={ev} isFirst={idx === 0} dbUpdated={dbUpdatedIds.has(ev.id)} />
          ))}
        </div>
      )}
    </div>
  );
}

// ── Item de evento ────────────────────────────────────────────────────────────

function XmlEventItem({ event, isFirst, dbUpdated }: { event: XmlServerEvent; isFirst: boolean; dbUpdated: boolean }) {
  const badgeStyle = getBadgeStyle(event.eventoText);
  const iconStyle  = getIconStyle(event.eventoText);

  return (
    <div style={{ ...s.item, ...(isFirst ? s.itemFirst : {}), ...(!event.success ? s.itemError : {}) }}>

      {/* Ícone */}
      <div style={{ ...s.iconWrap, ...iconStyle.wrap }}>
        <span style={{ ...s.icon, ...iconStyle.icon }}>{event.success ? '✓' : '✕'}</span>
      </div>

      {/* Conteúdo */}
      <div style={s.itemBody}>
        <div style={s.message}>
          {event.success ? (
            event.eventoText === 'ignorado' ? (
              <span style={{ color: '#94a3b8' }}>
                XML interno — comanda{' '}
                <strong style={{ ...s.comandaNum, color: '#94a3b8' }}>{event.comandaId}</strong>
                {' '}ignorada (sem reprocessamento)
              </span>
            ) : (
              <>
                Comanda{' '}
                <strong style={s.comandaNum}>{event.comandaId}</strong>
                {' '}{event.eventoText}
              </>
            )
          ) : (
            <span style={{ color: '#f87171' }}>{event.message}</span>
          )}
        </div>
        <div style={s.meta}>
          <span style={s.time}>{formatTime(event.timestamp)}</span>
          <span style={s.metaDot} />
          <span style={s.metaDate}>{formatDate(event.timestamp)}</span>
          <span style={s.metaDot} />
          <span style={s.fileName} title={event.fileName}>{event.fileName}</span>
          {dbUpdated && (
            <>
              <span style={s.metaDot} />
              <span style={s.dbBadge}>✦ Status atualizado no banco</span>
            </>
          )}
          {event.errorMessage && (
            <>
              <span style={s.metaDot} />
              <span style={{ color: '#f87171', fontSize: 10 }}>{event.errorMessage}</span>
            </>
          )}
        </div>
      </div>

      {/* Badge */}
      <span style={{ ...s.badge, ...badgeStyle }}>{event.eventoText}</span>
    </div>
  );
}

// ── Empty state ───────────────────────────────────────────────────────────────

function EmptyState({ monitorActive, folderPath }: { monitorActive: boolean; folderPath: string | null }) {
  return (
    <div style={s.empty}>
      <div style={s.emptyIcon}>🗄</div>
      <p style={s.emptyTitle}>Nenhum evento ainda</p>
      <p style={s.emptyHint}>
        {monitorActive && folderPath
          ? `Aguardando XMLs em ${folderPath}...`
          : 'Aguardando XMLs do sistema de caixa...'}
      </p>
      <p style={s.emptyHint}>
        Quando o caixa gerar um XML de comanda, ele aparecerá aqui.
      </p>
    </div>
  );
}

// ── Helpers de estilo por tipo de evento ──────────────────────────────────────

function getBadgeStyle(eventoText: string): React.CSSProperties {
  switch (eventoText) {
    case 'liberada':     return { backgroundColor: '#dcfce7', color: '#15803d', border: '1px solid #86efac' };
    case 'bloqueada':    return { backgroundColor: '#fee2e2', color: '#b91c1c', border: '1px solid #fca5a5' };
    case 'desconhecido': return { backgroundColor: '#fffbeb', color: '#92400e', border: '1px solid #fcd34d' };
    default:             return { backgroundColor: '#f1f5f9', color: '#64748b', border: '1px solid #d1d5db' };
  }
}

function getIconStyle(eventoText: string): { wrap: React.CSSProperties; icon: React.CSSProperties } {
  switch (eventoText) {
    case 'liberada':  return {
      wrap: { backgroundColor: '#dcfce7', border: '1px solid #86efac' },
      icon: { color: '#16a34a' },
    };
    case 'bloqueada': return {
      wrap: { backgroundColor: '#fee2e2', border: '1px solid #fca5a5' },
      icon: { color: '#b91c1c' },
    };
    default: return {
      wrap: { backgroundColor: '#f1f5f9', border: '1px solid #d1d5db' },
      icon: { color: '#64748b' },
    };
  }
}

// =============================================================================
// Estilos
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
    alignItems: 'flex-start',
    marginBottom: 10,
    flexWrap: 'wrap',
    gap: 8,
  },
  monitorDot: {
    width: 8,
    height: 8,
    borderRadius: '50%',
    flexShrink: 0,
    transition: 'background-color 0.3s',
    display: 'inline-block',
  },
  monitorLabel: {
    color: '#374151',
    fontSize: 11,
    fontWeight: 500,
  },
  count: {
    color: '#64748b',
    fontSize: 11,
  },
  folderPath: {
    color: '#94a3b8',
    fontSize: 10,
    fontFamily: 'monospace',
    overflow: 'hidden',
    textOverflow: 'ellipsis',
    whiteSpace: 'nowrap' as const,
    maxWidth: 320,
    paddingLeft: 18,
  },
  lastPoll: {
    color: '#94a3b8',
    fontSize: 10,
    paddingLeft: 18,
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
  warningBanner: {
    display: 'flex',
    alignItems: 'center',
    gap: 8,
    padding: '7px 12px',
    backgroundColor: '#fffbeb',
    border: '1px solid #fcd34d',
    borderRadius: 6,
    color: '#92400e',
    fontSize: 12,
    marginBottom: 10,
    flexShrink: 0,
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
  itemError: {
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
    color: '#16a34a',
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
  fileName: {
    color: '#94a3b8',
    fontSize: 10,
    fontFamily: 'monospace',
    maxWidth: 200,
    overflow: 'hidden',
    textOverflow: 'ellipsis',
    whiteSpace: 'nowrap' as const,
  },
  badge: {
    flexShrink: 0,
    borderRadius: 4,
    padding: '2px 8px',
    fontSize: 10,
    fontWeight: 700,
    alignSelf: 'center',
    textTransform: 'capitalize' as const,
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
