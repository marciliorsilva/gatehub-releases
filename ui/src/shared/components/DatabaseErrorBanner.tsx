import { AlertTriangle, RefreshCw, Settings } from 'lucide-react';

interface DatabaseErrorBannerProps {
  /** Mensagem técnica recebida do backend (opcional) */
  message?: string;
  /** Callback para forçar nova tentativa de conexão */
  onRetry: () => void;
  /** Se true, mostra spinner de "tentando reconectar" */
  retrying?: boolean;
}

/**
 * Banner exibido nos terminais quando o banco de dados não está configurado
 * ou não está acessível. Substitui erros técnicos por mensagem amigável.
 */
export function DatabaseErrorBanner({ message, onRetry, retrying = false }: DatabaseErrorBannerProps) {
  const isNotConfigured = !message || message.toLowerCase().includes('não configurado') || message.includes('DB_NOT_CONFIGURED');

  return (
    <div className="flex flex-col items-center justify-center flex-1 gap-6 py-12 px-6">
      {/* Ícone de alerta */}
      <div className="flex items-center justify-center w-20 h-20 rounded-full bg-amber-100">
        <AlertTriangle className="w-10 h-10 text-amber-500" strokeWidth={1.5} />
      </div>

      {/* Título */}
      <div className="text-center">
        <h2 className="text-xl font-semibold text-gray-800 mb-2">
          {isNotConfigured ? 'Banco de dados não configurado' : 'Banco de dados inacessível'}
        </h2>
        <p className="text-sm text-gray-500 max-w-sm">
          {isNotConfigured
            ? 'A conexão com o banco de dados ainda não foi configurada. Acesse a área administrativa e configure a conexão antes de operar nos terminais.'
            : 'Não foi possível conectar ao banco de dados. Verifique se o servidor está ativo e acessível.'}
        </p>
      </div>

      {/* Ações */}
      <div className="flex items-center gap-3">
        <button
          onClick={onRetry}
          disabled={retrying}
          className="flex items-center gap-2 px-5 py-2.5 rounded-lg bg-primary-600 text-white text-sm font-medium hover:bg-primary-700 disabled:opacity-60 transition-colors"
        >
          <RefreshCw className={`w-4 h-4 ${retrying ? 'animate-spin' : ''}`} />
          {retrying ? 'Tentando reconectar...' : 'Tentar novamente'}
        </button>
      </div>

      {/* Dica para admin */}
      <div className="flex items-center gap-2 text-xs text-gray-400 bg-gray-50 border border-gray-200 rounded-lg px-4 py-2.5">
        <Settings className="w-3.5 h-3.5 flex-shrink-0" />
        <span>Configure a conexão em: <strong>Área Administrativa → Configurações → Banco de Dados</strong></span>
      </div>
    </div>
  );
}
