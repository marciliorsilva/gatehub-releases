/**
 * Servico de Administracao - Integracao com Backend
 * Gerencia operacoes de Acessos, Comandas Ativas e Historico
 */

import { ipcService } from '../../../shared/services/ipc.service';
import { getCredentials, getCurrentUser } from '../../auth/services/authService';
import type {
  CartaoFisico,
  CartaoFisicoForm,
  CartaoFisicoLoteForm,
  Mesa,
  MesaForm,
  ReservaForm,
  QrCode,
  QrCodeForm,
} from '../types/admin.types';

// ============================================
// CARTOES FISICOS
// ============================================

export const cartaoService = {
buildAuthPayload<T extends object>(dados: T): T & { currentUsername?: string; currentPassword?: string } {
  const user = getCurrentUser();
  const credentials = getCredentials();
  return {
    ...dados,
    currentUsername: user?.username,
    currentPassword: credentials?.password,
  };
},
/**
 * Lista todos os cartoes fisicos
 */
async listar(): Promise<CartaoFisico[]> {
  try {
    console.log('[cartaoService] Iniciando listagem de cartoes...');
    const response = await ipcService.send<{ cartoes: CartaoFisico[] }>('admin-listar-cartoes', {});
    console.log('[cartaoService] Resposta completa:', JSON.stringify(response, null, 2));
    console.log('[cartaoService] response.success:', response.success);
    console.log('[cartaoService] response.data:', response.data);
    console.log('[cartaoService] response.error:', response.error);
      
    // Verificar diferentes formatos possíveis
    const data = response.data as any;
    console.log('[cartaoService] data keys:', data ? Object.keys(data) : 'data is null/undefined');
      
    // Tentar acessar com diferentes cases
    const cartoes = data?.cartoes || data?.Cartoes || [];
    console.log('[cartaoService] Cartoes encontrados:', cartoes.length);
      
    return cartoes;
  } catch (error) {
    console.error('[cartaoService] Erro ao listar:', error);
    throw error;
  }
},

  /**
   * Obtem um cartao pelo ID
   */
  async obterPorId(id: number): Promise<CartaoFisico | null> {
    try {
      const response = await ipcService.send<{ cartao: CartaoFisico }>('admin-obter-cartao', { id });
      return response.data?.cartao || null;
    } catch (error) {
      console.error('[cartaoService] Erro ao obter:', error);
      throw error;
    }
  },

  /**
   * Cria um novo cartao
   */
  async criar(dados: CartaoFisicoForm): Promise<CartaoFisico> {
    try {
      const response = await ipcService.send<{ cartao: CartaoFisico }>('admin-criar-cartao', this.buildAuthPayload(dados));
      if (!response.success) throw new Error(response.error);
      return response.data!.cartao;
    } catch (error) {
      console.error('[cartaoService] Erro ao criar:', error);
      throw error;
    }
  },

  /**
   * Cria um lote de cartoes
   */
  async criarLote(dados: CartaoFisicoLoteForm): Promise<{ total: number; cartoes: CartaoFisico[] }> {
    try {
      const response = await ipcService.send<{ total: number; cartoes: CartaoFisico[] }>('admin-criar-cartoes-lote', this.buildAuthPayload(dados));
      if (!response.success) throw new Error(response.error);
      return response.data!;
    } catch (error) {
      console.error('[cartaoService] Erro ao criar lote:', error);
      throw error;
    }
  },

  /**
   * Atualiza um cartao
   */
  async atualizar(id: number, dados: Partial<CartaoFisicoForm>): Promise<CartaoFisico> {
    try {
      const response = await ipcService.send<{ cartao: CartaoFisico }>('admin-atualizar-cartao', { id, ...dados });
      if (!response.success) throw new Error(response.error);
      return response.data!.cartao;
    } catch (error) {
      console.error('[cartaoService] Erro ao atualizar:', error);
      throw error;
    }
  },

  /**
   * Alterna o status ativo/inativo
   */
  async alternarStatus(id: number): Promise<CartaoFisico> {
    try {
      const response = await ipcService.send<{ cartao: CartaoFisico }>('admin-alternar-cartao', { id });
      if (!response.success) throw new Error(response.error);
      return response.data!.cartao;
    } catch (error) {
      console.error('[cartaoService] Erro ao alternar status:', error);
      throw error;
    }
  },

  /**
   * Deleta um cartao (apenas se nao estiver em uso)
   */
  async deletar(id: number): Promise<boolean> {
    try {
      const response = await ipcService.send<{ success: boolean }>('admin-deletar-cartao', { id });
      if (!response.success) throw new Error(response.error || 'Erro ao excluir cartão');
      return response.success;
    } catch (error) {
      console.error('[cartaoService] Erro ao deletar:', error);
      throw error;
    }
  },

  /**
   * Exclui logicamente todos os cartoes ativos sem apagar historico/metricas.
   */
  async deletarTodos(): Promise<{ total: number; preservaMetricas: boolean }> {
    try {
      const response = await ipcService.send<{ success: boolean; total: number; preservaMetricas: boolean }>('admin-deletar-todos-cartoes', {});
      if (!response.success) throw new Error(response.error || 'Erro ao excluir todos os cartões');
      return {
        total: response.data?.total ?? 0,
        preservaMetricas: response.data?.preservaMetricas ?? true,
      };
    } catch (error) {
      console.error('[cartaoService] Erro ao deletar todos:', error);
      throw error;
    }
  },
};

