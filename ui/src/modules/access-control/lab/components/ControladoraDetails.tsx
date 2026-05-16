import { useState, useRef, useEffect } from 'react';
import type { Controladora, ServerStatus, BoardStatusResult } from '../types';
import { LabConsoleTab } from './LabConsoleTab';
import { EventosTab } from './EventosTab';
import { XmlServidorTab } from './XmlServidorTab';
import { labService } from '../services/labService';

// =============================================================================
// ControladoraDetails — painel de detalhes da controladora selecionada
//
// Layout:
//   breadcrumb
//   header: título + badge status + actions ([Conectar] [Editar] [...→Excluir])
//   summary strip: IP | Leitora | Acesso | Tempo relay
//   tab bar: Visão Geral | Eventos | Integração XML | Logs | Diagnóstico
//   tab content (flex 1, scroll)
// =============================================================================

type TabId = 'overview' | 'eventos' | 'xml' | 'logs' | 'diagnostico';

interface ControladoraDetailsProps {
  controladora:  Controladora;
  isRunning:     boolean;
  serverStatus:  ServerStatus | null;
  serverLoading: boolean;
  onStart:       () => void;
  onStop:        () => void;
  onEdit:        () => void;
  onDelete:      () => void;
}

function formatUptime(isoStart: string): string {
  const diff = Date.now() - new Date(isoStart).getTime();
  const totalSec = Math.floor(diff / 1000);
  const h = Math.floor(totalSec / 3600).toString().padStart(2, '0');
  const m = Math.floor((totalSec % 3600) / 60).toString().padStart(2, '0');
  const sec = (totalSec % 60).toString().padStart(2, '0');
  return `${h}:${m}:${sec}`;
}

