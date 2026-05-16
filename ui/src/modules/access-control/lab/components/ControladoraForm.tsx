import { useState } from 'react';
import type { Controladora } from '../types';

// =============================================================================
// ControladoraForm — formulário de cadastro e edição de controladora
//
// Props:
//   initial  — dados pré-preenchidos para modo de edição
//   onSubmit — recebe Controladora completa (id gerado internamente se novo)
//   onCancel — fecha sem salvar
// =============================================================================

interface ControladoraFormProps {
  initial?: Controladora;
  onSubmit: (c: Controladora) => void;
  onCancel: () => void;
}

const DEFAULTS: Omit<Controladora, 'id'> = {
  descricao:        '',
  ipAddress:        '',
  udpPort:          2000,
  tcp1Port:         2000,
  tcp2Port:         2001,
  tipoLeitora:      'Barcode',
  tipoAcesso:       'Entrada',
  relayAcesso:      'Relay 01',
  relayRetroAcesso: 'Relay 02',
  tempoRelay:       2,
};

function genId(): string {
  return `ctrl-${Date.now()}-${Math.random().toString(36).slice(2, 7)}`;
}

export function ControladoraForm({ initial, onSubmit, onCancel }: ControladoraFormProps) {
  const isEdit = !!initial;
  const [form, setForm] = useState<Omit<Controladora, 'id'>>(
    initial
      ? { ...initial }
      : { ...DEFAULTS }
  );
  const [errors, setErrors] = useState<Partial<Record<keyof Controladora, string>>>({});

  function set<K extends keyof typeof form>(key: K, value: typeof form[K]) {
    setForm(prev => ({ ...prev, [key]: value }));
    if (errors[key]) setErrors(prev => ({ ...prev, [key]: undefined }));
  }

  function validate(): boolean {
    const next: typeof errors = {};
    if (!form.descricao.trim())  next.descricao  = 'Informe a descrição';
    if (!form.ipAddress.trim())  next.ipAddress  = 'Informe o IP';
    if (!form.udpPort)           next.udpPort    = 'Porta obrigatória';
    if (!form.tcp1Port)          next.tcp1Port   = 'Porta obrigatória';
    if (!form.tcp2Port)          next.tcp2Port   = 'Porta obrigatória';
    setErrors(next);
    return Object.keys(next).length === 0;
  }

  function handleSubmit(e: React.FormEvent) {
    e.preventDefault();
    if (!validate()) return;
    onSubmit({
      id: initial?.id ?? genId(),
      ...form,
    });
  }

  return (
    <form onSubmit={handleSubmit} style={s.form}>
      <div style={s.grid}>

        {/* Descrição */}
        <div style={s.fieldWide}>
          <label style={s.label}>Descrição *</label>
          <input
            style={{ ...s.input, ...(errors.descricao ? s.inputError : {}) }}
            placeholder="ex: Catraca 01"
            value={form.descricao}
            onChange={e => set('descricao', e.target.value)}
          />
          {errors.descricao && <span style={s.errorMsg}>{errors.descricao}</span>}
        </div>

        {/* IP */}
        <div style={s.field}>
          <label style={s.label}>Endereço IP *</label>
          <input
            style={{ ...s.input, ...(errors.ipAddress ? s.inputError : {}) }}
            placeholder="192.168.25.180"
            value={form.ipAddress}
            onChange={e => set('ipAddress', e.target.value)}
          />
          {errors.ipAddress && <span style={s.errorMsg}>{errors.ipAddress}</span>}
        </div>

        {/* UDP */}
        <div style={s.fieldSmall}>
          <label style={s.label}>Porta UDP *</label>
          <input
            style={{ ...s.input, ...(errors.udpPort ? s.inputError : {}) }}
            type="number" min={1} max={65535}
            value={form.udpPort}
            onChange={e => set('udpPort', Number(e.target.value))}
          />
          {errors.udpPort && <span style={s.errorMsg}>{errors.udpPort}</span>}
        </div>

        {/* TCP1 */}
        <div style={s.fieldSmall}>
          <label style={s.label}>Porta TCP1 *</label>
          <input
            style={{ ...s.input, ...(errors.tcp1Port ? s.inputError : {}) }}
            type="number" min={1} max={65535}
            value={form.tcp1Port}
            onChange={e => set('tcp1Port', Number(e.target.value))}
          />
          {errors.tcp1Port && <span style={s.errorMsg}>{errors.tcp1Port}</span>}
        </div>

        {/* TCP2 */}
        <div style={s.fieldSmall}>
          <label style={s.label}>Porta TCP2 *</label>
          <input
            style={{ ...s.input, ...(errors.tcp2Port ? s.inputError : {}) }}
            type="number" min={1} max={65535}
            value={form.tcp2Port}
            onChange={e => set('tcp2Port', Number(e.target.value))}
          />
          {errors.tcp2Port && <span style={s.errorMsg}>{errors.tcp2Port}</span>}
        </div>

        {/* Tipo de Leitora */}
        <div style={s.field}>
          <label style={s.label}>Tipo de Leitora</label>
          <select
            style={s.select}
            value={form.tipoLeitora}
            onChange={e => set('tipoLeitora', e.target.value)}
          >
            <option>Barcode</option>
            <option>RFID</option>
            <option>QR Code</option>
            <option>Biometria</option>
            <option>Nenhuma</option>
          </select>
        </div>

        {/* Tipo de Acesso */}
        <div style={s.field}>
          <label style={s.label}>Tipo de Acesso</label>
          <select
            style={s.select}
            value={form.tipoAcesso}
            onChange={e => set('tipoAcesso', e.target.value)}
          >
            <option>Entrada</option>
            <option>Saída</option>
            <option>Entrada/Saída</option>
          </select>
        </div>

        {/* Relay de Acesso */}
        <div style={s.field}>
          <label style={s.label}>Relay de Acesso</label>
          <select
            style={s.select}
            value={form.relayAcesso}
            onChange={e => set('relayAcesso', e.target.value)}
          >
            <option>Relay 01</option>
            <option>Relay 02</option>
            <option>Relay 03</option>
            <option>Relay 04</option>
          </select>
        </div>

        {/* Relay de Retroacesso */}
        <div style={s.field}>
          <label style={s.label}>Relay de Retroacesso</label>
          <select
            style={s.select}
            value={form.relayRetroAcesso}
            onChange={e => set('relayRetroAcesso', e.target.value)}
          >
            <option>Relay 01</option>
            <option>Relay 02</option>
            <option>Relay 03</option>
            <option>Relay 04</option>
            <option>Nenhum</option>
          </select>
        </div>

        {/* Tempo de Relay */}
        <div style={s.fieldSmall}>
          <label style={s.label}>Tempo Relay (s)</label>
          <input
            style={s.input}
            type="number" min={1} max={30}
            value={form.tempoRelay}
            onChange={e => set('tempoRelay', Number(e.target.value))}
          />
        </div>

      </div>

      <div style={s.actions}>
        <button type="button" style={s.btnCancel} onClick={onCancel}>
          Cancelar
        </button>
        <button type="submit" style={s.btnSubmit}>
          {isEdit ? '✓ Salvar Alterações' : '+ Adicionar Controladora'}
        </button>
      </div>
    </form>
  );
}