// ============================================
// MESAS
// ============================================

export const mesaService = {
/**
 * Lista todas as mesas
 */
async listar(): Promise<Mesa[]> {
  try {
    console.log('[mesaService] Iniciando listagem de mesas...');
    const response = await ipcService.send<{ mesas: Mesa[] }>('admin-listar-mesas', {});
    console.log('[mesaService] Resposta:', response);
      
    // Tentar acessar com diferentes cases
    const data = response.data as any;
    const mesas = data?.mesas || data?.Mesas || [];
    console.log('[mesaService] Mesas encontradas:', mesas.length);
      
    return mesas;
  } catch (error) {
    console.error('[mesaService] Erro ao listar:', error);
    throw error;
  }
},

  /**
   * Lista mesas por setor
   */
  async listarPorSetor(setor: string): Promise<Mesa[]> {
    try {
      const response = await ipcService.send<{ mesas: Mesa[] }>('admin-listar-mesas-setor', { setor });
      return response.data?.mesas || [];
    } catch (error) {
      console.error('[mesaService] Erro ao listar por setor:', error);
      throw error;
    }
  },

  /**
   * Obtem uma mesa pelo ID
   */
  async obterPorId(id: number): Promise<Mesa | null> {
    try {
      const response = await ipcService.send<{ mesa: Mesa }>('admin-obter-mesa', { id });
      return response.data?.mesa || null;
    } catch (error) {
      console.error('[mesaService] Erro ao obter:', error);
      throw error;
    }
  },

  /**
   * Cria uma nova mesa
   */
  async criar(dados: MesaForm): Promise<Mesa> {
    try {
      const response = await ipcService.send<{ mesa: Mesa }>('admin-criar-mesa', dados);
      if (!response.success) throw new Error(response.error);
      return response.data!.mesa;
    } catch (error) {
      console.error('[mesaService] Erro ao criar:', error);
      throw error;
    }
  },

  /**
   * Atualiza uma mesa
   */
  async atualizar(id: number, dados: Partial<MesaForm>): Promise<Mesa> {
    try {
      const response = await ipcService.send<{ mesa: Mesa }>('admin-atualizar-mesa', { id, ...dados });
      if (!response.success) throw new Error(response.error);
      return response.data!.mesa;
    } catch (error) {
      console.error('[mesaService] Erro ao atualizar:', error);
      throw error;
    }
  },

  /**
   * Reserva uma mesa
   */
  async reservar(id: number, reserva: ReservaForm): Promise<Mesa> {
    try {
      const response = await ipcService.send<{ mesa: Mesa }>('admin-reservar-mesa', { id, ...reserva });
      if (!response.success) throw new Error(response.error);
      return response.data!.mesa;
    } catch (error) {
      console.error('[mesaService] Erro ao reservar:', error);
      throw error;
    }
  },

  /**
   * Cancela reserva de uma mesa
   */
  async cancelarReserva(id: number): Promise<Mesa> {
    try {
      const response = await ipcService.send<{ mesa: Mesa }>('admin-cancelar-reserva-mesa', { id });
      if (!response.success) throw new Error(response.error);
      return response.data!.mesa;
    } catch (error) {
      console.error('[mesaService] Erro ao cancelar reserva:', error);
      throw error;
    }
  },

  /**
   * Alterna o status ativo/inativo
   */
  async alternarStatus(id: number): Promise<Mesa> {
    try {
      const response = await ipcService.send<{ mesa: Mesa }>('admin-alternar-mesa', { id });
      if (!response.success) throw new Error(response.error);
      return response.data!.mesa;
    } catch (error) {
      console.error('[mesaService] Erro ao alternar status:', error);
      throw error;
    }
  },

  /**
   * Deleta uma mesa
   */
  async deletar(id: number): Promise<boolean> {
    try {
      const response = await ipcService.send<{ success: boolean }>('admin-deletar-mesa', { id });
      return response.success;
    } catch (error) {
      console.error('[mesaService] Erro ao deletar:', error);
      throw error;
    }
  },

  /**
   * Lista setores disponiveis
   */
  async listarSetores(): Promise<string[]> {
    try {
      const response = await ipcService.send<{ setores: string[] }>('admin-listar-setores', {});
      return response.data?.setores || [];
    } catch (error) {
      console.error('[mesaService] Erro ao listar setores:', error);
      throw error;
    }
  },
};