export function ControladoraDetails({
  controladora,
  isRunning,
  serverStatus,
  serverLoading,
  onStart,
  onStop,
  onEdit,
  onDelete,
}: ControladoraDetailsProps) {
  const [activeTab,          setActiveTab]          = useState<TabId>('overview');
  const [showDeleteModal,    setShowDeleteModal]    = useState(false);
  const [showMoreMenu,       setShowMoreMenu]       = useState(false);
  const [boardStatusResult,  setBoardStatusResult]  = useState<BoardStatusResult | null>(null);
  const [boardStatusLoading, setBoardStatusLoading] = useState(false);
  const [boardStatusError,   setBoardStatusError]   = useState<string | null>(null);
  const moreRef = useRef<HTMLDivElement>(null);

  const uptime = isRunning && serverStatus?.connectedAt
    ? formatUptime(serverStatus.connectedAt)
    : null;

  // Fecha dropdown 3-pontos ao clicar fora
  useEffect(() => {
    if (!showMoreMenu) return;
    function handleClick(e: MouseEvent) {
      if (moreRef.current && !moreRef.current.contains(e.target as Node)) {
        setShowMoreMenu(false);
      }
    }
    document.addEventListener('mousedown', handleClick);
    return () => document.removeEventListener('mousedown', handleClick);
  }, [showMoreMenu]);

  async function handleCheckBoardStatus() {
    setBoardStatusLoading(true);
    setBoardStatusError(null);
    try {
      const result = await labService.getBoardStatus(controladora.id);
      setBoardStatusResult(result);
    } catch (err) {
      setBoardStatusError(err instanceof Error ? err.message : 'Erro ao consultar placa');
    } finally {
      setBoardStatusLoading(false);
    }
  }

  const c = controladora;

  return (
    <div style={s.container}>

      {/* ── Modal de exclusão ── */}
      {showDeleteModal && (
        <div style={s.modalOverlay}>
          <div style={s.modal}>
            <div style={s.modalIcon}>🗑</div>
            <h3 style={s.modalTitle}>Excluir controladora?</h3>
            <p style={s.modalBody}>
              Tem certeza que deseja excluir <strong>{c.descricao}</strong>?
              Esta ação não pode ser desfeita.
            </p>
            <div style={s.modalActions}>
              <button style={s.modalBtnCancel} onClick={() => setShowDeleteModal(false)}>
                Cancelar
              </button>
              <button
                style={s.modalBtnConfirm}
                onClick={() => { setShowDeleteModal(false); onDelete(); }}
              >
                Excluir
              </button>
            </div>
          </div>
        </div>
      )}

      {/* ── Breadcrumb ── */}
      <div style={s.breadcrumb}>
        <span style={s.breadcrumbPart}>Controladoras</span>
        <span style={s.breadcrumbSep}>›</span>
        <span style={s.breadcrumbCurrent}>{c.descricao}</span>
      </div>

      {/* ── Header ── */}
      <div style={s.header}>
        <div style={s.headerLeft}>
          <div style={{ display: 'flex', alignItems: 'center', gap: 10 }}>
            <span style={{
              ...s.statusDot,
              backgroundColor: isRunning ? '#22c55e' : '#cbd5e1',
              boxShadow: isRunning ? '0 0 0 3px rgba(34,197,94,0.2)' : 'none',
              animation: isRunning ? 'pulse-green 1.8s ease-in-out infinite' : 'none',
            }} />
            <h2 style={s.title}>{c.descricao}</h2>
            <StatusBadge running={isRunning} loading={serverLoading} />
          </div>

          {isRunning && uptime && (
            <div style={s.uptimeRow}>
              <span style={{ color: '#16a34a', fontWeight: 600 }}>Conectada</span>
              <span style={s.dot} />
              <span>Uptime: <strong style={{ color: '#122033' }}>{uptime}</strong></span>
              {serverStatus?.keepAliveCount != null && (
                <>
                  <span style={s.dot} />
                  <span>Keep-alives: <strong style={{ color: '#122033' }}>{serverStatus.keepAliveCount}</strong></span>
                </>
              )}
            </div>
          )}
        </div>

        {/* Ações */}
        <div style={s.headerActions}>
          {/* Conectar / Desconectar */}
          {!isRunning ? (
            <button style={s.btnYellow} onClick={onStart} disabled={serverLoading}>
              {serverLoading ? '...' : '▶ Conectar'}
            </button>
          ) : (
            <button style={{ ...s.btnOutline, ...s.btnDangerOutline }} onClick={onStop} disabled={serverLoading}>
              {serverLoading ? '...' : '■ Desconectar'}
            </button>
          )}

          {/* Verificar placa */}
          <button
            style={{ ...s.btnOutline, ...((!isRunning || boardStatusLoading) ? s.btnDisabled : {}) }}
            onClick={() => { handleCheckBoardStatus(); setActiveTab('diagnostico'); }}
            disabled={!isRunning || boardStatusLoading}
            title={!isRunning ? 'Conecte a controladora para verificar o estado' : 'Verificar estado da placa'}
          >
            {boardStatusLoading ? '...' : '🔍 Verificar placa'}
          </button>

          {/* Editar */}
          <button
            style={{ ...s.btnOutline, ...(isRunning ? s.btnDisabled : {}) }}
            onClick={onEdit}
            disabled={isRunning}
            title={isRunning ? 'Pare o servidor antes de editar' : undefined}
          >
            Editar
          </button>

          {/* Menu 3 pontos */}
          <div ref={moreRef} style={{ position: 'relative' }}>
            <button
              style={s.btnOutline}
              onClick={() => setShowMoreMenu(v => !v)}
              title="Mais ações"
            >
              ⋯
            </button>
            {showMoreMenu && (
              <div style={s.dropdown}>
                <button
                  style={{
                    ...s.dropdownItem,
                    ...(isRunning ? s.dropdownItemDisabled : s.dropdownItemDanger),
                  }}
                  disabled={isRunning}
                  onClick={() => { setShowMoreMenu(false); setShowDeleteModal(true); }}
                  title={isRunning ? 'Pare o servidor antes de excluir' : undefined}
                >
                  🗑 Excluir controladora
                </button>
              </div>
            )}
          </div>
        </div>
      </div>

      {/* ── Summary strip ── */}
      <div style={s.summaryStrip}>
        <SummaryItem label="IP" value={c.ipAddress} mono />
        <div style={s.summarySep} />
        <SummaryItem label="Leitora" value={c.tipoLeitora} />
        <div style={s.summarySep} />
        <SummaryItem label="Acesso" value={c.tipoAcesso} />
        <div style={s.summarySep} />
        <SummaryItem label="Tempo relay" value={`${c.tempoRelay}s`} />
      </div>

      {/* ── Abas ── */}
      <div style={s.tabsWrapper}>
        <div style={s.tabBar}>
          {([
            { id: 'overview',    label: 'Visão Geral' },
            { id: 'eventos',     label: 'Eventos' },
            { id: 'xml',         label: 'Integração XML' },
            { id: 'logs',        label: 'Logs de Comunicação' },
            { id: 'diagnostico', label: 'Diagnóstico' },
          ] as { id: TabId; label: string }[]).map(tab => (
            <button
              key={tab.id}
              style={{ ...s.tab, ...(activeTab === tab.id ? s.tabActive : {}) }}
              onClick={() => setActiveTab(tab.id)}
            >
              {tab.label}
            </button>
          ))}
        </div>

        <div style={s.tabContent}>
          {activeTab === 'overview' && (
            <OverviewTab controladora={c} isRunning={isRunning} serverStatus={serverStatus} uptime={uptime} />
          )}
          {activeTab === 'eventos' && (
            <EventosTab
              controllerId={c.id}
              tipoAcesso={c.tipoAcesso}
              filterIp={c.ipAddress}
              isServerRunning={isRunning}
              controladora={c}
            />
          )}
          {activeTab === 'xml' && (
            <XmlServidorTab controllerId={c.id} isServerRunning={isRunning} />
          )}
          {activeTab === 'logs' && (
            <LabConsoleTab
              controllerId={c.id}
              filterIp={c.ipAddress}
              controladora={c}
              isServerRunning={isRunning}
            />
          )}
          {activeTab === 'diagnostico' && (
            <DiagnosticoTab
              isRunning={isRunning}
              loading={boardStatusLoading}
              error={boardStatusError}
              result={boardStatusResult}
              onVerify={handleCheckBoardStatus}
            />
          )}
        </div>
      </div>
    </div>
  );
}

