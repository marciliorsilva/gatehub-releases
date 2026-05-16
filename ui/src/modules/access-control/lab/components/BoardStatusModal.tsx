import type { BoardStatusResult } from '../types';

interface BoardStatusModalProps {
  result:   BoardStatusResult;
  onClose:  () => void;
}

// =============================================================================
// BoardStatusModal — exibe o resultado do diagnóstico da placa SEC
// Seções: Comunicação (TCP), Relés, LEDs, Entradas, Técnico
// =============================================================================

export function BoardStatusModal({ result, onClose }: BoardStatusModalProps) {
  const readAt = new Date(result.readAt).toLocaleTimeString('pt-BR');

  return (
    <div style={s.overlay} onClick={onClose}>
      <div style={s.modal} onClick={e => e.stopPropagation()}>

        {/* Cabeçalho */}
        <div style={s.header}>
          <div>
            <div style={s.title}>Estado da Placa</div>
            <div style={s.subtitle}>Consultado às {readAt}</div>
          </div>
          <button style={s.closeBtn} onClick={onClose}>✕</button>
        </div>

        <div style={s.body}>

          {!result.success && (
            <div style={s.errorBanner}>
              <strong>Falha na consulta:</strong> {result.errorMessage ?? 'Erro desconhecido'}
            </div>
          )}

          {/* ── Comunicação TCP ── */}
          <Section title="Comunicação">
            <Row label="Canal de Leitura (TCP1)"  value={result.tcp1Connected} type="bool" />
            <Row label="Canal de Eventos (TCP2)"  value={result.tcp2Connected} type="bool" />
          </Section>

          {/* ── Relés ── */}
          <Section title="Relés">
            <Row label="Relé 1 — Ativo"      value={result.relay1On}    type="bool" />
            <Row label="Relé 1 — Temporizado" value={result.relay1Timed} type="bool" />
            {result.relay1Timed && result.relay1RemainingTime != null && (
              <Row label="Relé 1 — Tempo restante" value={`${result.relay1RemainingTime}s`} type="text" />
            )}
            <Row label="Relé 2 — Ativo"      value={result.relay2On}    type="bool" />
            <Row label="Relé 2 — Temporizado" value={result.relay2Timed} type="bool" />
            {result.relay2Timed && result.relay2RemainingTime != null && (
              <Row label="Relé 2 — Tempo restante" value={`${result.relay2RemainingTime}s`} type="text" />
            )}
          </Section>

          {/* ── LEDs ── */}
          <Section title="LEDs">
            <Row label="LED 0" value={result.led0On} type="bool" />
            <Row label="LED 1" value={result.led1On} type="bool" />
            <Row label="LED 2" value={result.led2On} type="bool" />
            <Row label="LED 3" value={result.led3On} type="bool" />
          </Section>

          {/* ── Entradas (botões/sensores) ── */}
          <Section title="Entradas">
            {[
              { label: 'Entrada 1 (Rg6)',  val: result.button1Active },
              { label: 'Entrada 2 (Rb3)',  val: result.button2Active },
              { label: 'Entrada 3 (Rb2)',  val: result.button3Active },
              { label: 'Entrada 4 (Rb1)',  val: result.button4Active },
              { label: 'Entrada 5 (Rb0)',  val: result.button5Active },
              { label: 'Entrada 6 (Ser1)', val: result.button6Active },
            ].map(({ label, val }) => (
              <Row
                key={label}
                label={label}
                value={val === null ? 'N/D' : val}
                type={val === null ? 'text' : 'bool'}
              />
            ))}
          </Section>

          {/* ── Técnico (hex) ── */}
          <Section title="Técnico">
            <HexRow label="Comando TCP (enviado)"    hex={result.tcpRequestHex}  />
            <HexRow label="Resposta TCP (recebida)"  hex={result.tcpResponseHex} />
            <HexRow label="Comando I/O (enviado)"    hex={result.ioRequestHex}   />
            <HexRow label="Resposta I/O (recebida)"  hex={result.ioResponseHex}  />
          </Section>

        </div>

        <div style={s.footer}>
          <button style={s.footerBtn} onClick={onClose}>Fechar</button>
        </div>

      </div>
    </div>
  );
}

