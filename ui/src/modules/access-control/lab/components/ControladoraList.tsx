import { CircuitBoard } from 'lucide-react';
import type { Controladora } from '../types';

// =============================================================================
// ControladoraList — sidebar com lista de controladoras
//
// Cada item exibe:
//   - Ponto colorido: verde (servidor ativo), cinza (inativo)
//   - Descrição
//   - IP:udpPort
//   - Highlight quando selecionado
// =============================================================================

interface ControladoraListProps {
  controladoras:  Controladora[];
  selectedId:     string | null;
  activeSessions: Record<string, boolean>;  // id → running
  onSelect:       (id: string) => void;
}

export function ControladoraList({
  controladoras,
  selectedId,
  activeSessions,
  onSelect,
}: ControladoraListProps) {
  if (controladoras.length === 0) {
    return (
      <div style={s.empty}>
        <div style={s.emptyIcon}>⚡</div>
        <p style={s.emptyTitle}>Nenhuma controladora</p>
        <p style={s.emptyHint}>Use o formulário acima para adicionar a primeira controladora.</p>
      </div>
    );
  }

  return (
    <ul style={s.list}>
      {controladoras.map(c => {
        const isActive   = activeSessions[c.id] === true;
        const isSelected = c.id === selectedId;

        return (
          <li
            key={c.id}
            style={{
              ...s.item,
              ...(isSelected ? s.itemSelected : {}),
            }}
            onClick={() => onSelect(c.id)}
          >
            {/* Indicador de seleção ativo */}
            {isSelected && <div style={s.selectionBar} />}

            <div style={s.itemContent}>
              {/* Linha 1: ícone + dot + descrição */}
              <div style={s.itemRow}>
                <CircuitBoard size={18} color={isActive ? '#22c55e' : '#94a3b8'} strokeWidth={1.6} style={{ flexShrink: 0 }} />
                <span style={{
                  ...s.statusDot,
                  backgroundColor: isActive ? '#22c55e' : '#94a3b8',
                  boxShadow: isActive ? '0 0 0 3px #DCFCE7' : '0 0 0 3px #F1F5F9',
                  animation: isActive ? 'pulse-green 1.8s ease-in-out infinite' : 'none',
                }} />
                <span style={{
                  ...s.descricao,
                  color: isSelected ? '#1e293b' : '#374151',
                  fontWeight: isSelected ? 600 : 500,
                }}>
                  {c.descricao}
                </span>
              </div>

              {/* Linha 2: IP */}
              <div style={s.ip}>{c.ipAddress}</div>

              {/* Badge de status */}
              {isActive && (
                <span style={s.activeBadge}>Conectado</span>
              )}
            </div>
          </li>
        );
      })}
    </ul>
  );
}

// =============================================================================
// Estilos
// =============================================================================

const s: Record<string, React.CSSProperties> = {
  list: {
    listStyle: 'none',
    margin: 0,
    padding: 0,
    display: 'flex',
    flexDirection: 'column',
    gap: 2,
  },
  item: {
    position: 'relative',
    padding: '10px 12px 10px 14px',
    borderRadius: 6,
    cursor: 'pointer',
    backgroundColor: 'transparent',
    transition: 'background-color 0.15s',
    userSelect: 'none',
  },
  itemSelected: {
    backgroundColor: '#FEF9C3',
  },
  selectionBar: {
    position: 'absolute',
    left: 0,
    top: '50%',
    transform: 'translateY(-50%)',
    width: 3,
    height: 28,
    borderRadius: '0 2px 2px 0',
    backgroundColor: '#FACC15',
  },
  itemContent: {
    display: 'flex',
    flexDirection: 'column',
    gap: 3,
  },
  itemRow: {
    display: 'flex',
    alignItems: 'center',
    gap: 7,
  },
  statusDot: {
    width: 8,
    height: 8,
    borderRadius: '50%',
    flexShrink: 0,
    transition: 'background-color 0.3s',
  },
  descricao: {
    fontSize: 13,
    fontWeight: 500,
    lineHeight: '1.3',
    overflow: 'hidden',
    textOverflow: 'ellipsis',
    whiteSpace: 'nowrap',
    maxWidth: 180,
  },
  ip: {
    fontSize: 11,
    color: '#94a3b8',
    paddingLeft: 15,
    fontFamily: 'monospace',
  },
  activeBadge: {
    display: 'inline-block',
    marginTop: 3,
    marginLeft: 15,
    fontSize: 10,
    fontWeight: 600,
    color: '#15803d',
    backgroundColor: '#dcfce7',
    border: '1px solid #86efac',
    borderRadius: 3,
    padding: '1px 6px',
  },
  empty: {
    display: 'flex',
    flexDirection: 'column',
    alignItems: 'center',
    justifyContent: 'center',
    padding: '32px 16px',
    gap: 8,
    textAlign: 'center',
  },
  emptyIcon: {
    fontSize: 28,
    marginBottom: 4,
    opacity: 0.25,
  },
  emptyTitle: {
    color: '#64748b',
    fontSize: 13,
    fontWeight: 600,
    margin: 0,
  },
  emptyHint: {
    color: '#94a3b8',
    fontSize: 11,
    margin: 0,
    lineHeight: 1.5,
  },
};