// =============================================================================
// Aba Visão Geral — cards com informações da controladora
// =============================================================================

interface OverviewTabProps {
  controladora: Controladora;
  isRunning:    boolean;
  serverStatus: ServerStatus | null;
  uptime:       string | null;
}

function OverviewTab({ controladora: c, isRunning, serverStatus, uptime }: OverviewTabProps) {
  return (
    <div style={ov.grid}>

      <InfoCard title="Conexão">
        <InfoRow label="IP"         value={c.ipAddress}       mono />
        <InfoRow label="Porta UDP"  value={String(c.udpPort)} mono />
        <InfoRow label="Porta TCP1" value={String(c.tcp1Port)} mono />
        <InfoRow label="Porta TCP2" value={String(c.tcp2Port)} mono />
      </InfoCard>

      <InfoCard title="Operação">
        <InfoRow label="Tipo de Leitora" value={c.tipoLeitora} />
        <InfoRow label="Tipo de Acesso"  value={c.tipoAcesso} />
      </InfoCard>

      <InfoCard title="Relés">
        <InfoRow label="Relé de Acesso"      value={c.relayAcesso} />
        <InfoRow label="Relé de Retrocesso"  value={c.relayRetroAcesso} />
        <InfoRow label="Tempo de Relay"      value={`${c.tempoRelay}s`} />
      </InfoCard>

      <InfoCard title="Sessão">
        <InfoRow
          label="Status"
          value={isRunning ? 'Conectada' : 'Desconectada'}
          badge={isRunning ? 'success' : 'neutral'}
        />
        {uptime && isRunning && (
          <InfoRow label="Uptime" value={uptime} mono />
        )}
        {serverStatus?.keepAliveCount != null && isRunning && (
          <InfoRow label="Keep-alives" value={String(serverStatus.keepAliveCount)} />
        )}
        {serverStatus?.lastError && (
          <InfoRow label="Último erro" value={serverStatus.lastError} badge="danger" />
        )}
        {!isRunning && (
          <div style={{ padding: '8px 12px', fontSize: 11, color: '#94a3b8', fontStyle: 'italic' }}>
            Use "Conectar" para iniciar a sessão.
          </div>
        )}
      </InfoCard>

    </div>
  );
}

