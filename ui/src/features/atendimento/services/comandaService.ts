import { ipcService } from '../../../shared/services/ipc.service';
import type { IPCResponse } from '../../../shared/types/webview';

// Tipo de origem da comanda
export type TipoOrigemComanda = 'cartao' | 'mesa' | 'qrcode' | null;

export interface OrigemComanda {
  tipo: TipoOrigemComanda;
  identificador?: string; // Ex: "Mesa 5", "Cartao #123", "QR-ABC123"
  numeroMesa?: number;
  numeroCartao?: number;
  codigoQr?: string;
}

export interface Comanda {
  id: number;
  numero: number;
  statusAtual: 'LIBERADA' | 'BLOQUEADA';
  criadoEm: string;
  valorConsumo?: number | null;
  modificadoPor?: string | null;
  // Informacoes do ultimo evento
  ultimoUsuario?: string | null;
  ultimaAcao?: 'LIBERADA' | 'BLOQUEADA' | null;
  ultimaDataEvento?: string | null;
  // Origem da comanda (novo)
  origem?: OrigemComanda | null;
}

export interface CreateComandaRangeResponse {
  comandas: Comanda[];
  total: number;
  message: string;
}

/**
 * Lança um erro tipado quando o backend sinaliza que o banco não está configurado.
 * Os terminais capturam esse erro e exibem o DatabaseErrorBanner.
 */
function throwIfDbNotConfigured(response: IPCResponse): void {
  if (!response.success && response.errorCode === 'DB_NOT_CONFIGURED') {
    const err = new Error(response.error ?? 'Banco de dados não configurado');
    (err as Error & { errorCode: string }).errorCode = 'DB_NOT_CONFIGURED';
    throw err;
  }
}

/**
 * Serviço para gerenciar comandas via IPC
 */
