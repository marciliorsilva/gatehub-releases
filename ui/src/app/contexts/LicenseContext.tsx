/**
 * LicenseContext — gerencia o estado de licenciamento da aplicação.
 *
 * Fluxo:
 * 1. Ao montar, chama checkLicense() automaticamente.
 * 2. Componentes consomem `isLicensed` para decidir se avançam.
 * 3. A tela de ativação chama activateLicense(serial).
 */

import { createContext, useContext, useState, useEffect, ReactNode } from 'react';
import { licenseService, LicenseStatus, ActivateResult } from '../../features/license/services/licenseService';

// ============================================================
//  Tipos do contexto
// ============================================================

interface LicenseContextType {
  licenseStatus: LicenseStatus | null;
  isChecking:    boolean;
  isLicensed:    boolean;
  checkLicense:  () => Promise<LicenseStatus>;
  activateLicense: (serial: string) => Promise<ActivateResult>;
}

// ============================================================
//  Contexto
// ============================================================

const LicenseContext = createContext<LicenseContextType | null>(null);

export function LicenseProvider({ children }: { children: ReactNode }) {
  const [licenseStatus, setLicenseStatus] = useState<LicenseStatus | null>(null);
  const [isChecking, setIsChecking]       = useState(true);

  const checkLicense = async (): Promise<LicenseStatus> => {
    setIsChecking(true);
    try {
      const status = await licenseService.checkLicense();
      setLicenseStatus(status);
      return status;
    } catch {
      const fallbackStatus: LicenseStatus = {
        isLicensed: false,
        status: 'network_error',
        message: 'Erro ao verificar licença.',
      };
      setLicenseStatus(fallbackStatus);
      return fallbackStatus;
    } finally {
      setIsChecking(false);
    }
  };

  const activateLicense = async (serial: string): Promise<ActivateResult> => {
    const result = await licenseService.activateLicense(serial);
    if (result.success) {
      setLicenseStatus({
        isLicensed:      true,
        status:          'valid',
        serial:          result.serial,
        expirationDate:  result.expirationDate,
        machineId:       result.machineId,
        dashboardEnabled: result.dashboardEnabled ?? false,
        blocked:         result.blocked ?? false,
        offlineGraceDays: result.offlineGraceDays,
        entitlements:    result.entitlements,
        updatePolicy:    result.updatePolicy,
      });
    }
    return result;
  };

  // Verificação automática ao montar
  useEffect(() => {
    checkLicense();
  }, []); // eslint-disable-line react-hooks/exhaustive-deps

  // Revalidação periódica a cada 12 horas enquanto o app estiver aberto
  useEffect(() => {
    const TWELVE_HOURS_MS = 12 * 60 * 60 * 1000;
    const interval = setInterval(() => {
      checkLicense();
    }, TWELVE_HOURS_MS);
    return () => clearInterval(interval);
  }, []); // eslint-disable-line react-hooks/exhaustive-deps

  return (
    <LicenseContext.Provider
      value={{
        licenseStatus,
        isChecking,
        isLicensed: licenseStatus?.isLicensed ?? false,
        checkLicense,
        activateLicense,
      }}
    >
      {children}
    </LicenseContext.Provider>
  );
}

export function useLicense() {
  const ctx = useContext(LicenseContext);
  if (!ctx) throw new Error('useLicense deve ser usado dentro de <LicenseProvider>');
  return ctx;
}