// ============================================
// QR CODES
// ============================================

export const qrCodeService = {
  /**
   * Lista todos os QR Codes
   */
  async listar(): Promise<QrCode[]> {
    try {
      console.log('[qrCodeService] Iniciando listagem de QR Codes...');
      const response = await ipcService.send<{ qrCodes: QrCode[] }>('admin-listar-qrcodes', {});
      console.log('[qrCodeService] Resposta:', response);
      
      const data = response.data as any;
      const qrCodes = data?.qrCodes || data?.QrCodes || [];
      console.log('[qrCodeService] QR Codes encontrados:', qrCodes.length);
      
      return qrCodes;
    } catch (error) {
      console.error('[qrCodeService] Erro ao listar:', error);
      throw error;
    }
  },

  /**
   * Obtem um QR Code pelo ID
   */
  async obterPorId(id: number): Promise<QrCode | null> {
    try {
      const response = await ipcService.send<{ qrCode: QrCode }>('admin-obter-qrcode', { id });
      return response.data?.qrCode || null;
    } catch (error) {
      console.error('[qrCodeService] Erro ao obter:', error);
      throw error;
    }
  },

  /**
   * Gera um novo QR Code
   */
  async criar(dados: QrCodeForm): Promise<QrCode> {
    try {
      const response = await ipcService.send<{ qrCode: QrCode }>('admin-criar-qrcode', dados);
      if (!response.success) throw new Error(response.error);
      return response.data!.qrCode;
    } catch (error) {
      console.error('[qrCodeService] Erro ao criar:', error);
      throw error;
    }
  },

  /**
   * Gera QR Codes em lote
   */
  async criarLote(dados: { quantidade: number; tipo?: number; prefixoDescricao?: string }): Promise<{ total: number; qrCodes: QrCode[] }> {
    try {
      const response = await ipcService.send<{ total: number; qrCodes: QrCode[] }>('admin-gerar-qrcodes-lote', dados);
      if (!response.success) throw new Error(response.error);
      return response.data!;
    } catch (error) {
      console.error('[qrCodeService] Erro ao criar em lote:', error);
      throw error;
    }
  },

  /**
   * Alterna status ativo/inativo
   */
  async alternarStatus(id: number): Promise<QrCode> {
    try {
      const response = await ipcService.send<{ qrCode: QrCode }>('admin-alternar-qrcode', { id });
      if (!response.success) throw new Error(response.error);
      return response.data!.qrCode;
    } catch (error) {
      console.error('[qrCodeService] Erro ao alternar status:', error);
      throw error;
    }
  },

  /**
   * Deleta um QR Code
   */
  async deletar(id: number): Promise<boolean> {
    try {
      const response = await ipcService.send<{ success: boolean }>('admin-deletar-qrcode', { id });
      return response.success;
    } catch (error) {
      console.error('[qrCodeService] Erro ao deletar:', error);
      throw error;
    }
  },
};

// ============================================
// EXPORTACAO UNIFICADA
// ============================================

export const adminService = {
  cartoes: cartaoService,
  mesas: mesaService,
  qrCodes: qrCodeService,
};

export default adminService;