const ov: Record<string, React.CSSProperties> = {
  grid: {
    display: 'grid',
    gridTemplateColumns: 'repeat(auto-fill, minmax(240px, 1fr))',
    gap: 14,
    padding: 16,
  },
};

// =============================================================================
// Aba Diagnóstico — estado da placa SEC
// =============================================================================

interface DiagnosticoTabProps {
  isRunning: boolean;
  loading:   boolean;
  error:     string | null;
  result:    BoardStatusResult | null;
  onVerify:  () => void;
}

function DiagnosticoTab({ isRunning, loading, error, result, onVerify }: DiagnosticoTabProps) {
  return (
    <div style={dg.container}>
      <div style={dg.toolbar}>
        <div>
          <div style={dg.toolbarTitle}>Estado da Placa</div>
          <div style={dg.toolbarSub}>
            {result
              ? `Consultado às ${new Date(result.readAt).toLocaleTimeString('pt-BR')}`
              : 'Nenhuma consulta realizada nesta sessão.'}
          </div>
        </div>
        <button
          style={{ ...dg.verifyBtn, ...(!isRunning || loading ? dg.verifyBtnDisabled : {}) }}
          disabled={!isRunning || loading}
          onClick={onVerify}
          title={!isRunning ? 'Conecte a controladora para verificar' : 'Verificar estado atual da placa'}
        >
          {loading ? 'Verificando...' : '🔍 Verificar placa'}
        </button>
      </div>

      {!isRunning && (
        <div style={dg.notConnected}>
          Conecte a controladora para verificar o estado do hardware.
        </div>
      )}

      {error && (
        <div style={dg.errorBanner}>⚠ {error}</div>
      )}

      {result && (
        <div style={dg.body}>
          {!result.success && (
            <div style={dg.errorBanner}>
              <strong>Falha na consulta:</strong> {result.errorMessage ?? 'Erro desconhecido'}
            </div>
          )}

          <DiagSection title="Comunicação TCP">
            <DiagRow label="Canal de Leitura (TCP1)"  value={result.tcp1Connected} type="bool" />
            <DiagRow label="Canal de Eventos (TCP2)"  value={result.tcp2Connected} type="bool" />
          </DiagSection>

          <DiagSection title="Relés">
            <DiagRow label="Relé 1 — Ativo"      value={result.relay1On}    type="bool" />
            <DiagRow label="Relé 1 — Temporizado" value={result.relay1Timed} type="bool" />
            {result.relay1Timed && result.relay1RemainingTime != null && (
              <DiagRow label="Relé 1 — Tempo restante" value={`${result.relay1RemainingTime}s`} type="text" />
            )}
            <DiagRow label="Relé 2 — Ativo"      value={result.relay2On}    type="bool" />
            <DiagRow label="Relé 2 — Temporizado" value={result.relay2Timed} type="bool" />
            {result.relay2Timed && result.relay2RemainingTime != null && (
              <DiagRow label="Relé 2 — Tempo restante" value={`${result.relay2RemainingTime}s`} type="text" />
            )}
          </DiagSection>

          <DiagSection title="LEDs">
            <DiagRow label="LED 0" value={result.led0On} type="bool" />
            <DiagRow label="LED 1" value={result.led1On} type="bool" />
            <DiagRow label="LED 2" value={result.led2On} type="bool" />
            <DiagRow label="LED 3" value={result.led3On} type="bool" />
          </DiagSection>

          <DiagSection title="Entradas">
            {([
              { label: 'Entrada 1 (Rg6)',  val: result.button1Active },
              { label: 'Entrada 2 (Rb3)',  val: result.button2Active },
              { label: 'Entrada 3 (Rb2)',  val: result.button3Active },
              { label: 'Entrada 4 (Rb1)',  val: result.button4Active },
              { label: 'Entrada 5 (Rb0)',  val: result.button5Active },
              { label: 'Entrada 6 (Ser1)', val: result.button6Active },
            ] as { label: string; val: boolean | null }[]).map(({ label, val }) => (
              <DiagRow
                key={label}
                label={label}
                value={val === null ? 'N/D' : val}
                type={val === null ? 'text' : 'bool'}
              />
            ))}
          </DiagSection>

          <DiagSection title="Técnico">
            <DiagHexRow label="Comando TCP (enviado)"   hex={result.tcpRequestHex} />
            <DiagHexRow label="Resposta TCP (recebida)" hex={result.tcpResponseHex} />
            <DiagHexRow label="Comando I/O (enviado)"   hex={result.ioRequestHex} />
            <DiagHexRow label="Resposta I/O (recebida)" hex={result.ioResponseHex} />
          </DiagSection>
        </div>
      )}
    </div>
  );
}