export const comandaService = {
  /**
   * Lista todas as comandas
   */
  async listComandas(): Promise<Comanda[]> {
    try {
      console.log('[comandaService] Listando comandas...');
      
      
      const response = await ipcService.send<{ comandas: Comanda[] }>('list-comandas', {});
      
      console.log('[comandaService] Resposta completa:', response);
      
      if (response.data?.comandas) {
        console.log(`[comandaService] ✓ ${response.data.comandas.length} comandas recebidas`);
        console.log('[comandaService] Primeira comanda:', response.data.comandas[0]);
        
        // Normalizar dados - backend pode retornar com PascalCase
        const comandasNormalizadas = response.data.comandas.map((c: any) => {
          // Mapear origem se existir
          let origem: OrigemComanda | null = null;
          if (c.origem || c.Origem) {
            const o = c.origem || c.Origem;
            origem = {
              tipo: (o.tipo || o.Tipo || null) as TipoOrigemComanda,
              identificador: o.identificador || o.Identificador,
              numeroMesa: o.numeroMesa || o.NumeroMesa,
              numeroCartao: o.numeroCartao || o.NumeroCartao,
              codigoQr: o.codigoQr || o.CodigoQr
            };
          }
          
          return {
            id: c.id || c.Id,
            numero: c.numero || c.Numero,
            statusAtual: (c.statusAtual || c.StatusAtual || 'LIBERADA') as 'LIBERADA' | 'BLOQUEADA',
            criadoEm: c.criadoEm || c.CriadoEm || new Date().toISOString(),
            valorConsumo: c.valorConsumo || c.ValorConsumo || null,
            modificadoPor: c.modificadoPor || c.ModificadoPor || null,
            ultimoUsuario: c.ultimoUsuario || c.UltimoUsuario || null,
            ultimaAcao: c.ultimaAcao || c.UltimaAcao || null,
            ultimaDataEvento: c.ultimaDataEvento || c.UltimaDataEvento || null,
            origem
          };
        });
        
        console.log('[comandaService] Comanda normalizada:', comandasNormalizadas[0]);
        return comandasNormalizadas;
      }
      
      return [];
    } catch (error) {
      console.error('[comandaService] Erro ao listar comandas:', error);
      throw error;
    }
  },

  /**
   * Cria uma nova comanda
   */
  async createComanda(numero: number): Promise<Comanda> {
    try {
      console.log(`[comandaService] Criando comanda #${numero}...`);
      
      const response = await ipcService.send<{ comanda: Comanda }>('create-comanda', { numero });
      
      if (response.data?.comanda) {
        console.log(`[comandaService] ? Comanda #${numero} criada`);
        return response.data.comanda;
      }
      
      throw new Error(response.error || 'Resposta inválida do servidor');
    } catch (error) {
      console.error('[comandaService] Erro ao criar comanda:', error);
      throw error;
    }
  },

  /**
   * Cria um range de comandas
   */
  async createComandaRange(inicio: number, fim: number): Promise<CreateComandaRangeResponse> {
    try {
      console.log(`[comandaService] Criando range de comandas ${inicio} a ${fim}...`);
      
      const response = await ipcService.send<CreateComandaRangeResponse>('create-comanda-range', { 
        inicio, 
        fim 
      });
      
      if (response.data) {
        console.log(`[comandaService] ? ${response.data.total} comandas criadas`);
        return response.data;
      }
      
      throw new Error(response.error || 'Resposta inválida do servidor');
    } catch (error) {
      console.error('[comandaService] Erro ao criar range:', error);
      throw error;
    }
  },

  /**
   * Atualiza uma comanda existente
   */
  async updateComanda(
    id: number, 
    data: { 
      numero?: number; 
      statusAtual?: 'LIBERADA' | 'BLOQUEADA';
      valorConsumo?: number | null;
      usuarioId?: number;
    }
  ): Promise<Comanda> {
    try {
      console.log(`[comandaService] Atualizando comanda ID ${id}...`);
      
      const response = await ipcService.send<{ comanda: Comanda }>('update-comanda', { 
        id, 
        ...data 
      });
      
      if (response.data?.comanda) {
        console.log(`[comandaService] ✓ Comanda ID ${id} atualizada`);
        return response.data.comanda;
      }
      
      throw new Error(response.error || 'Resposta inválida do servidor');
    } catch (error) {
      console.error('[comandaService] Erro ao atualizar comanda:', error);
      throw error;
    }
  },

  /**
   * Deleta uma comanda
   */
  async deleteComanda(id: number): Promise<boolean> {
    try {
      console.log(`[comandaService] Deletando comanda ID ${id}...`);
      
      const response = await ipcService.send<{ success: boolean; message: string }>('delete-comanda', { id });
      
      if (response.data?.success) {
        console.log(`[comandaService] ? Comanda ID ${id} deletada`);
        return true;
      }
      
      throw new Error(response.error || response.data?.message || 'Erro ao deletar comanda');
    } catch (error) {
      console.error('[comandaService] Erro ao deletar comanda:', error);
      throw error;
    }
  },

  // ===== OPERAÇÕES POR ORIGEM =====

  /**
   * Abre comanda por cartão físico
   */
  async abrirPorCartao(numeroCartao: number, usuarioId: number): Promise<AbrirComandaResponse> {
    try {
      console.log(`[comandaService] Abrindo comanda pelo cartão #${numeroCartao}...`);
      
      const response = await ipcService.send<AbrirComandaResponse>('abrirComandaCartao', { 
        numeroCartao, 
        usuarioId 
      });
      
      if (response.success && response.data) {
        console.log(`[comandaService] ✓ Comanda aberta via cartão`);
        return response.data;
      }

      const err = new Error(response.error || 'Erro ao abrir comanda por cartão') as Error & { errorCode?: string };
      if (response.errorCode) err.errorCode = response.errorCode;
      throw err;
    } catch (error) {
      console.error('[comandaService] Erro ao abrir por cartão:', error);
      throw error;
    }
  },

  /**
   * Abre comanda por mesa
   */
  async abrirPorMesa(numeroMesa: number, usuarioId: number): Promise<AbrirComandaResponse> {
    try {
      console.log(`[comandaService] Abrindo comanda pela mesa #${numeroMesa}...`);
      
      const response = await ipcService.send<AbrirComandaResponse>('abrirComandaMesa', { 
        numeroMesa, 
        usuarioId 
      });
      
      if (response.success && response.data) {
        console.log(`[comandaService] ✓ Comanda aberta via mesa`);
        return response.data;
      }
      
      throw new Error(response.error || 'Erro ao abrir comanda por mesa');
    } catch (error) {
      console.error('[comandaService] Erro ao abrir por mesa:', error);
      throw error;
    }
  },

  /**
   * Abre comanda por QR Code
   */
  async abrirPorQrCode(codigoUnico: string, usuarioId: number): Promise<AbrirComandaResponse> {
    try {
      console.log(`[comandaService] Abrindo comanda pelo QR Code...`);
      
      const response = await ipcService.send<AbrirComandaResponse>('abrirComandaQrCode', { 
        codigoUnico, 
        usuarioId 
      });
      
      if (response.success && response.data) {
        console.log(`[comandaService] ✓ Comanda aberta via QR Code`);
        return response.data;
      }
      
      throw new Error(response.error || 'Erro ao abrir comanda por QR Code');
    } catch (error) {
      console.error('[comandaService] Erro ao abrir por QR Code:', error);
      throw error;
    }
  },

  /**
   * Fecha comanda (liberar)
   */
  async fecharComanda(params: FecharComandaParams): Promise<FecharComandaResponse> {
    try {
      console.log(`[comandaService] Fechando comanda...`);
      
      const response = await ipcService.send<FecharComandaResponse>('fecharComanda', params);
      
      if (response.success && response.data) {
        console.log(`[comandaService] ✓ Comanda fechada`);
        return response.data;
      }
      
      throw new Error(response.error || 'Erro ao fechar comanda');
    } catch (error) {
      console.error('[comandaService] Erro ao fechar comanda:', error);
      throw error;
    }
  },

  /**
   * Lista cartões disponíveis
   */
  async listarCartoesDisponiveis(): Promise<CartaoDisponivel[]> {
    try {
      console.log(`[comandaService] Listando cartões disponíveis...`);

      const response = await ipcService.send<{ cartoes: CartaoDisponivel[], total: number }>('listarCartoesDisponiveis', {});
      throwIfDbNotConfigured(response);

      if (response.success && response.data?.cartoes) {
        console.log(`[comandaService] ✓ ${response.data.total} cartões disponíveis`);
        return response.data.cartoes;
      }

      return [];
    } catch (error) {
      console.error('[comandaService] Erro ao listar cartões:', error);
      throw error;
    }
  },

  /**
   * Lista cartões em uso (bloqueados)
   * @param usuarioId Se informado, filtra apenas os cartões bloqueados por este usuário
   */
  async listarCartoesEmUso(usuarioId?: number): Promise<CartaoEmUso[]> {
    try {
      console.log(`[comandaService] Listando cartões em uso... (usuarioId: ${usuarioId ?? 'todos'})`);

      const payload = usuarioId ? { usuarioId } : {};
      const response = await ipcService.send<{ cartoes: any[], total: number }>('listarCartoesEmUso', payload);
      throwIfDbNotConfigured(response);

      console.log('[comandaService] Resposta listarCartoesEmUso:', response);

      if (response.success && response.data?.cartoes) {
        console.log(`[comandaService] ✓ ${response.data.total} cartões em uso`);
        console.log('[comandaService] Cartões brutos:', response.data.cartoes);

        // Normalizar dados - backend pode retornar com PascalCase ou camelCase
        const cartoesNormalizados = response.data.cartoes.map((c: any) => ({
          id: c.id ?? c.Id,
          numeroCartao: c.numeroCartao ?? c.NumeroCartao,
          codigoBarras: c.codigoBarras ?? c.CodigoBarras ?? '',
          descricao: c.descricao ?? c.Descricao,
          comandaId: c.comandaId ?? c.ComandaId,
          valorConsumo: c.valorConsumo ?? c.ValorConsumo ?? 0,
          horaBloqueio: c.horaBloqueio ?? c.HoraBloqueio,
          bloqueadoPor: c.bloqueadoPor ?? c.BloqueadoPor,
          tempoEmUsoMinutos: c.tempoEmUsoMinutos ?? c.TempoEmUsoMinutos ?? 0,
          status: (c.status ?? c.Status ?? 'BLOQUEADA') as 'BLOQUEADA' | 'LIBERADA'
        }));

        console.log('[comandaService] Cartões normalizados:', cartoesNormalizados);
        return cartoesNormalizados;
      }

      return [];
    } catch (error) {
      console.error('[comandaService] Erro ao listar cartões em uso:', error);
      throw error;
    }
  },

  /**
   * Lista todas as comandas (bloqueadas e liberadas) ordenadas por número
   */
  async listarTodasComandas(): Promise<{ comandas: CartaoEmUso[], total: number, bloqueadas: number, liberadas: number }> {
    try {
      console.log(`[comandaService] Listando todas as comandas...`);

      const response = await ipcService.send<{ comandas: any[], total: number, bloqueadas: number, liberadas: number }>('listarTodasComandas', {});
      throwIfDbNotConfigured(response);

      console.log('[comandaService] Resposta listarTodasComandas:', response);

      if (response.success && response.data?.comandas) {
        console.log(`[comandaService] ✓ ${response.data.total} comandas (${response.data.bloqueadas} bloqueadas, ${response.data.liberadas} liberadas)`);

        // Normalizar dados - backend pode retornar com PascalCase ou camelCase
        const comandasNormalizadas = response.data.comandas.map((c: any) => ({
          id: c.id ?? c.Id,
          numeroCartao: c.numeroCartao ?? c.NumeroCartao,
          codigoBarras: c.codigoBarras ?? c.CodigoBarras ?? '',
          descricao: c.descricao ?? c.Descricao,
          comandaId: c.comandaId ?? c.ComandaId,
          valorConsumo: c.valorConsumo ?? c.ValorConsumo ?? 0,
          horaBloqueio: c.horaBloqueio ?? c.HoraBloqueio,
          bloqueadoPor: c.bloqueadoPor ?? c.BloqueadoPor,
          tempoEmUsoMinutos: c.tempoEmUsoMinutos ?? c.TempoEmUsoMinutos ?? 0,
          status: c.status ?? c.Status ?? 'LIBERADA'
        }));

        return {
          comandas: comandasNormalizadas,
          total: response.data.total,
          bloqueadas: response.data.bloqueadas,
          liberadas: response.data.liberadas
        };
      }

      return { comandas: [], total: 0, bloqueadas: 0, liberadas: 0 };
    } catch (error) {
      console.error('[comandaService] Erro ao listar todas as comandas:', error);
      throw error;
    }
  },

  /**
   * Lista mesas disponíveis
   */
  async listarMesasDisponiveis(): Promise<MesaDisponivel[]> {
    try {
      console.log(`[comandaService] Listando mesas disponíveis...`);
      
      const response = await ipcService.send<{ mesas: MesaDisponivel[], total: number }>('listarMesasDisponiveis', {});
      throwIfDbNotConfigured(response);

      if (response.success && response.data?.mesas) {
        console.log(`[comandaService] ✓ ${response.data.total} mesas disponíveis`);
        return response.data.mesas;
      }
      
      return [];
    } catch (error) {
      console.error('[comandaService] Erro ao listar mesas:', error);
      throw error;
    }
  },

  /**
   * Consulta comanda por cartão
   */
  async consultarPorCartao(numeroCartao: number): Promise<ConsultaComandaResponse | null> {
    console.log('[comandaService] consultarPorCartao CHAMADO!');
    console.log('[comandaService] numeroCartao:', numeroCartao);

    try {
      const response = await ipcService.send<ConsultaComandaResponse>('consultarComandaCartao', { numeroCartao });

      console.log('[comandaService] Resposta IPC:', response);
      console.log('[comandaService] success:', response.success);
      console.log('[comandaService] data:', response.data);
      console.log('[comandaService] error:', response.error);

      if (response.success && response.data) {
        console.log('[comandaService] Retornando DATA:', response.data);
        return response.data;
      }

      console.log('[comandaService] Retornando NULL');
      return null;
    } catch (error) {
      console.error('[comandaService] ERRO:', error);
      throw error;
    }
  },

  /**
   * Consulta comanda por mesa
   */
  async consultarPorMesa(numeroMesa: number): Promise<ConsultaComandaResponse | null> {
    try {
      const response = await ipcService.send<ConsultaComandaResponse>('consultarComandaMesa', { numeroMesa });
      
      if (response.success && response.data) {
        return response.data;
      }
      
      return null;
    } catch (error) {
      console.error('[comandaService] Erro ao consultar por mesa:', error);
      throw error;
    }
  },

  /**
   * Gera e salva o XML da comanda na pasta configurada.
   * evento: 'C' = Bloqueado (entrada), 'L' = Liberado (saída)
   * rollback: se fornecido, reverte a operação no banco caso o XML falhe definitivamente.
   * Retorna { success, rolledBack, errorCode } — nunca lança.
   */
  async saveComandaXml(
    numeroComanda: number,
    evento: 'C' | 'L',
    rollback?: { rollbackNumeroCartao: number; rollbackUsuarioId: number; rollbackOperacao: 'bloqueio' | 'liberacao' }
  ): Promise<{ success: boolean; rolledBack: boolean; errorCode?: string; error?: string }> {
    try {
      const payload: Record<string, unknown> = { numeroComanda, evento, ...rollback };
      const response = await ipcService.send<{ fileName: string; skipped?: boolean }>(
        'save-comanda-xml',
        payload
      );
      if (response.success) {
        console.log(`[comandaService] XML salvo: ${response.data?.fileName ?? '(skipped)'}`);
        return { success: true, rolledBack: false };
      }
      const errorCode = (response as any).errorCode as string | undefined;
      const rolledBack = errorCode?.includes('ROLLED_BACK') ?? false;
      console.warn(`[comandaService] XML não gerado (${errorCode}): ${response.error}`);
      return { success: false, rolledBack, errorCode, error: response.error };
    } catch (error) {
      console.warn('[comandaService] Erro ao gerar XML:', error);
      return { success: false, rolledBack: false, error: error instanceof Error ? error.message : 'Erro desconhecido' };
    }
  },

  /**
   * Consulta comanda por QR Code
   */
  async consultarPorQrCode(codigoUnico: string): Promise<ConsultaComandaResponse | null> {
    try {
      const response = await ipcService.send<ConsultaComandaResponse>('consultarComandaQrCode', { codigoUnico });
      
      if (response.success && response.data) {
        return response.data;
      }
      
      return null;
    } catch (error) {
      console.error('[comandaService] Erro ao consultar por QR Code:', error);
      throw error;
    }
  }
};

