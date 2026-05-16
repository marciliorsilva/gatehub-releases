import { useState, useEffect } from 'react';
import { FolderOpen, Save, CheckCircle, XCircle, AlertCircle, Info } from 'lucide-react';
import { appSettingsService } from '../../setup/services/appSettingsService';
import { useAuth } from '../../../app/contexts/AuthContext';
import { useAppSettings } from '../../../app/contexts/AppSettingsContext';

/**
 * Tela de Configuração da Pasta XML
 * Acessível apenas para ADMIN_MASTER e ADMIN
 */
export function ConfiguracaoPastaXML({ showHeader = true }: { showHeader?: boolean }) {
  const { user } = useAuth();
  const { settings, updateXmlPath, hasXmlPath } = useAppSettings();
  const [caminhoAtual,            setCaminhoAtual]            = useState<string>('');
  const [loading,                 setLoading]                 = useState(false);
  const [successMessage,          setSuccessMessage]          = useState<string | null>(null);
  const [errorMessage,            setErrorMessage]            = useState<string | null>(null);
  const [enableMonitoring,        setEnableMonitoring]        = useState(true);
  const [enableTerminalExport,    setEnableTerminalExport]    = useState(true);
  const [togglingMonitoring,      setTogglingMonitoring]      = useState(false);
  const [togglingTerminalExport,  setTogglingTerminalExport]  = useState(false);

  // Sincronizar caminho XML com o context
  useEffect(() => {
    if (settings.caminhoXml !== null) {
      setCaminhoAtual(settings.caminhoXml);
    }
  }, [settings.caminhoXml]);

  // Carregar flags de configuração na montagem
  useEffect(() => {
    (async () => {
      try {
        const [mon, exp] = await Promise.all([
          appSettingsService.getSetting('ENABLE_XML_FOLDER_MONITORING').catch(() => 'true'),
          appSettingsService.getSetting('ENABLE_TERMINAL_XML_EXPORT').catch(() => 'true'),
        ]);
        setEnableMonitoring(mon !== 'false');
        setEnableTerminalExport(exp !== 'false');
      } catch { /* silencia — usa defaults */ }
    })();
  }, []);

  const handleToggleMonitoring = async () => {
    const next = !enableMonitoring;
    setEnableMonitoring(next);
    setTogglingMonitoring(true);
    try {
      await appSettingsService.updateSetting('ENABLE_XML_FOLDER_MONITORING', next ? 'true' : 'false');
    } catch {
      setEnableMonitoring(!next);
    } finally {
      setTogglingMonitoring(false);
    }
  };

  const handleToggleTerminalExport = async () => {
    const next = !enableTerminalExport;
    setEnableTerminalExport(next);
    setTogglingTerminalExport(true);
    try {
      await appSettingsService.updateSetting('ENABLE_TERMINAL_XML_EXPORT', next ? 'true' : 'false');
    } catch {
      setEnableTerminalExport(!next);
    } finally {
      setTogglingTerminalExport(false);
    }
  };

  const handleSelectFolder = async () => {
    try {
      setLoading(true);
      setErrorMessage(null);
      setSuccessMessage(null);

      const selectedPath = await appSettingsService.selectFolder(caminhoAtual);

      if (selectedPath) {
        setCaminhoAtual(selectedPath);
        console.log('[ConfiguracaoPastaXML] Nova pasta selecionada:', selectedPath);
      }
    } catch (error: any) {
      console.error('[ConfiguracaoPastaXML] Erro ao selecionar pasta:', error);
      setErrorMessage(error.message || 'Erro ao abrir seletor de pasta');
    } finally {
      setLoading(false);
    }
  };

  const handleSave = async () => {
    try {
      setLoading(true);
      setErrorMessage(null);
      setSuccessMessage(null);

      if (!caminhoAtual || caminhoAtual.trim() === '') {
        setErrorMessage('Selecione uma pasta antes de salvar');
        return;
      }

      // Usar context para atualizar (atualiza banco e cache)
      await updateXmlPath(caminhoAtual);

      setSuccessMessage('Configuração salva com sucesso!');

      // Limpar mensagem após 5 segundos
      setTimeout(() => {
        setSuccessMessage(null);
      }, 5000);
    } catch (error: any) {
      console.error('[ConfiguracaoPastaXML] Erro ao salvar:', error);
      
      // Analisar erro para mensagem específica
      const errorMsg = error.message || 'Erro ao salvar configuração';
      
      if (errorMsg.includes('não encontrada')) {
        setErrorMessage('? Pasta não encontrada. Verifique se o caminho está correto e acessível.');
      } else if (errorMsg.includes('permissão')) {
        setErrorMessage('? Sem permissão de escrita na pasta. Verifique as permissões de acesso.');
      } else if (errorMsg.includes('caminho inválido')) {
        setErrorMessage('? Caminho inválido. Use um caminho absoluto (ex: C:\\Pasta ou \\\\Servidor\\Pasta)');
      } else {
        setErrorMessage(`? ${errorMsg}`);
      }
    } finally {
      setLoading(false);
    }
  };

  // Verificar permissões (apenas Admin e AdminMaster)
  const hasPermission = user?.role === 'ADMIN_MASTER' || user?.role === 'ADMIN';

  if (!hasPermission) {
    return (
      <div className="h-full w-full overflow-y-auto bg-gray-50 p-6">
        <div className="max-w-4xl mx-auto">
          <div className="bg-white rounded-xl border-2 border-error-200 p-8 text-center">
            <XCircle className="w-16 h-16 mx-auto mb-4 text-error-500" />
            <h2 className="text-2xl font-bold text-gray-800 mb-2">Acesso Negado</h2>
            <p className="text-gray-600">
              Esta funcionalidade está disponível apenas para Administradores.
            </p>
          </div>
        </div>
      </div>
    );
  }

  return (
    <div className="h-full w-full overflow-y-auto bg-gray-50 p-6">
      <div className="max-w-4xl mx-auto">
        {/* Header */}
        {showHeader && (
          <div className="mb-6">
            <h2 className="text-2xl font-bold text-gray-800 mb-2">Configuração da Pasta XML</h2>
            <p className="text-gray-500">Configure o caminho da pasta de rede onde serão salvos os XMLs das comandas</p>
          </div>
        )}

        {/* Info Card */}
        <div className="bg-blue-50 border border-blue-200 rounded-lg p-4 mb-6 flex items-start gap-3">
          <Info className="w-5 h-5 text-blue-600 flex-shrink-0 mt-0.5" />
          <div className="text-sm text-blue-800">
            <p className="font-semibold mb-1">Importante:</p>
            <ul className="list-disc list-inside space-y-1">
              <li>A pasta deve existir e estar acessível</li>
              <li>O sistema precisa ter permissão de escrita na pasta</li>
              <li>Pode ser um caminho local (C:\Pasta) ou de rede (\\Servidor\Pasta)</li>
            </ul>
          </div>
        </div>

        {/* Success Message */}
        {successMessage && (
          <div className="mb-6 p-4 bg-success-50 border border-success-200 rounded-lg flex items-center gap-3 animate-fade-in">
            <CheckCircle className="w-5 h-5 text-success-600 flex-shrink-0" />
            <p className="text-sm font-medium text-success-800">{successMessage}</p>
          </div>
        )}

        {/* Error Message */}
        {errorMessage && (
          <div className="mb-6 p-4 bg-error-50 border border-error-200 rounded-lg flex items-center gap-3 animate-fade-in">
            <AlertCircle className="w-5 h-5 text-error-600 flex-shrink-0" />
            <p className="text-sm font-medium text-error-800">{errorMessage}</p>
          </div>
        )}

        {/* Main Card */}
        <div className="bg-white rounded-xl border border-gray-200 shadow-sm">
          <div className="p-6 space-y-6">
            {/* Status Badge */}
            <div className="flex items-center justify-between pb-4 border-b border-gray-200">
              <h3 className="text-lg font-semibold text-gray-800">Pasta de Destino</h3>
              <span className={`inline-flex items-center gap-2 px-3 py-1.5 rounded-full text-xs font-medium ${
                hasXmlPath
                  ? 'bg-success-50 text-success-700 border border-success-200'
                  : 'bg-warning-50 text-warning-700 border border-warning-200'
              }`}>
                {hasXmlPath ? (
                  <>
                    <CheckCircle className="w-4 h-4" />
                    <span>Configurada</span>
                  </>
                ) : (
                  <>
                    <AlertCircle className="w-4 h-4" />
                    <span>Não Configurada</span>
                  </>
                )}
              </span>
            </div>

            {/* Campo de Caminho */}
            <div>
              <label className="block text-sm font-medium text-gray-700 mb-2">
                Caminho da Pasta
              </label>
              <div className="flex gap-3">
                <input
                  type="text"
                  value={caminhoAtual}
                  readOnly
                  placeholder="Nenhuma pasta selecionada"
                  className="flex-1 px-4 py-3 bg-gray-50 border border-gray-300 rounded-lg text-gray-800 font-mono text-sm focus:outline-none"
                />
                <button
                  onClick={handleSelectFolder}
                  disabled={loading}
                  className="flex items-center gap-2 px-6 py-3 bg-primary-500 text-white rounded-lg hover:bg-primary-600 transition-colors shadow-sm hover:shadow-md disabled:opacity-50 disabled:cursor-not-allowed"
                >
                  <FolderOpen className="w-5 h-5" />
                  <span>Selecionar Pasta</span>
                </button>
              </div>
              {caminhoAtual && (
                <p className="mt-2 text-xs text-gray-500">
                  Caminho selecionado: <span className="font-mono font-semibold">{caminhoAtual}</span>
                </p>
              )}
            </div>

            {/* Botão Salvar */}
            {caminhoAtual && (
              <div className="pt-4 border-t border-gray-200">
                <button
                  onClick={handleSave}
                  disabled={loading}
                  className="w-full flex items-center justify-center gap-2 px-6 py-3 bg-success-500 text-white rounded-lg hover:bg-success-600 transition-colors shadow-sm hover:shadow-md disabled:opacity-50 disabled:cursor-not-allowed"
                >
                  {loading ? (
                    <>
                      <div className="animate-spin rounded-full h-5 w-5 border-b-2 border-white"></div>
                      <span>Salvando...</span>
                    </>
                  ) : (
                    <>
                      <Save className="w-5 h-5" />
                      <span>Salvar Configuração</span>
                    </>
                  )}
                </button>
              </div>
            )}
          </div>
        </div>

        {/* ── Configurações de comportamento ── */}
        <div className="bg-white rounded-xl border border-gray-200 shadow-sm mt-6">
          <div className="p-6 space-y-5">
            <h3 className="text-lg font-semibold text-gray-800 pb-4 border-b border-gray-200">
              Comportamento da Integração
            </h3>

            {/* Toggle: Monitorar pasta */}
            <div className="flex items-start justify-between gap-4">
              <div className="flex-1">
                <p className="text-sm font-medium text-gray-800">Ler comandos de outro sistema (via pasta)</p>
                <p className="text-xs text-gray-500 mt-0.5">
                  Ative se você utiliza outro sistema (caixa/PDV) que envia arquivos para esta pasta para bloquear ou liberar comandas.
                  Desative se você usa apenas os terminais desta aplicação.
                </p>
              </div>
              <button
                onClick={handleToggleMonitoring}
                disabled={togglingMonitoring}
                className={`relative flex-shrink-0 w-12 h-6 rounded-full transition-colors duration-200 focus:outline-none disabled:opacity-60 disabled:cursor-not-allowed ${
                  enableMonitoring ? 'bg-success-500' : 'bg-gray-300'
                }`}
                title={enableMonitoring ? 'Clique para desativar' : 'Clique para ativar'}
              >
                <span className={`absolute top-0.5 left-0.5 w-5 h-5 bg-white rounded-full shadow transition-transform duration-200 ${
                  enableMonitoring ? 'translate-x-6' : 'translate-x-0'
                }`} />
              </button>
            </div>

            <div className="border-t border-gray-100" />

            {/* Toggle: Exportar XML dos terminais */}
            <div className="flex items-start justify-between gap-4">
              <div className="flex-1">
                <p className="text-sm font-medium text-gray-800">Enviar comandos para outro sistema (via pasta)</p>
                <p className="text-xs text-gray-500 mt-0.5">
                  Ative se você precisa que esta aplicação envie arquivos para que outro sistema (caixa/PDV) receba as ações de bloqueio e liberação de comandas.
                  Desative se não existe outro sistema integrado.
                </p>
              </div>
              <button
                onClick={handleToggleTerminalExport}
                disabled={togglingTerminalExport}
                className={`relative flex-shrink-0 w-12 h-6 rounded-full transition-colors duration-200 focus:outline-none disabled:opacity-60 disabled:cursor-not-allowed ${
                  enableTerminalExport ? 'bg-success-500' : 'bg-gray-300'
                }`}
                title={enableTerminalExport ? 'Clique para desativar' : 'Clique para ativar'}
              >
                <span className={`absolute top-0.5 left-0.5 w-5 h-5 bg-white rounded-full shadow transition-transform duration-200 ${
                  enableTerminalExport ? 'translate-x-6' : 'translate-x-0'
                }`} />
              </button>
            </div>

            {/* Resumo dinâmico */}
            <IntegrationSummary monitoring={enableMonitoring} exporting={enableTerminalExport} />

          </div>
        </div>

      </div>
    </div>
  );
}