function DiagSection({ title, children }: { title: string; children: React.ReactNode }) {
  return (
    <div style={dg.section}>
      <div style={dg.sectionTitle}>{title}</div>
      <div style={dg.sectionBody}>{children}</div>
    </div>
  );
}

function DiagRow({ label, value, type }: { label: string; value: boolean | string; type: 'bool' | 'text' }) {
  return (
    <div style={dg.row}>
      <span style={dg.rowLabel}>{label}</span>
      {type === 'bool' ? (
        <span style={{ ...dg.badge, ...(value ? dg.badgeOn : dg.badgeOff) }}>
          {value ? 'Ativo' : 'Inativo'}
        </span>
      ) : (
        <span style={dg.rowValue}>{String(value)}</span>
      )}
    </div>
  );
}

function DiagHexRow({ label, hex }: { label: string; hex: string }) {
  return (
    <div style={dg.hexRow}>
      <span style={dg.hexLabel}>{label}</span>
      <code style={dg.hexValue}>{hex || '—'}</code>
    </div>
  );
}

const dg: Record<string, React.CSSProperties> = {
  container: {
    display: 'flex',
    flexDirection: 'column',
    gap: 16,
    padding: 16,
  },
  toolbar: {
    display: 'flex',
    justifyContent: 'space-between',
    alignItems: 'flex-start',
    gap: 12,
    flexWrap: 'wrap' as const,
  },
  toolbarTitle: {
    fontSize: 14,
    fontWeight: 700,
    color: '#122033',
  },
  toolbarSub: {
    fontSize: 11,
    color: '#94a3b8',
    marginTop: 2,
  },
  verifyBtn: {
    backgroundColor: '#f6c400',
    color: '#122033',
    border: '1px solid #e6b800',
    borderRadius: 7,
    padding: '7px 16px',
    fontSize: 12,
    fontWeight: 700,
    cursor: 'pointer',
  },
  verifyBtnDisabled: {
    opacity: 0.4,
    cursor: 'not-allowed',
  },
  notConnected: {
    backgroundColor: '#f8fafc',
    border: '1px solid #e2e8f0',
    borderRadius: 8,
    padding: '14px 16px',
    fontSize: 12,
    color: '#667085',
    fontStyle: 'italic',
  },
  errorBanner: {
    backgroundColor: '#fef2f2',
    border: '1px solid #fca5a5',
    borderRadius: 7,
    padding: '10px 14px',
    fontSize: 12,
    color: '#dc2626',
  },
  body: {
    display: 'flex',
    flexDirection: 'column',
    gap: 14,
  },
  section: {
    display: 'flex',
    flexDirection: 'column',
    gap: 6,
  },
  sectionTitle: {
    fontSize: 10,
    fontWeight: 700,
    color: '#94a3b8',
    textTransform: 'uppercase' as const,
    letterSpacing: '0.07em',
  },
  sectionBody: {
    border: '1px solid #E2E8F0',
    borderRadius: 8,
    overflow: 'hidden',
  },
  row: {
    display: 'flex',
    justifyContent: 'space-between',
    alignItems: 'center',
    padding: '8px 12px',
    borderBottom: '1px solid #F1F5F9',
  },
  rowLabel: {
    fontSize: 12,
    color: '#475569',
    fontWeight: 500,
  },
  rowValue: {
    fontSize: 12,
    color: '#122033',
    fontWeight: 600,
    fontFamily: 'monospace',
  },
  badge: {
    fontSize: 10,
    fontWeight: 700,
    borderRadius: 4,
    padding: '2px 8px',
  },
  badgeOn: {
    backgroundColor: '#DCFCE7',
    color: '#15803d',
    border: '1px solid #86EFAC',
  },
  badgeOff: {
    backgroundColor: '#F1F5F9',
    color: '#64748b',
    border: '1px solid #CBD5E1',
  },
  hexRow: {
    display: 'flex',
    flexDirection: 'column',
    gap: 3,
    padding: '8px 12px',
    borderBottom: '1px solid #F1F5F9',
  },
  hexLabel: {
    fontSize: 10,
    color: '#94a3b8',
    fontWeight: 600,
    textTransform: 'uppercase' as const,
    letterSpacing: '0.04em',
  },
  hexValue: {
    fontSize: 11,
    color: '#334155',
    fontFamily: 'monospace',
    backgroundColor: '#F8FAFC',
    borderRadius: 4,
    padding: '3px 6px',
    wordBreak: 'break-all' as const,
  },
};

