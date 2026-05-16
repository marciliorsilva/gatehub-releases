import { ipcService } from './ipc.service';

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
  async checkForUpdates(): Promise<AppUpdateCheckResult> {
    const response = await ipcService.send<AppUpdateCheckResult>('checkAppUpdate', {}, 120000);
    if (!response.success || !response.data) {
      throw new Error(response.error || 'Erro ao verificar atualização');
    }

    return response.data;
  },

  async downloadUpdate(): Promise<void> {
    const response = await ipcService.send('downloadAppUpdate', {}, 10 * 60 * 1000);
    if (!response.success) {
      throw new Error(response.error || 'Erro ao baixar atualização');
    }
  },

  async applyUpdate(): Promise<void> {
    const response = await ipcService.send('applyAppUpdate', {}, 10 * 60 * 1000);
    if (!response.success) {
      throw new Error(response.error || 'Erro ao aplicar atualização');
    }
  },

  async closeApplication(): Promise<void> {
    await ipcService.send('close-application', undefined, 5000);
  },
};
