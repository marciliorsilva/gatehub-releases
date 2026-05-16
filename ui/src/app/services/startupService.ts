import { ipcService } from '../../shared/services/ipc.service';

export type StartupNextScreen = 'license' | 'setupDatabase' | 'login';

export interface ApplicationStartupStatus {
  licenseValid: boolean;
  licenseRequired: boolean;
  licenseStatus?: string;
  licenseMessage?: string;
  databaseConfigured: boolean;
  setupCompleted: boolean;
  databaseReachable: boolean;
  databaseState?: string;
  databaseMessage?: string;
  databaseTechnicalDetail?: string;
  nextScreen: StartupNextScreen;
}

export async function getApplicationStartupStatus(): Promise<ApplicationStartupStatus> {
  const response = await ipcService.send<ApplicationStartupStatus>('getApplicationStartupStatus');

  if (!response.success || !response.data) {
    throw new Error(response.error || 'Erro ao verificar inicialização da aplicação');
  }

  return response.data;
}
