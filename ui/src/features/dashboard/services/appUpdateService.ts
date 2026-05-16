import { ipcService } from '../../../shared/services/ipc.service';

export interface AppUpdateCheckResult {
  isInstalled: boolean;
  updateAvailable: boolean;
  checkFailed: boolean;
  currentVersion: string;
  targetVersion?: string;
  packageFileName?: string;
  packageSizeBytes?: number;
  releaseNotesMarkdown?: string;
  updateDetectedAt?: string;
  updateDeadline?: string;
  isMandatory: boolean;
  daysRemaining?: number;
  sourceUrl: string;
  message: string;
}

export const appUpdateService = {
  async checkForUpdates(role: string): Promise<AppUpdateCheckResult> {
    const response = await ipcService.send<AppUpdateCheckResult>('checkAppUpdate', { role }, 120000);
    if (!response.success || !response.data) {
      throw new Error(response.error || 'Erro ao verificar atualização');
    }

    return response.data;
  },

  async downloadUpdate(role: string): Promise<void> {
    const response = await ipcService.send('downloadAppUpdate', { role }, 10 * 60 * 1000);
    if (!response.success) {
      throw new Error(response.error || 'Erro ao baixar atualização');
    }
  },

  async applyUpdate(role: string): Promise<void> {
    const response = await ipcService.send('applyAppUpdate', { role }, 10 * 60 * 1000);
    if (!response.success) {
      throw new Error(response.error || 'Erro ao aplicar atualização');
    }
  },

  async closeApplication(): Promise<void> {
    await ipcService.send('close-application', undefined, 5000);
  },
};