// =============================================================================
// Estilos
// =============================================================================

const s: Record<string, React.CSSProperties> = {
  form: {
    backgroundColor: '#ffffff',
    border: '1px solid #E2E8F0',
    borderRadius: 8,
    padding: '14px 16px',
    boxShadow: '0 2px 8px rgba(0,0,0,0.06)',
  },
  grid: {
    display: 'flex',
    flexWrap: 'wrap',
    gap: '10px 16px',
    marginBottom: 12,
  },
  field: {
    display: 'flex',
    flexDirection: 'column',
    gap: 3,
    minWidth: 160,
    flex: '1 1 160px',
  },
  fieldWide: {
    display: 'flex',
    flexDirection: 'column',
    gap: 3,
    minWidth: 200,
    flex: '2 1 200px',
  },
  fieldSmall: {
    display: 'flex',
    flexDirection: 'column',
    gap: 3,
    width: 100,
    flex: '0 0 100px',
  },
  label: {
    color: '#64748b',
    fontSize: 11,
    fontWeight: 500,
    textTransform: 'uppercase' as const,
    letterSpacing: '0.04em',
  },
  input: {
    backgroundColor: '#ffffff',
    color: '#1e293b',
    border: '1px solid #E2E8F0',
    borderRadius: 5,
    padding: '6px 9px',
    fontSize: 12,
    outline: 'none',
    width: '100%',
    boxSizing: 'border-box' as const,
  },
  inputError: {
    borderColor: '#ef4444',
  },
  select: {
    backgroundColor: '#ffffff',
    color: '#1e293b',
    border: '1px solid #E2E8F0',
    borderRadius: 5,
    padding: '6px 9px',
    fontSize: 12,
    outline: 'none',
    width: '100%',
    boxSizing: 'border-box' as const,
    cursor: 'pointer',
  },
  errorMsg: {
    color: '#dc2626',
    fontSize: 10,
    marginTop: 1,
  },
  actions: {
    display: 'flex',
    justifyContent: 'flex-end',
    gap: 8,
  },
  btnCancel: {
    backgroundColor: 'transparent',
    color: '#374151',
    border: '1px solid #d1d5db',
    borderRadius: 6,
    padding: '5px 14px',
    cursor: 'pointer',
    fontSize: 12,
  },
  btnSubmit: {
    backgroundColor: '#FACC15',
    color: '#1E293B',
    border: '1px solid #EAB308',
    borderRadius: 6,
    padding: '6px 16px',
    cursor: 'pointer',
    fontSize: 12,
    fontWeight: 700,
  },
};
