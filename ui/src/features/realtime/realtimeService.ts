import { ipcService } from '../../shared/services/ipc.service';
import type { RealtimeStatusInfo } from './types';

export const realtimeService = {
  async getStatus(): Promise<RealtimeStatusInfo> {
    const response = await ipcService.send<RealtimeStatusInfo>('getRealtimeStatus', undefined, 5000);
    if (!response.success || !response.data) {
      throw new Error(response.error || 'Erro ao obter status realtime');
    }
    return response.data;
  },

  async start(): Promise<RealtimeStatusInfo> {
    const response = await ipcService.send<RealtimeStatusInfo>('startRealtime', undefined, 10000);
    if (!response.success || !response.data) {
      throw new Error(response.error || 'Erro ao iniciar realtime');
    }
    return response.data;
  },

  async stop(): Promise<RealtimeStatusInfo> {
    const response = await ipcService.send<RealtimeStatusInfo>('stopRealtime', undefined, 5000);
    if (!response.success || !response.data) {
      throw new Error(response.error || 'Erro ao parar realtime');
    }
    return response.data;
  },
};