// ===== TIPOS PARA OPERAÇÕES POR ORIGEM =====

export interface CartaoDisponivel {
  id: number;
  numeroCartao: number;
  codigoBarras: string;
  descricao?: string;
  comandaId: number;
}

export interface MesaDisponivel {
  id: number;
  identificador: string;
  numeroMesa: number;
  setor?: string;
  capacidade: number;
  descricao?: string;
  comandaId: number;
}

export interface AbrirComandaResponse {
  usoId: number;
  mensagem: string;
  cartao?: CartaoDisponivel;
  mesa?: MesaDisponivel;
  qrCode?: {
    id: number;
    codigoUnico: string;
    urlAcesso: string;
    tipo: string;
    comandaId: number;
    totalEscaneamentos: number;
  };
}

export interface FecharComandaParams {
  usuarioId: number;
  valorConsumo?: number;
  tipoOrigem: 'cartao' | 'mesa' | 'qrcode' | 'id';
  numeroCartao?: number;
  numeroMesa?: number;
  codigoUnico?: string;
  comandaId?: number;
}

export interface FecharComandaResponse {
  comandaId: number;
  valorConsumo: number;
  mensagem: string;
}

export interface CartaoEmUso {
  id: number;
  numeroCartao: number;
  codigoBarras: string;
  descricao?: string;
  comandaId: number;
  valorConsumo: number;
  horaBloqueio?: string;
  bloqueadoPor?: string;
  tempoEmUsoMinutos: number;
  status: 'BLOQUEADA' | 'LIBERADA';
}

export interface ConsultaComandaResponse {
  cartao?: CartaoDisponivel;
  mesa?: MesaDisponivel;
  qrCode?: {
    id: number;
    codigoUnico: string;
    urlAcesso: string;
    tipo: string;
    tokenSessao?: string;
    expiraEm?: string;
    usoUnico: boolean;
    ativo: boolean;
    totalEscaneamentos: number;
    ultimoEscaneamento?: string;
    comandaId: number;
    estaValido: boolean;
  };
  comanda?: {
    id: number;
    numero: number;
    statusAtual: string;
    valorConsumo?: number;
    criadoEm?: string;
    atualizadoEm?: string;
  };
  jaLiberada?: boolean;
  mensagem?: string;
}