// ── Subcomponentes internos ────────────────────────────────────────────────────

function Section({ title, children }: { title: string; children: React.ReactNode }) {
  return (
    <div style={sc.section}>
      <div style={sc.sectionTitle}>{title}</div>
      <div style={sc.sectionBody}>{children}</div>
    </div>
  );
}

function Row({ label, value, type }: { label: string; value: boolean | string; type: 'bool' | 'text' }) {
  return (
    <div style={sc.row}>
      <span style={sc.rowLabel}>{label}</span>
      {type === 'bool' ? (
        <span style={{ ...sc.badge, ...(value ? sc.badgeOn : sc.badgeOff) }}>
          {value ? 'Ativo' : 'Inativo'}
        </span>
      ) : (
        <span style={sc.rowValue}>{String(value)}</span>
      )}
    </div>
  );
}

function HexRow({ label, hex }: { label: string; hex: string }) {
  return (
    <div style={sc.hexRow}>
      <span style={sc.hexLabel}>{label}</span>
      <code style={sc.hexValue}>{hex || '—'}</code>
    </div>
  );
}

// =============================================================================
// Estilos
// =============================================================================

const s: Record<string, React.CSSProperties> = {
  overlay: {
    position: 'fixed',
    inset: 0,
    backgroundColor: 'rgba(15,23,42,0.55)',
    display: 'flex',
    alignItems: 'center',
    justifyContent: 'center',
    zIndex: 1100,
  },
  modal: {
    backgroundColor: '#ffffff',
    border: '1px solid #E2E8F0',
    borderRadius: 12,
    width: 520,
    maxWidth: '95vw',
    maxHeight: '88vh',
    display: 'flex',
    flexDirection: 'column',
    boxShadow: '0 20px 50px rgba(0,0,0,0.18)',
    overflow: 'hidden',
  },
  header: {
    display: 'flex',
    justifyContent: 'space-between',
    alignItems: 'flex-start',
    padding: '18px 20px 14px',
    borderBottom: '1px solid #E2E8F0',
    flexShrink: 0,
  },
  title: {
    fontSize: 16,
    fontWeight: 700,
    color: '#1e293b',
  },
  subtitle: {
    fontSize: 11,
    color: '#94a3b8',
    marginTop: 2,
  },
  closeBtn: {
    background: 'none',
    border: 'none',
    fontSize: 16,
    color: '#94a3b8',
    cursor: 'pointer',
    padding: '2px 6px',
    lineHeight: 1,
  },
  body: {
    flex: 1,
    overflowY: 'auto',
    padding: '14px 20px',
    display: 'flex',
    flexDirection: 'column',
    gap: 14,
  },
  errorBanner: {
    backgroundColor: '#FEF2F2',
    border: '1px solid #FECACA',
    borderRadius: 7,
    padding: '10px 14px',
    fontSize: 12,
    color: '#dc2626',
  },
  footer: {
    padding: '12px 20px',
    borderTop: '1px solid #E2E8F0',
    display: 'flex',
    justifyContent: 'flex-end',
    flexShrink: 0,
  },
  footerBtn: {
    padding: '7px 22px',
    borderRadius: 7,
    border: '1px solid #E2E8F0',
    backgroundColor: '#ffffff',
    color: '#374151',
    fontSize: 13,
    fontWeight: 500,
    cursor: 'pointer',
  },
};

const sc: Record<string, React.CSSProperties> = {
  section: {
    display: 'flex',
    flexDirection: 'column',
    gap: 0,
  },
  sectionTitle: {
    fontSize: 10,
    fontWeight: 700,
    color: '#94a3b8',
    textTransform: 'uppercase' as const,
    letterSpacing: '0.07em',
    marginBottom: 6,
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
    color: '#1e293b',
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
