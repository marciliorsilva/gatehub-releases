import { ipcService } from '../../shared/services/ipc.service';

export interface LocalDbDependencyStatus {
  databaseMode?: 'LOCAL' | 'REDE' | 'NAO_CONFIGURADO';
  localDbRequired?: boolean;
  installed: boolean;
  localDbInstalled?: boolean;
  success?: boolean;
  canContinue?: boolean;
  message: string;
  details?: {
    version: string;
    exePath: string;
    instances: string[];
  };
}

export interface StartupDependencyStatus {
  databaseMode: 'LOCAL' | 'REDE' | 'NAO_CONFIGURADO';
  localDbRequired: boolean;
  localDbInstalled: boolean;
  success: boolean;
  canContinue: boolean;
  message: string;
}

export async function checkSqlLocalDbDependency(): Promise<LocalDbDependencyStatus> {
  const response = await ipcService.send<LocalDbDependencyStatus>('checkLocalDb', undefined, 60000);

  if (!response.success || !response.data) {
    throw new Error(response.error || 'Não foi possível verificar o SQL LocalDB');
  }

  return response.data;
}

export async function installSqlLocalDbDependency(): Promise<LocalDbDependencyStatus> {
  const response = await ipcService.send<LocalDbDependencyStatus>('installLocalDb', undefined, 10 * 60 * 1000);

  if (!response.success || !response.data) {
    throw new Error(response.error || 'Não foi possível instalar o SQL LocalDB');
  }

  return response.data;
}

export async function checkStartupDependencies(): Promise<StartupDependencyStatus> {
  const response = await ipcService.send<StartupDependencyStatus>('checkStartupDependencies', undefined, 60000);

  if (!response.success || !response.data) {
    throw new Error(response.error || 'Não foi possível verificar dependências de inicialização');
  }

  return response.data;
}

export async function ensureStartupDependencies(): Promise<StartupDependencyStatus> {
  const response = await ipcService.send<StartupDependencyStatus>('ensureStartupDependencies', undefined, 10 * 60 * 1000);

  if (!response.success || !response.data) {
    throw new Error(response.error || 'Não foi possível preparar dependências de inicialização');
  }

  return response.data;
}
