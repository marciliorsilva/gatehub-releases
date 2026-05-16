import { AlertTriangle, Clock, Download, RefreshCw, X } from 'lucide-react';
import { useEffect, useMemo, useState } from 'react';
import { useAuth } from '../../app/contexts';
import { appUpdateService, type AppUpdateCheckResult } from '../../features/dashboard/services/appUpdateService';

type NoticeStatus = 'idle' | 'checking' | 'downloading' | 'applying' | 'error';

interface Props {
  /**
   * When true (default), the notice is only visible to ADMIN_MASTER.
   * Set to false to show to all users (terminals, login screen).
   */
  restrictToAdminMaster?: boolean;
}

export function UpdateNotice({ restrictToAdminMaster = true }: Props) {
  const { user } = useAuth();
  const [update, setUpdate] = useState<AppUpdateCheckResult | null>(null);
  const [status, setStatus] = useState<NoticeStatus>('idle');
  const [message, setMessage] = useState<string | null>(null);
  const [dismissedVersion, setDismissedVersion] = useState<string | null>(null);

  const role = user?.role || '';
  const isAdminMaster = role === 'ADMIN_MASTER';
  const canInstall = isAdminMaster;

  const shouldCheck = !restrictToAdminMaster || isAdminMaster;

  const shouldShow = useMemo(() => {
    if (!shouldCheck || !update?.isInstalled || !update.updateAvailable) {
      return false;
    }
    if (update.checkFailed && !update.isMandatory) {
      return false;
    }
    if (update.isMandatory) {
      return true;
    }
    return update.targetVersion !== dismissedVersion;
  }, [dismissedVersion, shouldCheck, update]);

  useEffect(() => {
    if (!shouldCheck) return;

    let cancelled = false;

    const checkInBackground = async () => {
      try {
        setStatus('checking');
        const result = await appUpdateService.checkForUpdates(role);
        if (!cancelled) {
          setUpdate(result);
          setMessage(result.checkFailed ? result.message : null);
          setStatus('idle');
        }
      } catch (error) {
        if (!cancelled) {
          setMessage(error instanceof Error ? error.message : 'Não foi possível verificar atualizações agora.');
          setStatus('error');
        }
      }
    };

    checkInBackground();
    const interval = window.setInterval(checkInBackground, 6 * 60 * 60 * 1000);

    return () => {
      cancelled = true;
      window.clearInterval(interval);
    };
  }, [shouldCheck, role]);

  const installNow = async () => {
    if (!canInstall || !update?.updateAvailable) return;

    const confirmed = window.confirm(
      `Baixar e instalar a atualização ${update.targetVersion || ''}? A aplicação será reiniciada após a preparação.`
    );
    if (!confirmed) return;

    try {
      setStatus('downloading');
      setMessage('Baixando atualização...');
      await appUpdateService.downloadUpdate(role);

      const restartConfirmed = window.confirm(
        'A atualização foi baixada. Reiniciar agora para aplicar? Os serviços em segundo plano serão encerrados com segurança.'
      );
      if (!restartConfirmed) {
        setStatus('idle');
        setMessage('Atualização baixada. Reinicie pelo botão de atualização quando estiver pronto.');
        return;
      }

      setStatus('applying');
      setMessage('Aplicando atualização e reiniciando...');
      await appUpdateService.applyUpdate(role);
    } catch (error) {
      setStatus('error');
      setMessage(error instanceof Error ? error.message : 'Não foi possível aplicar a atualização.');
    }
  };

  if (!shouldShow || !update) return null;

  const version = update.targetVersion || 'nova versão';
  const daysText =
    update.daysRemaining === undefined
      ? null
      : update.daysRemaining === 0
        ? 'Prazo expirado'
        : `${update.daysRemaining} dia${update.daysRemaining === 1 ? '' : 's'} restante${update.daysRemaining === 1 ? '' : 's'}`;

  if (update.isMandatory) {
    return (
      <div className="fixed inset-0 z-[10000] flex items-center justify-center bg-dark-950/70 px-6">
        <div className="w-full max-w-lg rounded-lg bg-white p-6 shadow-2xl animate-scale-in">
          <div className="flex items-start gap-4">
            <div className="flex h-12 w-12 flex-shrink-0 items-center justify-center rounded-lg bg-warning-100 text-warning-700">
              <AlertTriangle className="h-6 w-6" />
            </div>
            <div>
              <h2 className="text-xl font-bold text-dark-900">Atualização obrigatória disponível</h2>
              <p className="mt-2 text-sm text-dark-600">
                Para continuar usando o sistema, atualize agora. Versão {version} disponível para instalação.
              </p>
              {!canInstall && (
                <p className="mt-2 text-sm text-dark-500">
                  Informe ao administrador do sistema para realizar a atualização.
                </p>
              )}
              {message && <p className="mt-3 rounded-md bg-error-50 p-3 text-sm text-error-700">{message}</p>}
            </div>
          </div>

          <div className="mt-6 flex justify-end gap-3">
            <button
              type="button"
              onClick={() => appUpdateService.closeApplication()}
              className="rounded-md border border-dark-200 px-4 py-2 text-sm font-semibold text-dark-700 transition hover:bg-dark-50"
            >
              Fechar sistema
            </button>
            {canInstall && (
              <button
                type="button"
                onClick={installNow}
                disabled={status === 'downloading' || status === 'applying'}
                className="inline-flex items-center gap-2 rounded-md bg-primary-600 px-4 py-2 text-sm font-semibold text-white transition hover:bg-primary-700 disabled:cursor-not-allowed disabled:opacity-60"
              >
                <RefreshCw className={`h-4 w-4 ${status === 'downloading' || status === 'applying' ? 'animate-spin' : ''}`} />
                {status === 'downloading' ? 'Baixando...' : status === 'applying' ? 'Aplicando...' : 'Atualizar agora'}
              </button>
            )}
          </div>
        </div>
      </div>
    );
  }

  return (
    <div className="border-b border-primary-200 bg-primary-50 px-6 py-3 text-primary-900">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div className="flex items-center gap-3">
          <div className="flex h-9 w-9 items-center justify-center rounded-lg bg-primary-100">
            <Download className="h-4 w-4 text-primary-700" />
          </div>
          <div>
            <p className="text-sm font-semibold">Nova atualização disponível</p>
            <p className="text-xs text-primary-700">
              Versão {version} disponível para instalação.
              {daysText ? ` ${daysText}.` : ''}
              {!canInstall ? ' Informe ao administrador.' : ''}
            </p>
          </div>
        </div>

        <div className="flex items-center gap-2">
          {daysText && (
            <span className="hidden items-center gap-1 text-xs font-medium text-primary-700 md:inline-flex">
              <Clock className="h-3.5 w-3.5" />
              {daysText}
            </span>
          )}
          {canInstall && (
            <button
              type="button"
              onClick={installNow}
              disabled={status === 'downloading' || status === 'applying'}
              className="rounded-md bg-primary-600 px-3 py-1.5 text-xs font-semibold text-white transition hover:bg-primary-700 disabled:cursor-not-allowed disabled:opacity-60"
            >
              {status === 'downloading' ? 'Baixando...' : status === 'applying' ? 'Aplicando...' : 'Atualizar agora'}
            </button>
          )}
          <button
            type="button"
            onClick={() => setDismissedVersion(update.targetVersion || null)}
            className="rounded-md border border-primary-200 px-3 py-1.5 text-xs font-semibold text-primary-800 transition hover:bg-primary-100"
          >
            Lembrar depois
          </button>
          <button
            type="button"
            onClick={() => setDismissedVersion(update.targetVersion || null)}
            className="rounded-md p-1.5 text-primary-700 transition hover:bg-primary-100"
            title="Ocultar aviso"
          >
            <X className="h-4 w-4" />
          </button>
        </div>
      </div>
      {message && <p className="mt-2 text-xs text-primary-700">{message}</p>}
    </div>
  );
}
