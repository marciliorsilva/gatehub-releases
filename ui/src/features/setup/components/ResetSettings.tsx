import { useState } from 'react';
import { AlertTriangle, RefreshCw, Trash2, XCircle, CheckCircle, AlertCircle, Check, X, Database } from 'lucide-react';
import { resetService, type ResetStatistics } from '../services/resetService';

/**
 * Componente para resetar configurações da aplicação
 * Somente ADMIN_MASTER tem acesso
 */
export function ResetSettings() {
  const [showConfirmModal, setShowConfirmModal] = useState(false);
  const [showNewSetupModal, setShowNewSetupModal] = useState(false);
  const [isResetting, setIsResetting] = useState(false);
  const [resetResult, setResetResult] = useState<{
    success: boolean;
    message: string;
    statistics?: ResetStatistics;
  } | null>(null);

  const handleResetClick = () => {
    setShowConfirmModal(true);
    setResetResult(null);
  };

  const handleConfirmReset = async () => {
    try {
      setIsResetting(true);
      setResetResult(null);

      // Executar reset completo
      const result = await resetService.resetComplete();

      if (result.success) {
        setResetResult({
          success: true,
          message: result.message || 'Aplicação resetada com sucesso',
          statistics: result.statistics,
        });

        // Fechar modal após sucesso
        setShowConfirmModal(false);

        // Aguardar 2 segundos para usuário ver mensagem
        setTimeout(async () => {
          // Fechar e reabrir aplicação
          await resetService.closeApplication();
        }, 2000);
      } else {
        setResetResult({
          success: false,
          message: result.error || 'Erro ao resetar aplicação',
        });
        setIsResetting(false);
      }
    } catch (error) {
      console.error('[ResetSettings] Erro ao resetar:', error);
      setResetResult({
        success: false,
        message: error instanceof Error ? error.message : 'Erro desconhecido ao resetar aplicação',
      });
      setIsResetting(false);
    }
  };

  const handleCancelReset = () => {
    setShowConfirmModal(false);
    setShowNewSetupModal(false);
    setResetResult(null);
  };

  // Handler para reset completo (nova configuração de banco)
  const handleNewSetupReset = async () => {
    try {
      setIsResetting(true);
      setResetResult(null);

      console.log('[ResetSettings] Iniciando reset para nova configuração...');

      // Executar reset completo para nova configuração
      const result = await resetService.resetForNewSetup();

      if (result.success) {
        setResetResult({
          success: true,
          message: result.message || 'Sistema resetado para nova configuração',
        });

        // Fechar modal
        setShowNewSetupModal(false);

        // Aguardar 2 segundos e redirecionar para setup
        setTimeout(() => {
          window.location.href = '/setup';
        }, 2000);
      } else {
        setResetResult({
          success: false,
          message: result.error || 'Erro ao resetar sistema',
        });
        setIsResetting(false);
      }
    } catch (error) {
      console.error('[ResetSettings] Erro no reset para nova configuração:', error);
      setResetResult({
        success: false,
        message: error instanceof Error ? error.message : 'Erro desconhecido',
      });
      setIsResetting(false);
    }
  };

  return (
    <div className="bg-white rounded-xl border border-gray-200 shadow-sm p-6">
      {/* Header */}
      <div className="flex items-center gap-3 mb-6">
        <div className="w-12 h-12 bg-error-50 rounded-lg flex items-center justify-center">
          <AlertTriangle className="w-6 h-6 text-error-600" />
        </div>
        <div>
          <h3 className="text-lg font-semibold text-gray-800">Resetar Aplicação</h3>
          <p className="text-sm text-gray-500">Restaurar configurações para o padrão</p>
        </div>
      </div>

      {/* Descrição */}
      <div className="bg-yellow-50 border border-yellow-200 rounded-lg p-4 mb-6">
        <div className="flex items-start gap-3">
          <AlertTriangle className="w-5 h-5 text-yellow-600 flex-shrink-0 mt-0.5" />
          <div>
            <p className="text-sm font-medium text-yellow-800 mb-2 flex items-center gap-2">
              <AlertCircle className="w-4 h-4" />
              Atenção: Esta ação é irreversível
            </p>
            <ul className="text-xs text-yellow-700 space-y-1 list-disc list-inside">
              <li>Todas as configurações serão removidas</li>
              <li>Pasta XML será resetada</li>
              <li>Você precisará configurar novamente</li>
              <li>Usuários e comandas serão mantidos</li>
              <li>A aplicação será fechada e deverá ser reaberta</li>
            </ul>
          </div>
        </div>
      </div>

      {/* Resultado */}
      {resetResult && (
        <div
          className={`p-4 rounded-lg mb-6 flex items-start gap-3 ${
            resetResult.success
              ? 'bg-success-50 border border-success-200'
              : 'bg-error-50 border border-error-200'
          }`}
        >
          {resetResult.success ? (
            <CheckCircle className="w-5 h-5 text-success-600 flex-shrink-0" />
          ) : (
            <XCircle className="w-5 h-5 text-error-600 flex-shrink-0" />
          )}
          <div className="flex-1">
            <p
              className={`text-sm font-medium ${
                resetResult.success ? 'text-success-800' : 'text-error-800'
              }`}
            >
              {resetResult.message}
            </p>
            {resetResult.success && resetResult.statistics && (
              <div className="mt-2 text-xs text-success-700">
                <p>Configurações removidas: {resetResult.statistics.configCount}</p>
                <p>Settings removidos: {resetResult.statistics.appSettingsCount}</p>
                <p className="mt-1 font-medium">Fechando aplicação...</p>
              </div>
            )}
          </div>
        </div>
      )}

      {/* Botão de Reset */}
      <button
        onClick={handleResetClick}
        disabled={isResetting}
        className="w-full flex items-center justify-center gap-2 px-6 py-3 bg-error-500 text-white rounded-lg hover:bg-error-600 transition-colors disabled:opacity-50 disabled:cursor-not-allowed"
      >
        {isResetting ? (
          <>
            <RefreshCw className="w-5 h-5 animate-spin" />
            <span>Resetando...</span>
          </>
        ) : (
          <>
            <Trash2 className="w-5 h-5" />
            <span>Resetar Configurações</span>
          </>
        )}
      </button>

      {/* Separador */}
      <div className="relative my-6">
        <div className="absolute inset-0 flex items-center">
          <div className="w-full border-t border-gray-200"></div>
        </div>
        <div className="relative flex justify-center text-sm">
          <span className="px-3 bg-white text-gray-500">ou</span>
        </div>
      </div>

      {/* Seção Reset para Nova Configuração de Banco */}
      <div className="bg-blue-50 border border-blue-200 rounded-lg p-4 mb-4">
        <div className="flex items-start gap-3">
          <Database className="w-5 h-5 text-blue-600 flex-shrink-0 mt-0.5" />
          <div>
            <h4 className="font-semibold text-blue-900 mb-1">Reconfigurar Banco de Dados</h4>
            <p className="text-sm text-blue-800 mb-2">
              Use esta opção para voltar à tela de configuração inicial e configurar um novo banco de dados.
            </p>
            <ul className="text-xs text-blue-700 space-y-1 list-disc list-inside mb-3">
              <li>Ideal para trocar de banco local para rede (ou vice-versa)</li>
              <li>Permite configurar novo servidor SQL Server</li>
              <li>Você voltará à tela de setup inicial</li>
            </ul>
          </div>
        </div>
      </div>

      {/* Botão Reset para Nova Configuração */}
      <button
        onClick={() => setShowNewSetupModal(true)}
        disabled={isResetting}
        className="w-full flex items-center justify-center gap-2 px-6 py-3 bg-blue-500 text-white rounded-lg hover:bg-blue-600 transition-colors disabled:opacity-50 disabled:cursor-not-allowed"
      >
        <Database className="w-5 h-5" />
        <span>Reconfigurar Banco de Dados</span>
      </button>

      {/* Modal de Confirmação */}
      {showConfirmModal && (
        <div className="fixed inset-0 bg-black bg-opacity-50 flex items-center justify-center z-50 p-4 animate-fade-in">
          <div className="bg-white rounded-xl max-w-md w-full shadow-2xl animate-scale-in">
            <div className="px-6 py-4 border-b border-gray-200">
              <h3 className="text-lg font-semibold text-gray-800">Confirmar Reset</h3>
            </div>
            <div className="p-6">
              {resetResult && !resetResult.success && (
                <div className="mb-4 p-3 bg-error-50 border border-error-200 rounded-lg flex items-start gap-2">
                  <XCircle className="w-5 h-5 text-error-600 flex-shrink-0 mt-0.5" />
                  <div className="flex-1">
                    <p className="text-sm font-medium text-error-800">Erro ao resetar</p>
                    <p className="text-xs text-error-700 mt-1">{resetResult.message}</p>
                  </div>
                </div>
              )}
              <div className="flex items-start gap-4 mb-6">
                <div className="w-12 h-12 bg-error-50 rounded-lg flex items-center justify-center flex-shrink-0">
                  <AlertTriangle className="w-6 h-6 text-error-600" />
                </div>
                <div>
                  <p className="text-sm text-gray-800 mb-4">
                    Tem certeza que deseja <strong>resetar todas as configurações</strong> da aplicação?
                  </p>
                  <div className="bg-gray-50 border border-gray-200 rounded-lg p-3 text-xs text-gray-700 space-y-1">
                    <p className="font-medium mb-2">O que será resetado:</p>
                    <p className="flex items-center gap-2">
                      <X className="w-3 h-3 text-error-600" />
                      Todas as configurações
                    </p>
                    <p className="flex items-center gap-2">
                      <X className="w-3 h-3 text-error-600" />
                      Pasta XML configurada
                    </p>
                    <p className="flex items-center gap-2">
                      <X className="w-3 h-3 text-error-600" />
                      Preferências do sistema
                    </p>
                    <p className="font-medium mt-2 mb-2">O que será mantido:</p>
                    <p className="flex items-center gap-2">
                      <Check className="w-3 h-3 text-success-600" />
                      Usuários cadastrados
                    </p>
                    <p className="flex items-center gap-2">
                      <Check className="w-3 h-3 text-success-600" />
                      Comandas existentes
                    </p>
                    <p className="flex items-center gap-2">
                      <Check className="w-3 h-3 text-success-600" />
                      Histórico de eventos
                    </p>
                  </div>
                  <div className="mt-4 p-3 bg-yellow-50 border border-yellow-200 rounded-lg flex items-start gap-2">
                    <AlertTriangle className="w-4 h-4 text-yellow-600 flex-shrink-0 mt-0.5" />
                    <p className="text-xs text-yellow-800 font-medium">
                      Após o reset, a aplicação será fechada. Reabra manualmente para continuar.
                    </p>
                  </div>
                </div>
              </div>
            </div>
            <div className="px-6 py-4 bg-gray-50 border-t border-gray-200 flex items-center gap-3">
              <button
                onClick={handleCancelReset}
                disabled={isResetting}
                className="flex-1 px-4 py-2 border border-gray-300 text-gray-700 rounded-lg hover:bg-gray-100 transition-colors disabled:opacity-50"
              >
                Cancelar
              </button>
              <button
                onClick={handleConfirmReset}
                disabled={isResetting}
                className="flex-1 px-4 py-2 bg-error-500 text-white rounded-lg hover:bg-error-600 transition-colors flex items-center justify-center gap-2 disabled:opacity-50"
              >
                {isResetting ? (
                  <>
                    <RefreshCw className="w-4 h-4 animate-spin" />
                    <span>Resetando...</span>
                  </>
                ) : (
                  <>
                    <Trash2 className="w-4 h-4" />
                    <span>Sim, Resetar</span>
                  </>
                )}
              </button>
            </div>
          </div>
        </div>
      )}

      {/* Modal de Confirmação para Nova Configuração de Banco */}
      {showNewSetupModal && (
        <div className="fixed inset-0 bg-black bg-opacity-50 flex items-center justify-center z-50 p-4 animate-fade-in">
          <div className="bg-white rounded-xl max-w-md w-full shadow-2xl animate-scale-in">
            <div className="px-6 py-4 border-b border-gray-200 bg-blue-50">
              <h3 className="text-lg font-semibold text-blue-900 flex items-center gap-2">
                <Database className="w-5 h-5" />
                Reconfigurar Banco de Dados
              </h3>
            </div>
            <div className="p-6">
              {resetResult && !resetResult.success && (
                <div className="mb-4 p-3 bg-error-50 border border-error-200 rounded-lg flex items-start gap-2">
                  <XCircle className="w-5 h-5 text-error-600 flex-shrink-0 mt-0.5" />
                  <div className="flex-1">
                    <p className="text-sm font-medium text-error-800">Erro</p>
                    <p className="text-xs text-error-700 mt-1">{resetResult.message}</p>
                  </div>
                </div>
              )}

              <div className="flex items-start gap-4 mb-6">
                <div className="w-12 h-12 bg-blue-100 rounded-lg flex items-center justify-center flex-shrink-0">
                  <Database className="w-6 h-6 text-blue-600" />
                </div>
                <div>
                  <p className="text-sm text-gray-800 mb-4">
                    Tem certeza que deseja <strong>voltar à configuração inicial</strong> do banco de dados?
                  </p>
                  <div className="bg-gray-50 border border-gray-200 rounded-lg p-3 text-xs text-gray-700 space-y-1">
                    <p className="font-medium mb-2">O que vai acontecer:</p>
                    <p className="flex items-center gap-2">
                      <X className="w-3 h-3 text-error-600" />
                      Configuração atual do banco será limpa
                    </p>
                    <p className="flex items-center gap-2">
                      <X className="w-3 h-3 text-error-600" />
                      Você voltará à tela de setup inicial
                    </p>
                    <p className="flex items-center gap-2">
                      <Check className="w-3 h-3 text-success-600" />
                      Poderá escolher novo tipo de banco
                    </p>
                    <p className="flex items-center gap-2">
                      <Check className="w-3 h-3 text-success-600" />
                      Poderá configurar novo servidor
                    </p>
                  </div>
                  <div className="mt-4 p-3 bg-yellow-50 border border-yellow-200 rounded-lg flex items-start gap-2">
                    <AlertTriangle className="w-4 h-4 text-yellow-600 flex-shrink-0 mt-0.5" />
                    <p className="text-xs text-yellow-800 font-medium">
                      Se você já tem dados no banco atual, eles permanecerão lá. Use com cuidado ao trocar de servidor.
                    </p>
                  </div>
                </div>
              </div>
            </div>
            <div className="px-6 py-4 bg-gray-50 border-t border-gray-200 flex items-center gap-3">
              <button
                onClick={handleCancelReset}
                disabled={isResetting}
                className="flex-1 px-4 py-2 border border-gray-300 text-gray-700 rounded-lg hover:bg-gray-100 transition-colors disabled:opacity-50"
              >
                Cancelar
              </button>
              <button
                onClick={handleNewSetupReset}
                disabled={isResetting}
                className="flex-1 px-4 py-2 bg-blue-500 text-white rounded-lg hover:bg-blue-600 transition-colors flex items-center justify-center gap-2 disabled:opacity-50"
              >
                {isResetting ? (
                  <>
                    <RefreshCw className="w-4 h-4 animate-spin" />
                    <span>Resetando...</span>
                  </>
                ) : (
                  <>
                    <Database className="w-4 h-4" />
                    <span>Reconfigurar</span>
                  </>
                )}
              </button>
            </div>
          </div>
        </div>
      )}
    </div>
  );
}
