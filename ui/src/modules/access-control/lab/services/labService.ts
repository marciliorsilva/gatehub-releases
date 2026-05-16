import { ipcService } from '../../../../shared/services/ipc.service';
import type { TraceEventsResult, LabStatus, ServerStatus, ConnectionParams, XmlEventsResult, Controladora, BoardStatusResult } from '../types';

// =============================================================================
// Lab Mode Service — wrapper IPC para diagnóstico da placa SEC (multi-sessão)
// Todos os métodos que operam sobre uma controladora específica recebem controllerId.
// =============================================================================

export interface TraceFilters {
  protocol?:  string;
  direction?: string;
  limit?:     number;
}

export const labService = {
  // -------------------------------------------------------------------------
  // Status e ativação (por controladora)
  // -------------------------------------------------------------------------

  async getStatus(controllerId: string): Promise<LabStatus> {
    const r = await ipcService.send<LabStatus>('ac-lab-status', { controllerId });
    if (!r.success) throw new Error(r.error ?? 'Erro ao obter status do Lab Mode');
    return r.data!;
  },

  async enable(controllerId: string): Promise<LabStatus> {
    const r = await ipcService.send<LabStatus>('ac-lab-enable', { controllerId });
    if (!r.success) throw new Error(r.error ?? 'Erro ao ativar Lab Mode');
    return r.data!;
  },

  async disable(controllerId: string): Promise<LabStatus> {
    const r = await ipcService.send<LabStatus>('ac-lab-disable', { controllerId });
    if (!r.success) throw new Error(r.error ?? 'Erro ao desativar Lab Mode');
    return r.data!;
  },

  // -------------------------------------------------------------------------
  // Eventos de trace (por controladora)
  // -------------------------------------------------------------------------

  async getEvents(controllerId: string, filters?: TraceFilters): Promise<TraceEventsResult> {
    const r = await ipcService.send<TraceEventsResult>('ac-lab-get-events', { controllerId, ...(filters ?? {}) });
    if (!r.success) throw new Error(r.error ?? 'Erro ao buscar eventos de trace');
    return r.data!;
  },

  async clearEvents(controllerId: string): Promise<void> {
    const r = await ipcService.send<void>('ac-lab-clear', { controllerId });
    if (!r.success) throw new Error(r.error ?? 'Erro ao limpar eventos');
  },

  // -------------------------------------------------------------------------
  // Servidor persistente por controladora (conectar_hold_watch)
  // -------------------------------------------------------------------------

  async startServer(controllerId: string, params: ConnectionParams): Promise<ServerStatus> {
    const r = await ipcService.send<ServerStatus>('ac-server-start', { controllerId, ...params });
    if (!r.success) throw new Error(r.error ?? 'Erro ao iniciar servidor');
    return r.data!;
  },

  async stopServer(controllerId: string): Promise<ServerStatus> {
    const r = await ipcService.send<ServerStatus>('ac-server-stop', { controllerId });
    if (!r.success) throw new Error(r.error ?? 'Erro ao parar servidor');
    return r.data!;
  },

  async getServerStatus(controllerId: string): Promise<ServerStatus> {
    const r = await ipcService.send<ServerStatus>('ac-server-status', { controllerId });
    if (!r.success) throw new Error(r.error ?? 'Erro ao obter status do servidor');
    return r.data!;
  },

  // -------------------------------------------------------------------------
  // Monitor de XML (por controladora)
  // -------------------------------------------------------------------------

  async getXmlEvents(controllerId: string): Promise<XmlEventsResult> {
    const r = await ipcService.send<XmlEventsResult>('ac-xml-get-events', { controllerId });
    if (!r.success) throw new Error(r.error ?? 'Erro ao buscar eventos de XML');
    return r.data!;
  },

  async clearXmlEvents(controllerId: string): Promise<void> {
    const r = await ipcService.send<void>('ac-xml-clear-events', { controllerId });
    if (!r.success) throw new Error(r.error ?? 'Erro ao limpar eventos de XML');
  },

  // -------------------------------------------------------------------------
  // CRUD de controladoras (persistência em banco)
  // -------------------------------------------------------------------------

  async listControladoras(): Promise<Controladora[]> {
    const r = await ipcService.send<Controladora[]>('ac-controladora-list', {});
    if (!r.success) throw new Error(r.error ?? 'Erro ao listar controladoras');
    return r.data ?? [];
  },

  async createControladora(c: Omit<Controladora, 'id'> & { id?: string }): Promise<Controladora> {
    const r = await ipcService.send<Controladora>('ac-controladora-create', c);
    if (!r.success) throw new Error(r.error ?? 'Erro ao criar controladora');
    return r.data!;
  },

  async updateControladora(c: Controladora): Promise<void> {
    const r = await ipcService.send<void>('ac-controladora-update', c);
    if (!r.success) throw new Error(r.error ?? 'Erro ao atualizar controladora');
  },

  async deleteControladora(id: string): Promise<void> {
    const r = await ipcService.send<void>('ac-controladora-delete', { id });
    if (!r.success) throw new Error(r.error ?? 'Erro ao excluir controladora');
  },

  // -------------------------------------------------------------------------
  // Integração de negócio
  // -------------------------------------------------------------------------

  async autoRegisterComanda(comanda: number): Promise<{ registered: boolean; alreadyExisted: boolean; statusAtual?: string | null }> {
    try {
      const r = await ipcService.send<{ registered: boolean; alreadyExisted: boolean; statusAtual?: string | null }>(
        'ac-comanda-auto-register', { comanda });
      return r.data ?? { registered: false, alreadyExisted: false };
    } catch {
      return { registered: false, alreadyExisted: false };
    }
  },

  async setEventAccessStatus(controllerId: string, traceEventId: number, accessStatus: string): Promise<void> {
    try {
      await ipcService.send<{ ok: boolean }>('ac-lab-set-event-status', { controllerId, traceEventId, accessStatus });
    } catch {
      // best-effort: silencia erros (não impede o fluxo principal)
    }
  },

  async updateXmlComandaStatus(comandaNumero: number, status: 'LIBERADA' | 'BLOQUEADA'): Promise<{ updated: boolean }> {
    try {
      const r = await ipcService.send<{ updated: boolean }>('ac-xml-update-status', { comandaNumero, status });
      return r.data ?? { updated: false };
    } catch {
      return { updated: false };
    }
  },

  // -------------------------------------------------------------------------
  // Controle de relé (UDP fire-and-forget)
  // -------------------------------------------------------------------------

  // -------------------------------------------------------------------------
  // Diagnóstico da placa (verificação sob demanda)
  // -------------------------------------------------------------------------

  async getBoardStatus(controllerId: string): Promise<BoardStatusResult> {
    const r = await ipcService.send<BoardStatusResult>('ac-get-board-status', { controllerId });
    if (!r.success) throw new Error(r.error ?? 'Erro ao consultar estado da placa');
    return r.data!;
  },

  async sendRelayCommand(
    controllerId: string,
    relay: 1 | 2,
    action: 'on' | 'off' | 'pulse',
    tempoRelay = 0,
  ): Promise<void> {
    const r = await ipcService.send<{ relay: number; action: string }>(
      'ac-relay-send',
      { controllerId, relay, action, tempoRelay },
    );
    if (!r.success) throw new Error(r.error ?? 'Erro ao enviar comando de relé');
  },

  // -------------------------------------------------------------------------
  // Configurações da aplicação (AppSettings)
  // -------------------------------------------------------------------------

  async getAppSetting(key: string): Promise<{ key: string; value: string }> {
    const r = await ipcService.send<{ key: string; value: string }>('get-app-setting', { key });
    if (!r.success) throw new Error(r.error ?? `Erro ao obter configuração "${key}"`);
    return r.data!;
  },

  async updateAppSetting(key: string, value: string): Promise<{ key: string; value: string; message: string }> {
    const r = await ipcService.send<{ key: string; value: string; message: string }>('update-app-setting', { key, value });
    if (!r.success) throw new Error(r.error ?? `Erro ao salvar configuração "${key}"`);
    return r.data!;
  },

  async selectFolder(currentPath?: string): Promise<{ path: string }> {
    const r = await ipcService.send<{ path: string }>('select-folder', currentPath ? { currentPath } : {});
    if (!r.success) throw new Error(r.error ?? 'Seleção cancelada');
    return r.data!;
  },
};
