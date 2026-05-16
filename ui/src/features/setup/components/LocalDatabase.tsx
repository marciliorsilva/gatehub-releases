import { useState, useEffect, useRef } from 'react';
import { Database, CheckCircle, Loader, AlertCircle, Terminal, ArrowRight, Download, ExternalLink } from 'lucide-react';
import { checkLocalDb } from '../services/databaseSetupService';

interface LocalDatabaseProps {
  onComplete: () => void;
  onBack: () => void;
}

type VerificationStatus = 'idle' | 'checking' | 'notInstalled' | 'installing' | 'installed' | 'error';

interface ConsoleLog {
  id: number;
  type: 'info' | 'success' | 'error' | 'command' | 'warning';
  message: string;
  timestamp: Date;
}

export function LocalDatabase({ onComplete, onBack }: LocalDatabaseProps) {
  const [status, setStatus] = useState<VerificationStatus>('idle');
  const [statusMessage, setStatusMessage] = useState('');
  const [consoleLogs, setConsoleLogs] = useState<ConsoleLog[]>([]);
  const [localDbDetails, setLocalDbDetails] = useState<{
    version: string;
    exePath: string;
    instances: string[];
  } | null>(null);
  const consoleEndRef = useRef<HTMLDivElement>(null);
  const logIdCounter = useRef(0);

  // Auto-scroll do console
  useEffect(() => {
    if (consoleEndRef.current) {
      consoleEndRef.current.scrollIntoView({ behavior: 'smooth' });
    }
  }, [consoleLogs]);

  const addLog = (type: ConsoleLog['type'], message: string) => {
    const newLog: ConsoleLog = {
      id: logIdCounter.current++,
      type,
      message,
      timestamp: new Date()
    };
    setConsoleLogs(prev => [...prev, newLog]);
  };

  const handleDownloadLocalDb = () => {
    addLog('command', '> Abrindo página de download do SQL Server LocalDB...');
    addLog('info', 'URL: https://download.microsoft.com/download/3/8/d/38de7036-2433-4207-8eae-06e247e17b25/SqlLocalDB.msi');
    
    // Abrir página de download em nova aba
    window.open('https://download.microsoft.com/download/3/8/d/38de7036-2433-4207-8eae-06e247e17b25/SqlLocalDB.msi', '_blank');
    
    addLog('warning', '⚠️ Após instalar o SQL Server LocalDB, clique em "Verificar Novamente"');
  };

  const handleVerifyLocalDb = async () => {
    setConsoleLogs([]); // Limpar logs anteriores
    
    try {
      // Verificar LocalDB
      setStatus('checking');
      setStatusMessage('Verificando se o LocalDB está instalado...');

      addLog('command', '> Executando verificação do LocalDB...');
      addLog('info', 'Verificando instalação do SQL Server LocalDB');
      
      console.log('[LocalDB] Iniciando verificação');
      const checkResult = await checkLocalDb();
      console.log('[LocalDB] Resultado da verificação:', checkResult);

      // Exibir detalhes se disponíveis (apenas Versão e instâncias, SEM caminho)
      if (checkResult.details) {
        addLog('info', `Versão: ${checkResult.details.version}`);
        if (checkResult.details.instances && checkResult.details.instances.length > 0) {
          addLog('info', `Instâncias: ${checkResult.details.instances.join(', ')}`);
        }
        setLocalDbDetails(checkResult.details);
      }

      if (!checkResult.installed) {
        // LocalDB Não instalado
        addLog('error', '✗ LocalDB não está instalado');
        addLog('info', checkResult.message);
        addLog('warning', '⚠️ É necessário instalar o SQL Server Express LocalDB para continuar');
        
        setStatus('notInstalled');
        setStatusMessage(checkResult.message);
      } else {
        // LocalDB instalado
        addLog('success', '✓ LocalDB está instalado e pronto para uso');
        addLog('info', checkResult.message);
        
        setStatus('installed');
        setStatusMessage('LocalDB instalado com sucesso!');
        console.log('[LocalDB] Verificação concluída - LocalDB está instalado');
      }
    } catch (error) {
      console.error('[LocalDB] Erro durante verificação:', error);
      addLog('error', `✗ ERRO: ${error instanceof Error ? error.message : 'Erro desconhecido'}`);
      setStatus('error');
      setStatusMessage(error instanceof Error ? error.message : 'Erro desconhecido');
    }
  };

  const getStatusIcon = () => {
    switch (status) {
      case 'checking':
      case 'installing':
        return <Loader className="w-16 h-16 text-primary-500 animate-spin" />;
      case 'installed':
        return <CheckCircle className="w-16 h-16 text-success-600" />;
      case 'notInstalled':
      case 'error':
        return <AlertCircle className="w-16 h-16 text-error-600" />;
      default:
        return <Database className="w-16 h-16 text-gray-400" />;
    }
  };

  const getStatusColor = () => {
    switch (status) {
      case 'checking':
      case 'installing':
        return 'bg-primary-50';
      case 'installed':
        return 'bg-success-50';
      case 'notInstalled':
      case 'error':
        return 'bg-error-50';
      default:
        return 'bg-gray-50';
    }
  };

  const getStatusTitle = () => {
    switch (status) {
      case 'checking':
        return 'Verificando LocalDB';
      case 'notInstalled':
        return 'LocalDB Não Instalado';
      case 'installing':
        return 'Instalando LocalDB';
      case 'installed':
        return 'LocalDB Instalado!';
      case 'error':
        return 'Erro na Verificação';
      default:
        return 'Verificação do LocalDB';
    }
  };

  const getLogColor = (type: ConsoleLog['type']) => {
    switch (type) {
      case 'command':
        return 'text-cyan-400';
      case 'success':
        return 'text-green-400';
      case 'error':
        return 'text-red-400';
      case 'warning':
        return 'text-yellow-400';
      default:
        return 'text-gray-300';
    }
  };

  const getLogPrefix = (type: ConsoleLog['type']) => {
    switch (type) {
      case 'command':
        return '>';
      case 'success':
        return '✓';
      case 'error':
        return '✗';
      case 'warning':
        return '⚠️';
      default:
        return '•';
    }
  };

  return (
    <div className="min-h-screen max-h-screen overflow-y-auto bg-gradient-to-br from-gray-50 via-gray-100 to-gray-200 flex items-start justify-center p-4">

      {/* Background Decorativo */}
      <div className="absolute inset-0 overflow-hidden pointer-events-none">
        <div className="absolute -top-40 -right-40 w-80 h-80 bg-primary-500/10 rounded-full blur-3xl"></div>
        <div className="absolute -bottom-40 -left-40 w-80 h-80 bg-primary-500/10 rounded-full blur-3xl"></div>
      </div>

      {/* Card Principal */}
      <div className="relative w-full max-w-3xl">
        <div className="bg-white rounded-2xl shadow-xl border border-gray-200 overflow-hidden">
          {/* Header */}
          <div className="bg-gradient-to-r from-dark-800 to-dark-900 px-8 py-10 text-center transform-gpu">
            <h1 className="text-3xl font-bold text-white mb-2">Verificação do LocalDB</h1>
            <p className="text-dark-300 text-base">Verificando instalação do SQL Server LocalDB</p>
          </div>

          {/* Content */}
          <div className="p-10">
            {/* Progresso Visual */}
            <div className="flex items-center justify-center mb-10">
              <div className="flex items-center gap-4">
                <div className="flex items-center gap-2">
                  <div className="w-8 h-8 rounded-full bg-success-500 flex items-center justify-center">
                    <CheckCircle className="w-5 h-5 text-white" />
                  </div>
                  <span className="text-sm font-medium text-success-600">Boas-vindas</span>
                </div>
                
                <div className="w-16 h-0.5 bg-success-500"></div>
                
                <div className="flex items-center gap-2">
                  <div className="w-8 h-8 rounded-full bg-success-500 flex items-center justify-center">
                    <CheckCircle className="w-5 h-5 text-white" />
                  </div>
                  <span className="text-sm font-medium text-success-600">Tipo de Banco</span>
                </div>
                
                <div className="w-16 h-0.5 bg-primary-500"></div>

                <div className="flex items-center gap-2">
                  <div className="w-8 h-8 rounded-full bg-primary-500 flex items-center justify-center">
                    <span className="text-sm font-bold text-dark-900">3</span>
                  </div>
                  <span className="text-sm font-medium text-dark-700">Verificação</span>
                </div>
                
                <div className="w-16 h-0.5 bg-gray-300"></div>
                
                <div className="flex items-center gap-2">
                  <div className="w-8 h-8 rounded-full bg-gray-300 flex items-center justify-center">
                    <span className="text-sm font-bold text-gray-500">4</span>
                  </div>
                  <span className="text-sm font-medium text-gray-500">Criação</span>
                </div>
              </div>
            </div>

            {/* Informações Iniciais */}
            {status === 'idle' && (
              <div className="space-y-8 animate-fade-in">
                <div className="text-center transform-gpu">
                  <div className="w-24 h-24 mx-auto bg-gray-100 rounded-full flex items-center justify-center mb-6">
                    <Database className="w-12 h-12 text-gray-400" />
                  </div>
                  <h2 className="text-2xl font-bold text-gray-800 mb-3">
                    Verificação do SQL Server LocalDB
                  </h2>
                  <p className="text-gray-600 text-base max-w-2xl mx-auto">
                    Vamos verificar se o SQL Server LocalDB está instalado no seu computador.
                    Esta etapa apenas verifica a instalação, sem criar bancos ou tabelas.
                  </p>
                </div>

                {/* Info Box */}
                <div className="bg-blue-50 border-2 border-blue-200 rounded-xl p-6">
                  <h3 className="text-lg font-semibold text-blue-900 mb-4 flex items-center gap-2">
                    <Terminal className="w-5 h-5" />
                    O que será verificado:
                  </h3>
                  <ul className="space-y-3">
                    <li className="flex items-start gap-3">
                      <div className="w-6 h-6 rounded-full bg-blue-200 flex items-center justify-center flex-shrink-0 mt-0.5">
                        <span className="text-blue-700 text-sm font-bold">1</span>
                      </div>
                      <div>
                        <p className="text-blue-900 font-medium">Verificar se o LocalDB está instalado</p>
                        <p className="text-sm text-blue-700 mt-1">O sistema vai procurar pelo SQL Server LocalDB no seu computador</p>
                      </div>
                    </li>
                    <li className="flex items-start gap-3">
                      <div className="w-6 h-6 rounded-full bg-blue-200 flex items-center justify-center flex-shrink-0 mt-0.5">
                        <span className="text-blue-700 text-sm font-bold">2</span>
                      </div>
                      <div>
                        <p className="text-blue-900 font-medium">Obter informações da instalação</p>
                        <p className="text-sm text-blue-700 mt-1">Versão, caminho de instalação e instâncias disponíveis</p>
                      </div>
                    </li>
                    <li className="flex items-start gap-3">
                      <div className="w-6 h-6 rounded-full bg-blue-200 flex items-center justify-center flex-shrink-0 mt-0.5">
                        <span className="text-blue-700 text-sm font-bold">3</span>
                      </div>
                      <div>
                        <p className="text-blue-900 font-medium">Instalar manualmente se necessário</p>
                        <p className="text-sm text-blue-700 mt-1">Se não estiver instalado, forneceremos um link para download</p>
                      </div>
                    </li>
                  </ul>
                </div>

                {/* Botões */}
                <div className="flex items-center gap-4 mt-8">
                  <button
                    onClick={onBack}
                    className="flex-1 bg-white text-gray-700 font-semibold py-4 px-6 rounded-xl border-2 border-gray-300 hover:bg-gray-50 hover:border-gray-400 focus:outline-none focus:ring-2 focus:ring-gray-400 focus:ring-offset-2 transition-all duration-200 shadow-sm hover:shadow-md"
                  >
                    Voltar
                  </button>

                  <button
                    onClick={handleVerifyLocalDb}
                    className="flex-1 bg-gradient-to-r from-primary-500 to-primary-600 text-white font-semibold py-4 px-6 rounded-xl hover:from-primary-600 hover:to-primary-700 focus:outline-none focus:ring-2 focus:ring-primary-500 focus:ring-offset-2 transition-all duration-200 shadow-lg hover:shadow-xl hover:-translate-y-0.5 active:translate-y-0"
                  >
                    Verificar LocalDB
                  </button>
                </div>
              </div>
            )}

            {/* Status de Execução */}
            {status !== 'idle' && (
              <div className="space-y-6 animate-fade-in">
                {/* Ícone de Status */}
                <div className={`w-24 h-24 mx-auto rounded-full flex items-center justify-center ${getStatusColor()}`}>
                  {getStatusIcon()}
                </div>

                {/* Mensagem de Status */}
                <div className="text-center transform-gpu">
                  <h3 className="text-2xl font-bold text-gray-800 mb-2">
                    {getStatusTitle()}
                  </h3>
                  <p className="text-gray-600 text-base">
                    {statusMessage}
                  </p>
                </div>

                {/* Guia de Instalação Manual (se não instalado) */}
                {status === 'notInstalled' && (
                  <div className="bg-yellow-50 border-2 border-yellow-300 rounded-xl p-6 space-y-4">
                    <div className="flex items-start gap-3">
                      <Download className="w-6 h-6 text-yellow-700 flex-shrink-0 mt-1" />
                      <div className="flex-1">
                        <h3 className="text-lg font-semibold text-yellow-900 mb-2">
                          Como Instalar o LocalDB
                        </h3>
                        <ol className="space-y-3 text-yellow-800">
                          <li className="flex items-start gap-2">
                            <span className="font-bold flex-shrink-0">1.</span>
                            <span>Clique no botão abaixo para baixar o SQL Server Express LocalDB</span>
                          </li>
                          <li className="flex items-start gap-2">
                            <span className="font-bold flex-shrink-0">2.</span>
                            <span>Execute o instalador baixado e siga as instruções na tela</span>
                          </li>
                          <li className="flex items-start gap-2">
                            <span className="font-bold flex-shrink-0">3.</span>
                            <span>Após concluir a instalação, clique em "Verificar Novamente"</span>
                          </li>
                        </ol>
                      </div>
                    </div>

                    <button
                      onClick={handleDownloadLocalDb}
                      className="w-full bg-gradient-to-r from-yellow-500 to-yellow-600 text-white font-semibold py-3 px-6 rounded-xl hover:from-yellow-600 hover:to-yellow-700 focus:outline-none focus:ring-2 focus:ring-yellow-500 focus:ring-offset-2 transition-all duration-200 shadow-lg flex items-center justify-center gap-2"
                    >
                      <Download className="w-5 h-5" />
                      Baixar SQL Server LocalDB
                      <ExternalLink className="w-4 h-4" />
                    </button>

                    <p className="text-xs text-yellow-700 text-center">
                      Download direto: <code className="bg-yellow-100 px-2 py-1 rounded text-xs">SqlLocalDB.msi</code>
                    </p>
                  </div>
                )}

                {/* Detalhes do LocalDB (se instalado) */}
                {status === 'installed' && localDbDetails && (
                  <div className="bg-green-50 border-2 border-green-200 rounded-xl p-6">
                    <h3 className="text-lg font-semibold text-green-900 mb-4">
                      ✓ Detalhes da Instalação:
                    </h3>
                    <div className="space-y-2 text-green-800">
                      <p><strong>Versão:</strong> {localDbDetails.version}</p>
                      {localDbDetails.instances.length > 0 && (
                        <p><strong>Instâncias:</strong> {localDbDetails.instances.join(', ')}</p>
                      )}
                    </div>
                  </div>
                )}

                {/* Console-like Output */}
                <div className="bg-gray-900 rounded-xl border-2 border-gray-700 overflow-hidden shadow-2xl">
                  {/* Console Header */}
                  <div className="bg-gray-800 px-4 py-2 border-b border-gray-700 flex items-center gap-2">
                    <Terminal className="w-4 h-4 text-gray-400" />
                    <span className="text-sm font-mono text-gray-300">MH ACESSO - Verificação LocalDB</span>
                    <div className="ml-auto flex items-center gap-2">
                      <div className="w-3 h-3 rounded-full bg-red-500"></div>
                      <div className="w-3 h-3 rounded-full bg-yellow-500"></div>
                      <div className="w-3 h-3 rounded-full bg-green-500"></div>
                    </div>
                  </div>

                  {/* Console Content */}
                  <div className="p-4 font-mono text-sm max-h-80 overflow-y-auto custom-scrollbar">
                    {consoleLogs.length === 0 ? (
                      <div className="text-gray-500 italic">Aguardando verificação...</div>
                    ) : (
                      consoleLogs.map((log) => (
                        <div 
                          key={log.id}
                          className={`mb-2 ${getLogColor(log.type)} flex items-start gap-2 animate-fade-in`}
                        >
                          <span className="flex-shrink-0 font-bold">{getLogPrefix(log.type)}</span>
                          <span className="flex-1">{log.message}</span>
                        </div>
                      ))
                    )}
                  </div>
                </div>

                {/* Botões de Ação */}
                <div className="flex items-center gap-4 pt-4">
                  <button
                    onClick={onBack}
                    className="flex-1 bg-white text-gray-700 font-semibold py-3 px-6 rounded-xl border-2 border-gray-300 hover:bg-gray-50 transition-all duration-200"
                  >
                    Voltar
                  </button>
                  
                  {status === 'notInstalled' && (
                    <button
                      onClick={handleVerifyLocalDb}
                      className="flex-1 bg-gradient-to-r from-primary-500 to-primary-600 text-white font-semibold py-3 px-6 rounded-xl hover:from-primary-600 hover:to-primary-700 transition-all duration-200 shadow-lg"
                    >
                      Verificar Novamente
                    </button>
                  )}
                  
                  {status === 'installed' && (
                    <button
                      onClick={onComplete}
                      className="flex-1 bg-gradient-to-r from-success-500 to-success-600 text-white font-semibold py-3 px-6 rounded-xl hover:from-success-600 hover:to-success-700 transition-all duration-200 shadow-lg flex items-center justify-center gap-2"
                    >
                      Avançar
                      <ArrowRight className="w-5 h-5" />
                    </button>
                  )}
                  
                  {status === 'error' && (
                    <button
                      onClick={handleVerifyLocalDb}
                      className="flex-1 bg-gradient-to-r from-error-500 to-error-600 text-white font-semibold py-3 px-6 rounded-xl hover:from-error-600 hover:to-error-700 transition-all duration-200 shadow-lg"
                    >
                      Tentar Novamente
                    </button>
                  )}
                </div>
              </div>
            )}
          </div>
        </div>

        {/* Footer */}
        <div className="text-center mt-6 text-sm text-gray-500 animate-fade-in">
          <p>© 2026 MH ACESSO. Todos os direitos reservados.</p>
        </div>
      </div>
    </div>
  );
}