// =============================================================================
// Subcomponentes — StatusBadge, SummaryItem, InfoCard, InfoRow
// =============================================================================

function StatusBadge({ running, loading }: { running: boolean; loading: boolean }) {
  if (loading) {
    return <span style={{ ...sb.badge, ...sb.badgeLoading }}>Conectando...</span>;
  }
  return running
    ? <span style={{ ...sb.badge, ...sb.badgeOn }}>Conectada</span>
    : <span style={{ ...sb.badge, ...sb.badgeOff }}>Desconectada</span>;
}

const sb: Record<string, React.CSSProperties> = {
  badge: {
    display: 'inline-flex',
    alignItems: 'center',
    borderRadius: 20,
    padding: '2px 10px',
    fontSize: 11,
    fontWeight: 600,
    border: '1px solid transparent',
  },
  badgeOn: {
    backgroundColor: '#dcfce7',
    color: '#16a34a',
    borderColor: '#86efac',
  },
  badgeOff: {
    backgroundColor: '#f1f5f9',
    color: '#64748b',
    borderColor: '#e2e8f0',
  },
  badgeLoading: {
    backgroundColor: '#fef9c3',
    color: '#92400e',
    borderColor: '#fde68a',
  },
};

function SummaryItem({ label, value, mono }: { label: string; value: string; mono?: boolean }) {
  return (
    <div style={su.item}>
      <span style={su.label}>{label}</span>
      <span style={{ ...su.value, ...(mono ? su.mono : {}) }}>{value}</span>
    </div>
  );
}

const su: Record<string, React.CSSProperties> = {
  item: {
    display: 'flex',
    flexDirection: 'column',
    gap: 1,
  },
  label: {
    color: '#94a3b8',
    fontSize: 10,
    fontWeight: 600,
    textTransform: 'uppercase' as const,
    letterSpacing: '0.05em',
  },
  value: {
    color: '#334155',
    fontSize: 12,
    fontWeight: 600,
  },
  mono: {
    fontFamily: 'monospace',
    color: '#122033',
  },
};

function InfoCard({ title, children }: { title: string; children: React.ReactNode }) {
  return (
    <div style={ic.card}>
      <div style={ic.cardTitle}>{title}</div>
      <div style={ic.cardBody}>{children}</div>
    </div>
  );
}

const ic: Record<string, React.CSSProperties> = {
  card: {
    backgroundColor: '#ffffff',
    border: '1px solid #E2E8F0',
    borderRadius: 10,
    overflow: 'hidden',
    boxShadow: '0 1px 3px rgba(0,0,0,0.04)',
  },
  cardTitle: {
    padding: '10px 14px 8px',
    fontSize: 10,
    fontWeight: 700,
    color: '#94a3b8',
    textTransform: 'uppercase' as const,
    letterSpacing: '0.07em',
    borderBottom: '1px solid #f1f5f9',
    backgroundColor: '#fafbfc',
  },
  cardBody: {
    display: 'flex',
    flexDirection: 'column',
  },
};

