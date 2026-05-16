import { ipcService } from '../../../shared/services/ipc.service';

// ============================================================
//  Tipos
// ============================================================

export type LicenseStatusCode =
  | 'none'
  | 'valid'
  | 'valid_offline'
  | 'expired'
  | 'invalid'
  | 'blocked'
  | 'network_error';

export interface LicenseEntitlements {
  dashboardPremium: boolean;
  multiTerminal: boolean;
  xmlExport: boolean;
  adminAdvanced: boolean;
  updateEligible: boolean;
}

export interface LicenseUpdatePolicy {
  allowed: boolean;
  currentVersion?: string;
  latestVersion?: string;
  minimumSupportedVersion?: string;
  updateAvailable: boolean;
  updateRequired: boolean;
  reason?: string;
}

export interface LicenseStatus {
  isLicensed: boolean;
  status: LicenseStatusCode;
  message?: string;
  machineId?: string;
  serial?: string;
  expirationDate?: string;
  dashboardEnabled?: boolean;
  blocked?: boolean;
  offlineGraceDays?: number;
  entitlements?: LicenseEntitlements;
  updatePolicy?: LicenseUpdatePolicy;
}

export interface ActivateResult {
  success: boolean;
  serial?: string;
  machineId?: string;
  expirationDate?: string;
  dashboardEnabled?: boolean;
  blocked?: boolean;
  offlineGraceDays?: number;
  entitlements?: LicenseEntitlements;
  updatePolicy?: LicenseUpdatePolicy;
  message?: string;
}

// ============================================================
//  Serviço
// ============================================================

export const licenseService = {
  /**
   * Verifica o status atual da licença via IPC.
   * O backend tenta validar remotamente e aplica grace period se offline.
   */
  async checkLicense(): Promise<LicenseStatus> {
    try {
      const res = await ipcService.send<LicenseStatus>('checkLicense');
      if (res.success && res.data) return res.data;
      return { isLicensed: false, status: 'none', message: res.error ?? 'Erro ao verificar licença.' };
    } catch {
      return { isLicensed: false, status: 'network_error', message: 'Erro ao verificar licença.' };
    }
  },

  /**
   * Ativa uma licença pelo serial informado.
   * Persiste o token localmente em caso de sucesso.
   */
  async activateLicense(serial: string): Promise<ActivateResult> {
    try {
      const res = await ipcService.send<ActivateResult>('activateLicense', { serial });
      if (res.success && res.data) return { ...res.data, success: true };
      return { success: false, message: res.error ?? 'Erro ao ativar licença.' };
    } catch {
      return { success: false, message: 'Erro inesperado ao ativar licença.' };
    }
  },
};