function IntegrationSummary({ monitoring, exporting }: { monitoring: boolean; exporting: boolean }) {
  const label = monitoring && exporting
    ? 'Integração bidirecional com outro sistema'
    : monitoring
      ? 'Recebendo comandos de outro sistema'
      : exporting
        ? 'Enviando comandos para outro sistema'
        : 'Funcionamento 100% interno';

  const dotColor = monitoring && exporting
    ? '#2563eb'
    : monitoring ? '#22c55e' : exporting ? '#f59e0b' : '#94a3b8';

  const textColor = monitoring && exporting
    ? '#1d4ed8'
    : monitoring ? '#15803d' : exporting ? '#92400e' : '#475569';

  const bg = monitoring && exporting
    ? '#eff6ff'
    : monitoring ? '#f0fdf4' : exporting ? '#fffbeb' : '#f8fafc';

  const borderColor = monitoring && exporting
    ? '#bfdbfe'
    : monitoring ? '#86efac' : exporting ? '#fcd34d' : '#e2e8f0';

  return (
    <div
      className="flex items-center gap-3 rounded-lg px-4 py-3 border mt-1"
      style={{ backgroundColor: bg, borderColor }}
    >
      <span style={{
        width: 8, height: 8, borderRadius: '50%',
        backgroundColor: dotColor, flexShrink: 0, display: 'inline-block',
      }} />
      <span style={{ fontSize: 12, fontWeight: 600, color: textColor }}>{label}</span>
    </div>
  );
}
