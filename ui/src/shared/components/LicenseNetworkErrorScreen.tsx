import { useState } from 'react';
import { RefreshCw, WifiOff } from 'lucide-react';
import { LicenseStatus } from '../../features/license/services/licenseService';

interface LicenseNetworkErrorScreenProps {
  status: LicenseStatus;
  onRetry: () => Promise<LicenseStatus>;
}

/**
 * Tela exibida quando a licença não pôde ser validada online (network_error),
 * mas NÃO quando não há licença (none/invalid).
 *
 * Não redireciona para a tela de ativação — a licença já existe localmente,
 * apenas o servidor não pôde ser alcançado no momento.
 */
export function LicenseNetworkErrorScreen({ status, onRetry }: LicenseNetworkErrorScreenProps) {
  const [isRetrying, setIsRetrying] = useState(false);

  const handleRetry = async () => {
    setIsRetrying(true);
    try {
      await onRetry();
    } finally {
      setIsRetrying(false);
    }
  };

  const isGraceExpired = status.message?.includes('validação online') ?? false;

  return (
    <div className="flex h-screen w-screen items-center justify-center bg-dark-100 px-6">
      <div className="w-full max-w-sm text-center">
        {/* Ícone */}
        <div className="mb-6 flex justify-center">
          <div className="flex h-20 w-20 items-center justify-center rounded-full bg-dark-800 ring-2 ring-dark-700">
            <WifiOff className="h-10 w-10 text-warning-500" strokeWidth={1.5} />
          </div>
        </div>

        {/* Título */}
        <h1 className="mb-2 text-xl font-bold text-white">
          {isGraceExpired ? 'Verificação online necessária' : 'Sem conexão com o servidor'}
        </h1>

        {/* Descrição */}
        <p className="mb-1 text-sm leading-relaxed text-dark-300">
          {isGraceExpired
            ? 'O período de uso offline expirou. Conecte-se à internet e tente novamente para continuar.'
            : 'Não foi possível verificar sua licença com o servidor. Verifique a conexão com a internet e tente novamente.'}
        </p>

        {status.serial && (
          <p className="mb-6 font-mono text-xs text-dark-400">
            Serial: {status.serial}
          </p>
        )}

        {!status.serial && <div className="mb-6" />}

        {/* Botão de retry */}
        <button
          type="button"
          onClick={handleRetry}
          disabled={isRetrying}
          className="flex w-full items-center justify-center gap-2 rounded-lg bg-primary-500 px-4 py-3 text-sm font-semibold text-dark-900 transition-all duration-200 hover:bg-primary-400 disabled:cursor-not-allowed disabled:opacity-60"
        >
          <RefreshCw className={`h-4 w-4 ${isRetrying ? 'animate-spin' : ''}`} />
          {isRetrying ? 'Verificando...' : 'Tentar novamente'}
        </button>
      </div>
    </div>
  );
}
