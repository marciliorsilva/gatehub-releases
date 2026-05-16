import { useState, useEffect, useRef } from 'react';
import { Database, CheckCircle, Loader, AlertCircle, Terminal } from 'lucide-react';
import { createLocalDatabase, createNetworkDatabase, type NetworkDatabaseConfig } from '../services/databaseSetupService';
import { useSetup, type DatabaseType } from '../../../app/contexts/SetupContext';

interface SetupProgressProps {
  onComplete: () => void;
  onBack: () => void;
  databaseType: DatabaseType;
}

type SetupStatus = 'idle' | 'checking' | 'creating' | 'success' | 'error';

interface ConsoleLog {
  id: number;
  type: 'info' | 'success' | 'error' | 'command';
  message: string;
  timestamp: Date;
}

interface SetupStep {
  id: string;
  title: string;
  description: string;
  status: 'pending' | 'inProgress' | 'completed' | 'error';
}

export function SetupProgress({ onComplete, onBack, databaseType }: SetupProgressProps) {
  const { setupState } = useSetup();
  const [status, setStatus] = useState<SetupStatus>('idle');
  const [statusMessage, setStatusMessage] = useState('');
  const [progress, setProgress] = useState(0);
  const [consoleLogs, setConsoleLogs] = useState<ConsoleLog[]>([]);
  const [steps, setSteps] = useState<SetupStep[]>([
    {
      id: 'check-database',
      title: 'Verificar banco de dados',
      description: 'Verificando banco de dados',
      status: 'pending'
    },
    {
      id: 'create-database',
      title: 'Criar banco de dados',
      description: 'Criando banco de dados',
      status: 'pending'
    },
    {
      id: 'create-tables',
      title: 'Criar tabelas',
      description: 'Criando estrutura de tabelas',
      status: 'pending'
    }
  ]);
  const consoleEndRef = useRef<HTMLDivElement>(null);
  const logIdCounter = useRef(0);

  const clearNetworkPassword = () => {
    sessionStorage.removeItem('mhacesso:network-password');
  };

  useEffect(() => {
    return () => {
      if (databaseType === 'network') {
        clearNetworkPassword();
      }
    };
  }, [databaseType]);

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

  const updateStepStatus = (stepId: string, status: SetupStep['status']) => {
    setSteps(prev => prev.map(step => 
      step.id === stepId ? { ...step, status } : step
    ));
  };

  const handleStartSetup = async () => {
    setConsoleLogs([]); // Limpar logs anteriores
    
    try {
      setStatus('checking');
      setStatusMessage('Iniciando configuração do banco de dados...');
      setProgress(10);

      addLog('command', '> Iniciando processo de configuração...');
      
      // Logs diferentes baseados no tipo de banco
      if (databaseType === 'local') {
        addLog('info', 'Conectando à instância (localdb)\\MSSQLLocalDB');
      } else if (databaseType === 'network' && setupState.databaseConfig) {
        const servidor = setupState.databaseConfig.servidor || 'servidor desconhecido';
        addLog('info', `Conectando ao servidor: ${servidor}`);
      }
      
      // ETAPA 1: Verificar se banco existe
      updateStepStatus('check-database', 'inProgress');
      addLog('command', '> Verificando banco de dados...');
      
      await new Promise(resolve => setTimeout(resolve, 500));
      setProgress(25);

      // ETAPA 2: Criar banco de dados
      setStatus('creating');
      setStatusMessage('Criando banco de dados e tabelas...');
      updateStepStatus('check-database', 'completed');
      updateStepStatus('create-database', 'inProgress');
      
      addLog('command', '> Criando banco de dados...');
      
      console.log('[Setup] Tipo de banco:', databaseType);
      console.log('[Setup] Configuração:', setupState.databaseConfig);
      
      let createResult;
      
      if (databaseType === 'local') {
        console.log('[Setup] Criando banco de dados local');
        createResult = await createLocalDatabase();
      } else if (databaseType === 'network') {
        console.log('[Setup] Criando banco de dados em rede');
        
        if (!setupState.databaseConfig) {
          throw new Error('Configuração de rede não encontrada');
        }
        
        // Recuperar senha do sessionStorage
        const senha = sessionStorage.getItem('mhacesso:network-password') || '';
        
        if (!senha) {
          throw new Error('Senha não encontrada. Por favor, volte e teste a conexão novamente.');
        }
        
        const networkConfig: NetworkDatabaseConfig = {
          servidor: setupState.databaseConfig.servidor || '',
          banco: setupState.databaseConfig.banco || '',
          usuario: setupState.databaseConfig.usuario || '',
          senha: senha
        };
        
        console.log('[Setup] Config de rede (sem senha):', { 
          servidor: networkConfig.servidor, 
          banco: networkConfig.banco, 
          usuario: networkConfig.usuario 
        });
        
        createResult = await createNetworkDatabase(networkConfig);
        
        // Limpar senha do sessionStorage após uso
        clearNetworkPassword();
      } else {
        throw new Error('Tipo de banco desconhecido');
      }
      
      console.log('[Setup] Resultado da criação:', createResult);

      if (!createResult.success) {
        addLog('error', `✗ Erro ao criar banco: ${createResult.message}`);
        updateStepStatus('create-database', 'error');
        setStatus('error');
        setStatusMessage(createResult.message);
        setProgress(0);
        return;
      }

      setProgress(50);
      addLog('success', '✓ Banco de dados criado com sucesso');
      updateStepStatus('create-database', 'completed');
      
      await new Promise(resolve => setTimeout(resolve, 500));

      // ETAPA 3: Criar tabelas
      updateStepStatus('create-tables', 'inProgress');
      addLog('command', '> Criando estrutura de tabelas...');
      
      setProgress(60);
      await new Promise(resolve => setTimeout(resolve, 800));
      
      addLog('success', '✓ Tabelas criadas com sucesso');
      setProgress(80);
      
      updateStepStatus('create-tables', 'completed');
      await new Promise(resolve => setTimeout(resolve, 300));

      // ETAPA 4: Inserir dados iniciais
      updateStepStatus('insert-data', 'inProgress');
      addLog('command', '> Configurando dados iniciais...');
      
      setProgress(90);
      await new Promise(resolve => setTimeout(resolve, 500));
      
      addLog('success', '✓ Dados iniciais configurados');
      
      setProgress(95);
      await new Promise(resolve => setTimeout(resolve, 300));
      
      updateStepStatus('insert-data', 'completed');

      // ETAPA 5: Sucesso
      setStatus('success');
      setStatusMessage('Configuração concluída com sucesso!');
      setProgress(100);

      if (createResult.database) {
        addLog('success', '✓ Configuração concluída com sucesso!');
        addLog('info', `Instância: ${createResult.database.instance}`);
        addLog('info', `Usuários cadastrados: ${createResult.database.userCount}`);
        console.log('[Setup] Banco criado:', createResult.database);
      } else {
        addLog('success', '✓ Configuração concluída com sucesso!');
      }

      // Aguardar 2 segundos antes de prosseguir
      await new Promise(resolve => setTimeout(resolve, 2000));
      onComplete();
    } catch (error) {
      if (databaseType === 'network') {
        clearNetworkPassword();
      }
      console.error('[Setup] Erro durante configuração:', error);
      addLog('error', `✗ ERRO: ${error instanceof Error ? error.message : 'Erro desconhecido'}`);
      setStatus('error');
      setStatusMessage(error instanceof Error ? error.message : 'Erro desconhecido');
      setProgress(0);
      
      // Marcar steps como erro
      steps.forEach(step => {
        if (step.status === 'inProgress') {
          updateStepStatus(step.id, 'error');
        }
      });
    }
  };

  const getStatusIcon = () => {
    switch (status) {
      case 'checking':
      case 'creating':
        return <Loader className="w-16 h-16 text-primary-500 animate-spin" />;
      case 'success':
        return <CheckCircle className="w-16 h-16 text-success-600" />;
      case 'error':
        return <AlertCircle className="w-16 h-16 text-error-600" />;
      default:
        return <Database className="w-16 h-16 text-gray-400" />;
    }
  };

  const getStatusColor = () => {
    switch (status) {
      case 'checking':
      case 'creating':
        return 'bg-primary-50';
      case 'success':
        return 'bg-success-50';
      case 'error':
        return 'bg-error-50';
      default:
        return 'bg-gray-50';
    }
  };

  const getStatusTitle = () => {
    switch (status) {
      case 'checking':
        return 'Verificando Banco de Dados';
      case 'creating':
        return 'Criando Estrutura';
      case 'success':
        return 'Configuração Concluída!';
      case 'error':
        return 'Erro na Configuração';
      default:
        return 'Criação do Banco de Dados';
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
      default:
        return '•';
    }
  };

  const getStepIcon = (stepStatus: SetupStep['status']) => {
    switch (stepStatus) {
      case 'completed':
        return <CheckCircle className="w-5 h-5 text-success-600" />;
      case 'inProgress':
        return <Loader className="w-5 h-5 text-primary-500 animate-spin" />;
      case 'error':
        return <AlertCircle className="w-5 h-5 text-error-600" />;
      default:
        return <div className="w-5 h-5 rounded-full border-2 border-gray-300"></div>;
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
            <h1 className="text-3xl font-bold text-white mb-2">Criação do Banco de Dados</h1>
            <p className="text-dark-300 text-base">Configurando estrutura do banco de dados</p>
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
                
                <div className="w-16 h-0.5 bg-success-500"></div>
                
                <div className="flex items-center gap-2">
                  <div className="w-8 h-8 rounded-full bg-success-500 flex items-center justify-center">
                    <CheckCircle className="w-5 h-5 text-white" />
                  </div>
                  <span className="text-sm font-medium text-success-600">Verificação</span>
                </div>
                
                <div className="w-16 h-0.5 bg-primary-500"></div>

                <div className="flex items-center gap-2">
                  <div className="w-8 h-8 rounded-full bg-primary-500 flex items-center justify-center">
                    <span className="text-sm font-bold text-dark-900">4</span>
                  </div>
                  <span className="text-sm font-medium text-dark-700">Criação</span>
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
                    Criar Banco de Dados e Tabelas
                  </h2>
                  <p className="text-gray-600 text-base max-w-2xl mx-auto">
                    Agora vamos criar o banco de dados e todas as tabelas necessárias
                    para o funcionamento do sistema.
                  </p>
                </div>

                {/* Steps Box */}
                <div className="bg-blue-50 border-2 border-blue-200 rounded-xl p-6">
                  <h3 className="text-lg font-semibold text-blue-900 mb-4 flex items-center gap-2">
                    <Terminal className="w-5 h-5" />
                    Etapas de Configuração:
                  </h3>
                  <ul className="space-y-3">
                    {steps.map((step, index) => (
                      <li key={step.id} className="flex items-start gap-3">
                        <div className="w-6 h-6 rounded-full bg-blue-200 flex items-center justify-center flex-shrink-0 mt-0.5">
                          <span className="text-blue-700 text-sm font-bold">{index + 1}</span>
                        </div>
                        <div>
                          <p className="text-blue-900 font-medium">{step.title}</p>
                        </div>
                      </li>
                    ))}
                  </ul>
                </div>

                {/* Informação Adicional */}
                <div className="bg-green-50 border border-green-200 rounded-xl p-4">
                  <p className="text-sm text-green-800 text-center transform-gpu">
                    ✓ <strong>O processo verifica automaticamente</strong> se o banco e as tabelas já existem para evitar duplicações.
                  </p>
                </div>

                {/* Botões */}
                <div className="flex items-center gap-4 mt-8">
                  <button
                    onClick={() => {
                      if (databaseType === 'network') {
                        clearNetworkPassword();
                      }
                      onBack();
                    }}
                    className="flex-1 bg-white text-gray-700 font-semibold py-4 px-6 rounded-xl border-2 border-gray-300 hover:bg-gray-50 hover:border-gray-400 focus:outline-none focus:ring-2 focus:ring-gray-400 focus:ring-offset-2 transition-all duration-200 shadow-sm hover:shadow-md"
                  >
                    Voltar
                  </button>

                  <button
                    onClick={handleStartSetup}
                    className="flex-1 bg-gradient-to-r from-primary-500 to-primary-600 text-white font-semibold py-4 px-6 rounded-xl hover:from-primary-600 hover:to-primary-700 focus:outline-none focus:ring-2 focus:ring-primary-500 focus:ring-offset-2 transition-all duration-200 shadow-lg hover:shadow-xl hover:-translate-y-0.5 active:translate-y-0"
                  >
                    Criar Banco de Dados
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

                {/* Barra de Progresso */}
                {status !== 'error' && (
                  <div className="space-y-3">
                    <div className="w-full bg-gray-200 rounded-full h-3 overflow-hidden">
                      <div 
                        className={`h-full transition-all duration-500 ease-out ${
                          status === 'success' 
                            ? 'bg-gradient-to-r from-success-500 to-success-600' 
                            : 'bg-gradient-to-r from-primary-500 to-primary-600'
                        }`}
                        style={{ width: `${progress}%` }}
                      ></div>
                    </div>
                    <p className="text-center text-sm font-medium text-gray-600">{progress}%</p>
                  </div>
                )}

                {/* Steps Progress */}
                <div className="bg-gray-50 rounded-xl p-6 space-y-3">
                  {steps.map((step) => (
                    <div key={step.id} className="flex items-center gap-3">
                      {getStepIcon(step.status)}
                      <div className="flex-1">
                        <p className={`text-sm font-medium ${
                          step.status === 'completed' ? 'text-success-700' :
                          step.status === 'inProgress' ? 'text-dark-700' :
                          step.status === 'error' ? 'text-error-700' :
                          'text-gray-600'
                        }`}>
                          {step.title}
                        </p>
                      </div>
                    </div>
                  ))}
                </div>

                {/* Console-like Output */}
                <div className="bg-gray-900 rounded-xl border-2 border-gray-700 overflow-hidden shadow-2xl">
                  {/* Console Header */}
                  <div className="bg-gray-800 px-4 py-2 border-b border-gray-700 flex items-center gap-2">
                    <Terminal className="w-4 h-4 text-gray-400" />
                    <span className="text-sm font-mono text-gray-300">MH ACESSO - Criação do Banco</span>
                    <div className="ml-auto flex items-center gap-2">
                      <div className="w-3 h-3 rounded-full bg-red-500"></div>
                      <div className="w-3 h-3 rounded-full bg-yellow-500"></div>
                      <div className="w-3 h-3 rounded-full bg-green-500"></div>
                    </div>
                  </div>

                  {/* Console Content */}
                  <div className="p-4 font-mono text-sm max-h-80 overflow-y-auto custom-scrollbar">
                    {consoleLogs.length === 0 ? (
                      <div className="text-gray-500 italic">Aguardando início da configuração...</div>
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
                    <div ref={consoleEndRef} />
                  </div>
                </div>

                {/* Botões de Ação (apenas em caso de erro) */}
                {status === 'error' && (
                  <div className="flex items-center gap-4 pt-4">
                    <button
                      onClick={() => {
                        if (databaseType === 'network') {
                          clearNetworkPassword();
                        }
                        onBack();
                      }}
                      className="flex-1 bg-white text-gray-700 font-semibold py-3 px-6 rounded-xl border-2 border-gray-300 hover:bg-gray-50 transition-all duration-200"
                    >
                      Voltar
                    </button>
                    <button
                      onClick={handleStartSetup}
                      className="flex-1 bg-gradient-to-r from-error-500 to-error-600 text-white font-semibold py-3 px-6 rounded-xl hover:from-error-600 hover:to-error-700 transition-all duration-200 shadow-lg"
                    >
                      Tentar Novamente
                    </button>
                  </div>
                )}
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
