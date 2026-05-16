/**
 * Tipos para a Area Administrativa do MH Acesso
 */

// ============================================
// TIPOS DE ORIGEM
// ============================================

export type TipoOrigem = 'CARTAO' | 'MESA' | 'QRCODE';

export type StatusOrigem = 'DISPONIVEL' | 'EM_USO' | 'INDISPONIVEL' | 'MANUTENCAO';

// ============================================
// CARTAO FISICO
// ============================================

export interface CartaoFisico {
  id: number;
  numeroCartao: number;
  codigoBarras: string;
  descricao?: string;
  disponivel: boolean;
  ativo: boolean;
  criadoEm: string;
  atualizadoEm?: string;
  observacoes?: string;
  // Dados de uso (quando em uso)
  emUso?: boolean;
  usoAtualId?: number;
}

export interface CartaoFisicoForm {
  numeroCartao: number;
  descricao?: string;
  currentUsername?: string;
  currentPassword?: string;
}

export interface CartaoFisicoLoteForm {
  inicio: number;
  fim: number;
  prefixoDescricao?: string;
  currentUsername?: string;
  currentPassword?: string;
}

// ============================================
// MESA
// ============================================

export interface Mesa {
  id: number;
  numeroMesa: number;
  identificador: string;
  setor?: string;
  capacidade: number;
  ativa: boolean;
  reservada: boolean;
  nomeReserva?: string;
  dataReserva?: string;
  descricao?: string;
  posicaoX?: number;
  posicaoY?: number;
  criadoEm: string;
  atualizadoEm?: string;
  // Dados de uso (quando em uso)
  emUso?: boolean;
  usoAtualId?: number;
}

export interface MesaForm {
  numeroMesa: number;
  identificador: string;
  setor?: string;
  capacidade: number;
  descricao?: string;
}

export interface ReservaForm {
  nomeCliente: string;
  dataReserva: string;
}

// ============================================
// QR CODE
// ============================================

export type TipoQrCode = 'FIXO' | 'AVULSO' | 1 | 2;

export interface QrCode {
  id: number;
  codigoUnico: string;
  tipo: TipoQrCode | number; // 1 = MESA, 2 = AVULSO
  tipoDescricao?: string;
  mesaId?: number;
  mesaNumero?: number;
  mesaIdentificador?: string;
  urlAcesso?: string;
  ativo: boolean;
  usoUnico?: boolean;
  expiraEm?: string;
  ultimoEscaneamento?: string;
  totalEscaneamentos?: number;
  descricao?: string;
  tokenSessao?: string;
  criadoEm: string;
  atualizadoEm?: string;
  // Dados de uso (quando em uso)
  emUso?: boolean;
  usoAtualId?: number;
}

export interface QrCodeForm {
  tipo?: number; // 1 = MESA, 2 = AVULSO
  mesaId?: number;
  descricao?: string;
  usoUnico?: boolean;
  expiraEm?: string;
}

// ============================================
// COMANDA USO (Operacional)
// ============================================

export type StatusComandaUso = 'ATIVO' | 'FINALIZADO' | 'CANCELADO';

export interface ComandaUso {
  id: number;
  numeroComanda: number;
  tipoOrigem: TipoOrigem;
  origemId: number;
  status: StatusComandaUso;
  dataEntrada: string;
  dataSaida?: string;
  usuarioIdEntrada: number;
  usuarioIdSaida?: number;
  valorConsumo: number;
  observacoes?: string;
  // Dados calculados
  duracaoMinutos?: number;
  // Dados de navegacao
  origemIdentificador?: string;
  usuarioEntradaNome?: string;
  usuarioSaidaNome?: string;
  // Nivel de alerta
  nivelAlerta?: 'NORMAL' | 'ATENCAO' | 'ALTO' | 'CRITICO';
}

export interface EncerrarComandaForm {
  valorConsumo: number;
  observacao?: string;
}

export interface CancelarComandaForm {
  motivo: string;
}

// ============================================
// TABS E NAVEGACAO
// ============================================

export type TabAcessos = 'cartoes' | 'mesas' | 'qrcodes';

export interface TabConfig {
  id: TabAcessos;
  label: string;
  icon: string;
  count?: number;
}