function InfoRow({
  label,
  value,
  mono,
  badge,
}: {
  label: string;
  value: string;
  mono?:  boolean;
  badge?: 'success' | 'danger' | 'neutral';
}) {
  const badgeStyle =
    badge === 'success' ? { backgroundColor: '#dcfce7', color: '#16a34a', border: '1px solid #86efac' } :
    badge === 'danger'  ? { backgroundColor: '#fef2f2', color: '#dc2626', border: '1px solid #fca5a5' } :
    badge === 'neutral' ? { backgroundColor: '#f1f5f9', color: '#64748b', border: '1px solid #e2e8f0' } :
    null;

  return (
    <div style={ir.row}>
      <span style={ir.label}>{label}</span>
      {badgeStyle ? (
        <span style={{ ...ir.badge, ...badgeStyle }}>{value}</span>
      ) : (
        <span style={{ ...ir.value, ...(mono ? ir.mono : {}) }}>{value}</span>
      )}
    </div>
  );
}

const ir: Record<string, React.CSSProperties> = {
  row: {
    display: 'flex',
    justifyContent: 'space-between',
    alignItems: 'center',
    padding: '8px 14px',
    borderBottom: '1px solid #f8fafc',
    gap: 8,
  },
  label: {
    fontSize: 12,
    color: '#667085',
    fontWeight: 500,
    flexShrink: 0,
  },
  value: {
    fontSize: 12,
    color: '#122033',
    fontWeight: 600,
    textAlign: 'right' as const,
    overflow: 'hidden',
    textOverflow: 'ellipsis',
    whiteSpace: 'nowrap' as const,
  },
  mono: {
    fontFamily: 'monospace',
    fontSize: 11,
  },
  badge: {
    fontSize: 10,
    fontWeight: 700,
    borderRadius: 12,
    padding: '2px 8px',
    flexShrink: 0,
  },
};

// =============================================================================
// Estilos principais
// =============================================================================

