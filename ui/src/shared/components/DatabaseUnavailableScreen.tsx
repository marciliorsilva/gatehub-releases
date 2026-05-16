import { useState } from 'react';
import { AlertTriangle, ChevronDown, ChevronUp, Database, RefreshCw, Settings, WifiOff } from 'lucide-react';
import { DatabaseHealthCheckResult, DatabaseHealthState } from '../../features/setup/services/databaseSetupService';
import { useNavigate } from 'react-router-dom';

interface DatabaseUnavailableScreenProps {
  result: DatabaseHealthCheckResult | null;
  onRetry: () => Promise<void>;
}

// Mapeamento de estado → conteúdo da tela
interface StateContent {
  icon: React.ElementType;
  iconColor: string;
  title: string;
  description: string;
  showReconfigureButton: boolean;
}

function getStateContent(state: DatabaseHealthState | undefined): StateContent {
  switch (state) {
    case 'MissingConfiguration':
      return {
        icon: Settings,
        iconColor: 'text-warning-500',
        title: 'Banco de dados não configurado',
        description: 'O banco de dados ainda não foi configurado. Use o assistente de configuração para continuar.',
        showReconfigureButton: true,
      };
    case 'Unavailable':
      return {
        icon: WifiOff,
        iconColor: 'text-error-500',
        title: 'Servidor inacessível',
        description: 'Não foi possível conectar ao servidor de banco de dados. Verifique se o SQL Server está em execução e se a rede está disponível.',
        showReconfigureButton: true,
      };
    case 'Timeout':
      return {
        icon: WifiOff,
        iconColor: 'text-warning-500',
        title: 'Tempo esgotado',
        description: 'A conexão com o banco de dados demorou mais do que o esperado. O servidor pode estar sobrecarregado ou inacessível.',
        showReconfigureButton: false,
      };
    case 'InvalidCredentials':
      return {
        icon: AlertTriangle,
        iconColor: 'text-error-500',
        title: 'Credenciais inválidas',
        description: 'O usuário ou senha do banco de dados estão incorretos. Reconfigure as credenciais para continuar.',
        showReconfigureButton: true,
      };
    case 'DatabaseNotFound':
      return {
        icon: Database,
        iconColor: 'text-error-500',
        title: 'Banco de dados não encontrado',
        description: 'O servidor foi encontrado, mas o banco de dados especificado não existe. Pode ser necessário recriar o banco.',
        showReconfigureButton: true,
      };
    case 'SchemaInvalid':
      return {
        icon: Database,
        iconColor: 'text-warning-500',
        title: 'Estrutura do banco incompleta',
        description: 'O banco de dados existe, mas faltam tabelas obrigatórias. O banco pode precisar ser recriado ou atualizado.',
        showReconfigureButton: true,
      };
    default:
      return {
        icon: AlertTriangle,
        iconColor: 'text-error-500',
        title: 'Banco de dados indisponível',
        description: 'Ocorreu um erro ao verificar o banco de dados. Tente novamente ou reconfigure a conexão.',
        showReconfigureButton: true,
      };
  }
}

export function DatabaseUnavailableScreen({ result, onRetry }: DatabaseUnavailableScreenProps) {
  const navigate = useNavigate();
  const [isRetrying, setIsRetrying] = useState(false);
  const [showDetails, setShowDetails] = useState(false);

  const content = getStateContent(result?.state);
  const Icon = content.icon;

  const handleRetry = async () => {
    setIsRetrying(true);
    try {
      await onRetry();
    } finally {
      setIsRetrying(false);
    }
  };

  const handleReconfigure = () => {
    navigate('/setup');
  };

  return (
    <div className="flex h-screen w-screen items-center justify-center bg-dark-100 px-6">
      <div className="w-full max-w-md">
        {/* Ícone */}
        <div className="mb-6 flex justify-center">
          <div className="flex h-20 w-20 items-center justify-center rounded-full bg-dark-800 ring-2 ring-dark-700">
            <Icon className={`h-10 w-10 ${content.iconColor}`} strokeWidth={1.5} />
          </div>
        </div>

        {/* Título e descrição */}
        <div className="mb-6 text-center">
          <h1 className="mb-2 text-xl font-bold text-dark-900">{content.title}</h1>
          <p className="text-sm leading-relaxed text-dark-300">{content.description}</p>
          {result?.message && result.message !== content.description && (
            <p className="mt-2 text-xs text-dark-400">{result.message}</p>
          )}
        </div>

        {/* Tabelas faltando (SchemaInvalid) */}
        {result?.state === 'SchemaInvalid' && result.missingTables && result.missingTables.length > 0 && (
          <div className="mb-4 rounded-lg border border-warning-200 bg-warning-50 px-4 py-3">
            <p className="mb-1 text-xs font-semibold text-warning-700">
              Tabelas ausentes ({result.missingTables.length}):
            </p>
            <p className="font-mono text-xs text-warning-600">{result.missingTables.join(', ')}</p>
          </div>
        )}

        {/* Botões de ação */}
        <div className="mb-4 flex flex-col gap-3">
          <button
            type="button"
            onClick={handleRetry}
            disabled={isRetrying}
            className="flex w-full items-center justify-center gap-2 rounded-lg bg-primary-500 px-4 py-3 text-sm font-semibold text-dark-900 transition-all duration-200 hover:bg-primary-400 disabled:cursor-not-allowed disabled:opacity-60"
          >
            <RefreshCw className={`h-4 w-4 ${isRetrying ? 'animate-spin' : ''}`} />
            {isRetrying ? 'Verificando...' : 'Tentar novamente'}
          </button>

          {content.showReconfigureButton && (
            <button
              type="button"
              onClick={handleReconfigure}
              className="flex w-full items-center justify-center gap-2 rounded-lg border border-dark-600 bg-dark-800 px-4 py-2.5 text-sm font-medium text-dark-200 transition-all duration-200 hover:border-dark-500 hover:bg-dark-700 hover:text-white"
            >
              <Settings className="h-4 w-4" />
              Reconfigurar banco de dados
            </button>
          )}
        </div>

        {/* Detalhes técnicos (colapsável) */}
        {result?.technicalDetail && (
          <div className="rounded-lg border border-dark-700 bg-dark-900">
            <button
              type="button"
              onClick={() => setShowDetails(v => !v)}
              className="flex w-full items-center justify-between px-4 py-3 text-xs font-medium text-dark-400 hover:text-dark-200"
            >
              <span>Detalhes técnicos</span>
              {showDetails ? (
                <ChevronUp className="h-3.5 w-3.5" />
              ) : (
                <ChevronDown className="h-3.5 w-3.5" />
              )}
            </button>
            {showDetails && (
              <div className="border-t border-dark-700 px-4 pb-3 pt-2">
                <p className="break-all font-mono text-xs leading-relaxed text-dark-400">
                  {result.technicalDetail}
                </p>
              </div>
            )}
          </div>
        )}
      </div>
    </div>
  );
}
