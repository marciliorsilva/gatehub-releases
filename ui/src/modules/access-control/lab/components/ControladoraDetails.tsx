import { useState } from 'react';
import type { Controladora, ServerStatus, BoardStatusResult } from '../types';
import { LabConsoleTab } from './LabConsoleTab';
import { EventosTab } from './EventosTab';
import { XmlServidorTab } from './XmlServidorTab';
import { BoardStatusModal } from './BoardStatusModal';
import { useAuth } from '../../../../app/contexts/AuthContext';
import { labService } from '../services/labService';

type TabId = 'eventos' | 'xml' | 'logs';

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
  const s2 = (totalSec % 60).toString().padStart(2, '0');
  return `${h}:${m}:${s2}`;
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
  const { user } = useAuth();
  const canViewLogs = user?.role === 'ADMIN_MASTER';
  const [activeTab,         setActiveTab]         = useState<TabId>('eventos');
  const [showDeleteModal,   setShowDeleteModal]   = useState(false);
  const [boardStatusResult, setBoardStatusResult] = useState<BoardStatusResult | null>(null);
  const [boardStatusLoading, setBoardStatusLoading] = useState(false);
  const [boardStatusError,  setBoardStatusError]  = useState<string | null>(null);

  const handleCheckBoardStatus = async () => {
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
  };

  const uptime = isRunning && serverStatus?.connectedAt
    ? formatUptime(serverStatus.connectedAt)
    : null;

  return (
    <div style={s.container}>

      {/* ── Modal de estado da placa ── */}
      {boardStatusResult && (
        <BoardStatusModal
          result={boardStatusResult}
          onClose={() => setBoardStatusResult(null)}
        />
      )}

      {/* ── Modal de confirmação de exclusão ── */}
      {showDeleteModal && (
        <div style={s.modalOverlay}>
          <div style={s.modal}>
            <div style={s.modalIcon}>🗑</div>
            <h3 style={s.modalTitle}>Excluir controladora?</h3>
            <p style={s.modalBody}>
              Tem certeza que deseja excluir <strong>{controladora.descricao}</strong>?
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

      {/* ── Header ── */}
      <div style={s.header}>
        <div style={s.headerLeft}>
          <div style={{ display: 'flex', alignItems: 'center', gap: 10 }}>
            <span style={{
              ...s.statusDot,
              backgroundColor: isRunning ? '#22c55e' : '#94a3b8',
              boxShadow: isRunning
                ? '0 0 0 3px #DCFCE7'
                : '0 0 0 3px #F1F5F9',
              animation: isRunning ? 'pulse-green 1.8s ease-in-out infinite' : 'none',
            }} />
            <h2 style={s.title}>{controladora.descricao}</h2>
          </div>
          {isRunning && uptime && (
            <div style={s.uptimeRow}>
              <span style={{ color: '#16a34a', fontWeight: 600 }}>Conectado</span>
              <span style={s.dot} />
              <span>Uptime: <strong style={{ color: '#1e293b' }}>{uptime}</strong></span>
              {serverStatus?.keepAliveCount != null && (
                <>
                  <span style={s.dot} />
                  <span>Keep-alives: <strong style={{ color: '#1e293b' }}>{serverStatus.keepAliveCount}</strong></span>
                </>
              )}
            </div>
          )}
        </div>

        <div style={s.headerActions}>
          {!isRunning ? (
            <button
              style={{ ...s.btn, ...s.btnGreen }}
              onClick={onStart}
              disabled={serverLoading}
            >
              {serverLoading ? '...' : '▶ Conectar'}
            </button>
          ) : (
            <button
              style={{ ...s.btn, ...s.btnDanger }}
              onClick={onStop}
              disabled={serverLoading}
            >
              {serverLoading ? '...' : '■ Desconectar'}
            </button>
          )}
          <button
            style={{ ...s.btn, ...s.btnGhost, ...(!isRunning ? s.btnDisabled : {}), ...(boardStatusLoading ? s.btnDisabled : {}) }}
            onClick={handleCheckBoardStatus}
            disabled={!isRunning || boardStatusLoading}
            title={!isRunning ? 'Conecte a controladora para verificar o estado' : 'Verificar estado da placa'}
          >
            {boardStatusLoading ? '...' : '🔍 Verificar placa'}
          </button>
          {boardStatusError && (
            <span style={s.boardStatusError}>{boardStatusError}</span>
          )}
          <button
            style={{ ...s.btn, ...s.btnGhost, ...(isRunning ? s.btnDisabled : {}) }}
            onClick={onEdit}
            disabled={isRunning}
            title={isRunning ? 'Pare o servidor antes de editar' : undefined}
          >
            Editar
          </button>
          <button
            style={{ ...s.btn, ...s.btnDangerGhost, ...(isRunning ? s.btnDisabled : {}) }}
            onClick={() => setShowDeleteModal(true)}
            disabled={isRunning}
            title={isRunning ? 'Pare o servidor antes de excluir' : undefined}
          >
            Excluir
          </button>
        </div>
      </div>

      {/* ── Grade de informações ── */}
      <div style={s.infoGrid}>
        <InfoField label="IP"               value={controladora.ipAddress} mono />
        <InfoField label="Porta UDP"        value={String(controladora.udpPort)} mono />
        <InfoField label="Porta TCP1"       value={String(controladora.tcp1Port)} mono />
        <InfoField label="Porta TCP2"       value={String(controladora.tcp2Port)} mono />
        <InfoField label="Tipo de Leitora"  value={controladora.tipoLeitora} />
        <InfoField label="Tipo de Acesso"   value={controladora.tipoAcesso} />
        <InfoField label="Relay de Acesso"  value={controladora.relayAcesso} />
        <InfoField label="Relay Retroacesso" value={controladora.relayRetroAcesso} />
        <InfoField label="Tempo de Relay"   value={`${controladora.tempoRelay}s`} />
      </div>

      {/* ── Abas ── */}
      <div style={s.tabsWrapper}>
        <div style={s.tabBar}>
          {([
            { id: 'eventos', label: 'Eventos' },
            { id: 'xml',     label: 'Integração XML' },
            ...(canViewLogs ? [{ id: 'logs' as TabId, label: 'Logs de Comunicação' }] : []),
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
          {activeTab === 'eventos' && (
            <EventosTab
              controllerId={controladora.id}
              tipoAcesso={controladora.tipoAcesso}
              filterIp={controladora.ipAddress}
              isServerRunning={isRunning}
              controladora={controladora}
            />
          )}
          {activeTab === 'xml' && (
            <XmlServidorTab controllerId={controladora.id} isServerRunning={isRunning} />
          )}
          {activeTab === 'logs' && (
            <LabConsoleTab
              controllerId={controladora.id}
              filterIp={controladora.ipAddress}
              controladora={controladora}
              isServerRunning={isRunning}
            />
          )}
        </div>
      </div>
    </div>
  );
}

// ── Componente auxiliar: campo de info ──────────────────────────────────────

function InfoField({ label, value, mono }: { label: string; value: string; mono?: boolean }) {
  return (
    <div style={sf.field}>
      <span style={sf.label}>{label}</span>
      <span style={{ ...sf.value, ...(mono ? sf.mono : {}) }}>{value}</span>
    </div>
  );
}

const sf: Record<string, React.CSSProperties> = {
  field: {
    display: 'flex',
    flexDirection: 'column',
    gap: 2,
    padding: '7px 10px',
    backgroundColor: '#ffffff',
    borderRadius: 6,
    border: '1px solid #E2E8F0',
    minWidth: 90,
    flex: '1 1 90px',
    boxShadow: '0 1px 2px rgba(0,0,0,0.04)',
  },
  label: {
    color: '#94a3b8',
    fontSize: 10,
    textTransform: 'uppercase' as const,
    letterSpacing: '0.05em',
    fontWeight: 600,
  },
  value: {
    color: '#1e293b',
    fontSize: 13,
    fontWeight: 600,
  },
  mono: {
    fontFamily: 'monospace',
    color: '#0f172a',
    fontWeight: 700,
  },
};

// =============================================================================
// Estilos — paleta clara (padrão da aplicação)
// =============================================================================

const s: Record<string, React.CSSProperties> = {
  container: {
    display: 'flex',
    flexDirection: 'column',
    height: '100%',
    gap: 0,
    overflow: 'hidden',
    backgroundColor: '#F1F5F9',
  },
  // ── Modal ──
  modalOverlay: {
    position: 'fixed',
    inset: 0,
    backgroundColor: 'rgba(15,23,42,0.5)',
    display: 'flex',
    alignItems: 'center',
    justifyContent: 'center',
    zIndex: 1000,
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
  modalIcon: {
    fontSize: 32,
    marginBottom: 4,
  },
  modalTitle: {
    margin: 0,
    fontSize: 17,
    fontWeight: 700,
    color: '#1e293b',
  },
  modalBody: {
    margin: 0,
    fontSize: 13,
    color: '#64748b',
    textAlign: 'center' as const,
    lineHeight: 1.5,
  },
  modalActions: {
    display: 'flex',
    gap: 10,
    marginTop: 8,
  },
  modalBtnCancel: {
    padding: '7px 20px',
    borderRadius: 7,
    border: '1px solid #E2E8F0',
    backgroundColor: '#ffffff',
    color: '#374151',
    fontSize: 13,
    fontWeight: 500,
    cursor: 'pointer',
  },
  modalBtnConfirm: {
    padding: '7px 20px',
    borderRadius: 7,
    border: '1px solid #dc2626',
    backgroundColor: '#dc2626',
    color: '#ffffff',
    fontSize: 13,
    fontWeight: 600,
    cursor: 'pointer',
  },
  // ── Header ──
  header: {
    display: 'flex',
    justifyContent: 'space-between',
    alignItems: 'flex-start',
    padding: '14px 16px 12px',
    borderBottom: '1px solid #E2E8F0',
    flexWrap: 'wrap',
    gap: 10,
    flexShrink: 0,
    backgroundColor: '#ffffff',
    boxShadow: '0 1px 4px rgba(0,0,0,0.06)',
  },
  headerLeft: {
    display: 'flex',
    flexDirection: 'column',
    gap: 4,
  },
  title: {
    margin: 0,
    fontSize: 17,
    fontWeight: 700,
    color: '#1e293b',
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
    color: '#64748b',
    paddingLeft: 20,
  },
  dot: {
    width: 3,
    height: 3,
    borderRadius: '50%',
    backgroundColor: '#cbd5e1',
    display: 'inline-block',
  },
  headerActions: {
    display: 'flex',
    gap: 6,
    alignItems: 'center',
    flexWrap: 'wrap',
  },
  btn: {
    borderRadius: 6,
    padding: '6px 14px',
    cursor: 'pointer',
    fontSize: 12,
    fontWeight: 600,
    border: '1px solid transparent',
    transition: 'opacity 0.15s',
  },
  // Amarelo estratégico — Iniciar Servidor é a ação principal
  btnGreen: {
    backgroundColor: '#FACC15',
    color: '#1E293B',
    border: '1px solid #EAB308',
    fontWeight: 700,
  },
  btnDanger: {
    backgroundColor: '#dc2626',
    color: '#ffffff',
    border: '1px solid #b91c1c',
  },
  btnDangerGhost: {
    backgroundColor: 'transparent',
    color: '#dc2626',
    border: '1px solid #fca5a5',
  },
  btnGhost: {
    backgroundColor: '#ffffff',
    color: '#374151',
    border: '1px solid #E2E8F0',
  },
  btnDisabled: {
    opacity: 0.35,
    cursor: 'not-allowed',
  },
  boardStatusError: {
    fontSize: 11,
    color: '#dc2626',
    maxWidth: 200,
    overflow: 'hidden',
    textOverflow: 'ellipsis',
    whiteSpace: 'nowrap' as const,
  },
  // ── Info grid ──
  infoGrid: {
    display: 'flex',
    flexWrap: 'wrap',
    gap: 8,
    padding: '12px 16px',
    borderBottom: '1px solid #E2E8F0',
    flexShrink: 0,
    backgroundColor: '#F1F5F9',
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
  },
  tab: {
    padding: '10px 18px',
    fontSize: 12,
    fontWeight: 500,
    cursor: 'pointer',
    color: '#94a3b8',
    backgroundColor: 'transparent',
    border: 'none',
    borderBottom: '2px solid transparent',
    transition: 'color 0.15s, border-color 0.15s',
  },
  // Amarelo na borda da aba ativa — identidade visual
  tabActive: {
    color: '#1E293B',
    fontWeight: 700,
    borderBottom: '2px solid #FACC15',
  },
  tabContent: {
    flex: 1,
    overflow: 'auto',
    padding: '12px 16px',
    backgroundColor: '#ffffff',
  },
};