const s: Record<string, React.CSSProperties> = {
  container: {
    display: 'flex',
    flexDirection: 'column',
    height: '100%',
    overflow: 'hidden',
    backgroundColor: '#f6f8fb',
  },
  // ── Modal exclusão ──
  modalOverlay: {
    position: 'fixed',
    inset: 0,
    backgroundColor: 'rgba(15,23,42,0.5)',
    display: 'flex',
    alignItems: 'center',
    justifyContent: 'center',
    zIndex: 1500,
  },
  modal: {
    backgroundColor: '#ffffff',
    border: '1px solid #E2E8F0',
    borderRadius: 12,
    padding: '28px 32px',
    maxWidth: 380,
    width: '90%',
    display: 'flex',
    flexDirection: 'column',
    alignItems: 'center',
    gap: 10,
    boxShadow: '0 16px 40px rgba(0,0,0,0.14)',
  },
  modalIcon: { fontSize: 32, marginBottom: 4 },
  modalTitle: { margin: 0, fontSize: 17, fontWeight: 700, color: '#122033' },
  modalBody: { margin: 0, fontSize: 13, color: '#64748b', textAlign: 'center' as const, lineHeight: 1.5 },
  modalActions: { display: 'flex', gap: 10, marginTop: 8 },
  modalBtnCancel: {
    padding: '7px 20px', borderRadius: 7, border: '1px solid #E2E8F0',
    backgroundColor: '#ffffff', color: '#374151', fontSize: 13, fontWeight: 500, cursor: 'pointer',
  },
  modalBtnConfirm: {
    padding: '7px 20px', borderRadius: 7, border: '1px solid #dc2626',
    backgroundColor: '#dc2626', color: '#ffffff', fontSize: 13, fontWeight: 600, cursor: 'pointer',
  },
  // ── Breadcrumb ──
  breadcrumb: {
    display: 'flex',
    alignItems: 'center',
    gap: 6,
    padding: '10px 18px 6px',
    flexShrink: 0,
  },
  breadcrumbPart: {
    fontSize: 12,
    color: '#94a3b8',
    fontWeight: 500,
  },
  breadcrumbSep: {
    fontSize: 12,
    color: '#cbd5e1',
  },
  breadcrumbCurrent: {
    fontSize: 12,
    color: '#475569',
    fontWeight: 600,
  },
  // ── Header ──
  header: {
    display: 'flex',
    justifyContent: 'space-between',
    alignItems: 'flex-start',
    padding: '6px 18px 12px',
    borderBottom: '1px solid #E2E8F0',
    flexWrap: 'wrap' as const,
    gap: 10,
    flexShrink: 0,
    backgroundColor: '#ffffff',
    boxShadow: '0 1px 3px rgba(0,0,0,0.05)',
  },
  headerLeft: {
    display: 'flex',
    flexDirection: 'column',
    gap: 4,
  },
  title: {
    margin: 0,
    fontSize: 18,
    fontWeight: 700,
    color: '#122033',
  },
  statusDot: {
    width: 10,
    height: 10,
    borderRadius: '50%',
    flexShrink: 0,
    transition: 'background-color 0.3s, box-shadow 0.3s',
  },
  uptimeRow: {
    display: 'flex',
    alignItems: 'center',
    gap: 6,
    fontSize: 11,
    color: '#667085',
    paddingLeft: 20,
  },
  dot: {
    display: 'inline-block',
    width: 3,
    height: 3,
    borderRadius: '50%',
    backgroundColor: '#cbd5e1',
  },
  headerActions: {
    display: 'flex',
    gap: 6,
    alignItems: 'center',
    flexWrap: 'wrap' as const,
  },
  // ── Botões de ação ──
  btnYellow: {
    backgroundColor: '#f6c400',
    color: '#122033',
    border: '1px solid #e6b800',
    borderRadius: 7,
    padding: '7px 16px',
    cursor: 'pointer',
    fontSize: 12,
    fontWeight: 700,
    transition: 'opacity 0.15s',
  },
  btnOutline: {
    backgroundColor: '#ffffff',
    color: '#374151',
    border: '1px solid #d9e1ec',
    borderRadius: 7,
    padding: '6px 14px',
    cursor: 'pointer',
    fontSize: 12,
    fontWeight: 500,
    transition: 'border-color 0.15s',
  },
  btnDangerOutline: {
    color: '#dc2626',
    borderColor: '#fca5a5',
  },
  btnDisabled: {
    opacity: 0.35,
    cursor: 'not-allowed',
  },
  // ── Dropdown 3-pontos ──
  dropdown: {
    position: 'absolute',
    right: 0,
    top: 'calc(100% + 4px)',
    backgroundColor: '#ffffff',
    border: '1px solid #E2E8F0',
    borderRadius: 8,
    boxShadow: '0 8px 24px rgba(0,0,0,0.12)',
    minWidth: 200,
    zIndex: 100,
    overflow: 'hidden',
  },
  dropdownItem: {
    display: 'block',
    width: '100%',
    padding: '10px 14px',
    fontSize: 13,
    fontWeight: 500,
    border: 'none',
    backgroundColor: 'transparent',
    textAlign: 'left' as const,
    cursor: 'pointer',
  },
  dropdownItemDanger: {
    color: '#dc2626',
  },
  dropdownItemDisabled: {
    color: '#cbd5e1',
    cursor: 'not-allowed',
  },
  // ── Summary strip ──
  summaryStrip: {
    display: 'flex',
    alignItems: 'center',
    gap: 0,
    padding: '10px 18px',
    backgroundColor: '#ffffff',
    borderBottom: '1px solid #E2E8F0',
    flexShrink: 0,
    flexWrap: 'wrap' as const,
    rowGap: 8,
  },
  summarySep: {
    width: 1,
    height: 28,
    backgroundColor: '#e2e8f0',
    margin: '0 16px',
    flexShrink: 0,
  },
  // ── Abas ──
  tabsWrapper: {
    display: 'flex',
    flexDirection: 'column',
    flex: 1,
    minHeight: 0,
    overflow: 'hidden',
  },
  tabBar: {
    display: 'flex',
    gap: 0,
    borderBottom: '1px solid #E2E8F0',
    flexShrink: 0,
    backgroundColor: '#ffffff',
    paddingLeft: 4,
  },
  tab: {
    padding: '10px 16px',
    fontSize: 12,
    fontWeight: 500,
    cursor: 'pointer',
    color: '#94a3b8',
    backgroundColor: 'transparent',
    border: 'none',
    borderBottom: '2px solid transparent',
    transition: 'color 0.15s, border-color 0.15s',
    whiteSpace: 'nowrap' as const,
  },
  tabActive: {
    color: '#122033',
    fontWeight: 700,
    borderBottom: '2px solid #f6c400',
  },
  tabContent: {
    flex: 1,
    overflow: 'auto',
    backgroundColor: '#f6f8fb',
  },
};
