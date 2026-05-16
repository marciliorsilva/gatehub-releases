import { useState } from 'react';
import { CircuitBoard } from 'lucide-react';
import type { Controladora } from '../types';

// =============================================================================
// ControladoraList — lista de controladoras na sidebar escura
//
// Cada item exibe:
//   - Dot colorido (verde = ativo, cinza = inativo) com animação pulse
//   - Descrição
//   - IP
//   - Barra amarela à esquerda quando selecionado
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
        <p style={s.emptyHint}>Use o botão acima para adicionar a primeira controladora.</p>
      </div>
    );
  }

  return (
    <ul style={s.list}>
      {controladoras.map(c => (
        <ControladoraItem
          key={c.id}
          controladora={c}
          isActive={activeSessions[c.id] === true}
          isSelected={c.id === selectedId}
          onSelect={onSelect}
        />
      ))}
    </ul>
  );
}

// ── Item individual ──────────────────────────────────────────────────────────

interface ItemProps {
  controladora: Controladora;
  isActive:     boolean;
  isSelected:   boolean;
  onSelect:     (id: string) => void;
}

function ControladoraItem({ controladora: c, isActive, isSelected, onSelect }: ItemProps) {
  const [hovered, setHovered] = useState(false);

  const bgColor = isSelected
    ? 'rgba(246,196,0,0.12)'
    : hovered
      ? 'rgba(255,255,255,0.05)'
      : 'transparent';

  return (
    <li
      className="sidebar-item"
      style={{ ...s.item, backgroundColor: bgColor }}
      onClick={() => onSelect(c.id)}
      onMouseEnter={() => setHovered(true)}
      onMouseLeave={() => setHovered(false)}
    >
      {/* Barra de seleção */}
      {isSelected && <div style={s.selectionBar} />}

      <div style={s.itemContent}>
        {/* Linha 1: ícone + dot + descrição */}
        <div style={s.itemRow}>
          <CircuitBoard
            size={15}
            color={isActive ? '#22c55e' : '#334155'}
            strokeWidth={1.8}
            style={{ flexShrink: 0 }}
          />
          <span style={{
            ...s.statusDot,
            backgroundColor: isActive ? '#22c55e' : '#2d4060',
            boxShadow: isActive ? '0 0 0 3px rgba(34,197,94,0.2)' : 'none',
            animation: isActive ? 'pulse-green 1.8s ease-in-out infinite' : 'none',
          }} />
          <span style={{
            ...s.descricao,
            color: isSelected ? '#f1f5f9' : hovered ? '#e2e8f0' : '#cbd5e1',
            fontWeight: isSelected ? 600 : 500,
          }}>
            {c.descricao}
          </span>
        </div>

        {/* Linha 2: IP */}
        <div style={s.ip}>{c.ipAddress}</div>

        {/* Badge conectado */}
        {isActive && (
          <span style={s.activeBadge}>Conectada</span>
        )}
      </div>
    </li>
  );
}

// =============================================================================
// Estilos — fundo escuro (dark sidebar)
// =============================================================================

const s: Record<string, React.CSSProperties> = {
  list: {
    listStyle: 'none',
    margin: 0,
    padding: 0,
    display: 'flex',
    flexDirection: 'column',
    gap: 1,
  },
  item: {
    position: 'relative',
    padding: '9px 12px 9px 16px',
    borderRadius: 7,
    cursor: 'pointer',
    transition: 'background-color 0.12s',
    userSelect: 'none',
  },
  selectionBar: {
    position: 'absolute',
    left: 0,
    top: '50%',
    transform: 'translateY(-50%)',
    width: 3,
    height: 26,
    borderRadius: '0 2px 2px 0',
    backgroundColor: '#f6c400',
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
    width: 7,
    height: 7,
    borderRadius: '50%',
    flexShrink: 0,
    transition: 'background-color 0.3s',
  },
  descricao: {
    fontSize: 12,
    lineHeight: '1.3',
    overflow: 'hidden',
    textOverflow: 'ellipsis',
    whiteSpace: 'nowrap',
    maxWidth: 175,
    transition: 'color 0.12s',
  },
  ip: {
    fontSize: 11,
    color: '#334155',
    paddingLeft: 22,
    fontFamily: 'monospace',
    letterSpacing: '0.02em',
  },
  activeBadge: {
    display: 'inline-block',
    marginTop: 2,
    marginLeft: 22,
    fontSize: 9,
    fontWeight: 700,
    color: '#16a34a',
    backgroundColor: 'rgba(34,197,94,0.12)',
    border: '1px solid rgba(34,197,94,0.25)',
    borderRadius: 3,
    padding: '1px 6px',
    textTransform: 'uppercase' as const,
    letterSpacing: '0.05em',
  },
  // ── Empty state ──
  empty: {
    display: 'flex',
    flexDirection: 'column',
    alignItems: 'center',
    justifyContent: 'center',
    padding: '28px 16px',
    gap: 7,
    textAlign: 'center',
  },
  emptyIcon: {
    fontSize: 24,
    marginBottom: 4,
    opacity: 0.15,
  },
  emptyTitle: {
    color: '#475569',
    fontSize: 12,
    fontWeight: 600,
    margin: 0,
  },
  emptyHint: {
    color: '#334155',
    fontSize: 11,
    margin: 0,
    lineHeight: 1.5,
  },
};
