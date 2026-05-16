import { AlertCircle, CheckCircle, Download, Info, RefreshCw, RotateCw } from 'lucide-react';
import { useState } from 'react';
import { useAuth } from '../../../app/contexts/AuthContext';
import { appUpdateService, type AppUpdateCheckResult } from '../services/appUpdateService';

type Message = {
  type: 'success' | 'error' | 'info';
  text: string;
};

export function AtualizacaoSistema() {
  const { user } = useAuth();
  const [checking, setChecking] = useState(false);
  const [downloading, setDownloading] = useState(false);
  const [applying, setApplying] = useState(false);
  const [result, setResult] = useState<AppUpdateCheckResult | null>(null);
  const [downloaded, setDownloaded] = useState(false);
  const [message, setMessage] = useState<Message | null>(null);

  const role = user?.role || '';
  const isAdminMaster = role === 'ADMIN_MASTER';
  const isAdmin = isAdminMaster || role === 'ADMIN';

  const handleCheck = async () => {
    if (!isAdmin) return;

    try {
      setChecking(true);
      setDownloaded(false);
      setMessage(null);

      const update = await appUpdateService.checkForUpdates(role);
      setResult(update);

      if (!update.isInstalled) {
        setMessage({
          type: 'info',
          text: 'A checagem online só fica ativa em uma instalação empacotada pelo Velopack.',
        });
        return;
      }

      if (!update.updateAvailable) {
        setMessage({ type: 'success', text: 'Você já está na versão mais recente.' });
        return;
      }

      setMessage({
        type: 'info',
        text: `Atualização disponível: versão ${update.targetVersion || 'não informada'}.`,
      });
    } catch (error) {
      setMessage({
        type: 'error',
        text: error instanceof Error ? error.message : 'Erro ao verificar atualização.',
      });
    } finally {
      setChecking(false);
    }
  };

  const handleDownload = async () => {
    if (!result?.updateAvailable || !isAdmin) return;

    const confirmed = window.confirm(
      `Baixar a atualização ${result.targetVersion || ''}? A aplicação ainda não será reiniciada.`
    );
    if (!confirmed) return;

    try {
      setDownloading(true);
      setMessage(null);
      await appUpdateService.downloadUpdate(role);
      setDownloaded(true);
      setMessage({
        type: 'success',
        text: 'Atualização baixada. Confirme o reinício para aplicar.',
      });
    } catch (error) {
      setMessage({
        type: 'error',
        text: error instanceof Error ? error.message : 'Erro ao baixar atualização.',
      });
    } finally {
      setDownloading(false);
    }
  };

  const handleApply = async () => {
    if (!downloaded || !isAdmin) return;

    const confirmed = window.confirm(
      'A aplicação vai encerrar os serviços em segundo plano, aplicar a atualização e reiniciar. Continuar?'
    );
    if (!confirmed) return;

    try {
      setApplying(true);
      setMessage({
        type: 'info',
        text: 'Preparando encerramento seguro e aplicação da atualização...',
      });
      await appUpdateService.applyUpdate(role);
    } catch (error) {
      setMessage({
        type: 'error',
        text: error instanceof Error ? error.message : 'Erro ao aplicar atualização.',
      });
      setApplying(false);
    }
  };

  if (!isAdmin) {
    return null;
  }

  const packageSizeMb = result?.packageSizeBytes
    ? `${(result.packageSizeBytes / 1024 / 1024).toFixed(1)} MB`
    : null;

  return (
    <div className="p-6">
      <div className="mb-6">
        <h3 className="text-xl font-semibold text-gray-800 mb-2">Atualização online</h3>
        <p className="text-gray-600 text-sm">
          Verifique manualmente se existe uma nova versão publicada para este cliente.
        </p>
      </div>

      {message && (
        <div className={`mb-6 rounded-lg border p-4 flex items-start gap-3 ${
          message.type === 'success'
            ? 'border-success-200 bg-success-50'
            : message.type === 'error'
              ? 'border-error-200 bg-error-50'
              : 'border-primary-200 bg-primary-50'
        }`}>
          {message.type === 'success' ? (
            <CheckCircle className="mt-0.5 h-5 w-5 flex-shrink-0 text-success-600" />
          ) : message.type === 'error' ? (
            <AlertCircle className="mt-0.5 h-5 w-5 flex-shrink-0 text-error-600" />
          ) : (
            <Info className="mt-0.5 h-5 w-5 flex-shrink-0 text-primary-600" />
          )}
          <p className={`text-sm font-medium ${
            message.type === 'success'
              ? 'text-success-800'
              : message.type === 'error'
                ? 'text-error-800'
                : 'text-primary-800'
          }`}>
            {message.text}
          </p>
        </div>
      )}

      <div className="rounded-lg border border-gray-200 bg-white p-5">
        <div className="grid gap-4 md:grid-cols-2">
          <div>
            <p className="text-xs font-semibold uppercase text-gray-500">Versão instalada</p>
            <p className="mt-1 text-2xl font-semibold text-gray-900">
              {result?.currentVersion || 'Não verificada'}
            </p>
          </div>

          <div>
            <p className="text-xs font-semibold uppercase text-gray-500">Versão disponível</p>
            <p className="mt-1 text-2xl font-semibold text-gray-900">
              {result?.targetVersion || 'Nenhuma'}
            </p>
          </div>
        </div>

        <div className="mt-4 rounded-md bg-gray-50 p-3 text-xs text-gray-600">
          Atualizações fornecidas automaticamente pelo sistema.
        </div>

        {result?.updateAvailable && (
          <div className="mt-4 rounded-md border border-primary-100 bg-primary-50 p-4">
            <p className="text-sm font-semibold text-primary-800">Atualização encontrada</p>
            <div className="mt-2 space-y-1 text-sm text-primary-700">
              {result.packageFileName && <p>Pacote: {result.packageFileName}</p>}
              {packageSizeMb && <p>Tamanho: {packageSizeMb}</p>}
            </div>
          </div>
        )}

        <div className="mt-6 flex flex-wrap gap-3">
          <button
            type="button"
            onClick={handleCheck}
            disabled={checking || downloading || applying}
            className="inline-flex items-center gap-2 rounded-lg bg-primary-600 px-4 py-2.5 text-sm font-medium text-white transition hover:bg-primary-700 disabled:cursor-not-allowed disabled:opacity-60"
          >
            <RefreshCw className={`h-4 w-4 ${checking ? 'animate-spin' : ''}`} />
            <span>{checking ? 'Verificando...' : 'Verificar atualização'}</span>
          </button>

          {result?.updateAvailable && (
            <button
              type="button"
              onClick={handleDownload}
              disabled={checking || downloading || applying || downloaded}
              className="inline-flex items-center gap-2 rounded-lg bg-dark-800 px-4 py-2.5 text-sm font-medium text-white transition hover:bg-dark-900 disabled:cursor-not-allowed disabled:opacity-60"
            >
              <Download className="h-4 w-4" />
              <span>{downloaded ? 'Atualização baixada' : downloading ? 'Baixando...' : 'Baixar e instalar'}</span>
            </button>
          )}

          {downloaded && (
            <button
              type="button"
              onClick={handleApply}
              disabled={applying}
              className="inline-flex items-center gap-2 rounded-lg bg-success-600 px-4 py-2.5 text-sm font-medium text-white transition hover:bg-success-700 disabled:cursor-not-allowed disabled:opacity-60"
            >
              <RotateCw className={`h-4 w-4 ${applying ? 'animate-spin' : ''}`} />
              <span>{applying ? 'Aplicando...' : 'Reiniciar e aplicar'}</span>
            </button>
          )}
        </div>
      </div>
    </div>
  );
}
