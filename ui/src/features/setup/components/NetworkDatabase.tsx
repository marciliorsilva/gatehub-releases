import { useState, useEffect, useRef, useCallback } from 'react';
import { CheckCircle, Loader, AlertCircle, Eye, EyeOff, Terminal, ArrowRight, Server } from 'lucide-react';
import { testNetworkConnection, type NetworkDatabaseConfig } from '../services/databaseSetupService';
import { useSetup } from '../../../app/contexts/SetupContext';

interface NetworkDatabaseProps {
  onComplete: () => void;
  onBack: () => void;
}

type ConnectionStatus = 'idle' | 'testing' | 'success' | 'error';

interface ConsoleLog {
  id: number;
  type: 'info' | 'success' | 'error' | 'command' | 'warning';
  message: string;
  timestamp: Date;
}

export function NetworkDatabase({ onComplete, onBack }: NetworkDatabaseProps) {
  const { updateDatabaseConfig } = useSetup();
  const [servidor, setServidor] = useState('');
  const [porta, setPorta] = useState('');
  const [banco] = useState('MHAcessoDB'); // Nome fixo do banco de dados
  const [usuario, setUsuario] = useState('');
  const [senha, setSenha] = useState('');
  const [showSenha, setShowSenha] = useState(false);
  const [status, setStatus] = useState<ConnectionStatus>('idle');
  const [errorMessage, setErrorMessage] = useState('');
  const [consoleLogs, setConsoleLogs] = useState<ConsoleLog[]>([]);
  const consoleEndRef = useRef<HTMLDivElement>(null);
  const logIdCounter = useRef(0);

  const statusRef = useRef<ConnectionStatus>('idle');
  statusRef.current = status;

  const clearNetworkPassword = useCallback(() => {
    sessionStorage.removeItem('mhacesso:network-password');
  }, []);

  useEffect(() => {
    return () => {
      if (statusRef.current !== 'success') {
        clearNetworkPassword();
      }
    };
  }, [clearNetworkPassword]);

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

  const handleTestConnection = async () => {
    clearNetworkPassword();
    setConsoleLogs([]); // Limpar logs anteriores
    setStatus('testing');
    setErrorMessage('');

    addLog('command', '> Iniciando teste de conexão...');
    addLog('info', `Servidor: ${servidor}${porta ? `:${porta}` : ''}`);
    addLog('info', `Usuário: ${usuario}`);

    const config: NetworkDatabaseConfig = {
      servidor,
      porta: porta || undefined,
      banco,
      usuario,
      senha,
    };

    console.log('[NetworkDB] Testando conexão:', { servidor, banco, usuario });
    
    addLog('command', '> Conectando ao servidor SQL Server...');

    const result = await testNetworkConnection(config);
    console.log('[NetworkDB] Resultado do teste:', result);

    if (result.success) {
      addLog('success', '✓ Conexão estabelecida com sucesso');
      addLog('info', 'Servidor SQL Server acessível');
      addLog('success', '✓ Credenciais validadas');
      
      setStatus('success');
      
      // Salvar configuração no SetupContext (sem senha por segurança)
      updateDatabaseConfig({
        type: 'network',
        servidor,
        porta: porta || undefined,
        banco,
        usuario,
      });

      // Salvar senha temporariamente em sessionStorage para uso no SetupProgress
      // SessionStorage é limpo quando a aba é fechada
      sessionStorage.setItem('mhacesso:network-password', senha);

      console.log('[NetworkDB] Configuração salva no SetupContext');
      addLog('info', 'Configuração salva. Prosseguindo...');
      
      // Aguardar 2 segundos e prosseguir
      setTimeout(() => {
        onComplete();
      }, 2000);
    } else {
      addLog('error', '✗ Falha na conexão');
      addLog('error', result.message);
      if (result.details) {
        addLog('warning', `⚠️ ${result.details}`);
      }
      
      setStatus('error');
      setErrorMessage(result.message);
      console.error('[NetworkDB] Erro na conexão:', result);
    }
  };

  const isFormValid = () => {
    return servidor.trim() !== '' && 
           usuario.trim() !== '' && 
           senha.trim() !== '';
  };

  const getStatusIcon = () => {
    switch (status) {
      case 'testing':
        return <Loader className="w-16 h-16 text-primary-500 animate-spin" />;
      case 'success':
        return <CheckCircle className="w-16 h-16 text-success-600" />;
      case 'error':
        return <AlertCircle className="w-16 h-16 text-error-600" />;
      default:
        return <Server className="w-16 h-16 text-gray-400" />;
    }
  };

  const getStatusColor = () => {
    switch (status) {
      case 'testing':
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
      case 'testing':
        return 'Testando Conexão';
      case 'success':
        return 'Conexão Bem-Sucedida!';
      case 'error':
        return 'Erro na Conexão';
      default:
        return 'Configuração do Banco em Rede';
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
            <h1 className="text-3xl font-bold text-white mb-2">Configuração do Banco em Rede</h1>
            <p className="text-dark-300 text-base">Conecte-se ao servidor SQL Server compartilhado</p>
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
                  <span className="text-sm font-medium text-dark-700">Configuração</span>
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

            {/* Formulário ou Status */}
            {status === 'idle' && (
              <div className="space-y-6 animate-fade-in">
                <div className="text-center mb-8">
                  <div className="w-24 h-24 mx-auto bg-gray-100 rounded-full flex items-center justify-center mb-6">
                    <Server className="w-12 h-12 text-gray-400" />
                  </div>
                  <h2 className="text-2xl font-bold text-gray-800 mb-3">
                    Dados do Servidor SQL Server
                  </h2>
                  <p className="text-gray-600 text-base max-w-2xl mx-auto">
                    Preencha os dados para conectar ao servidor compartilhado.
                    Esta etapa apenas testa a conexão, sem criar o banco ainda.
                  </p>
                </div>

                {/* Info Box */}
                <div className="bg-blue-50 border-2 border-blue-200 rounded-xl p-6">
                  <h3 className="text-lg font-semibold text-blue-900 mb-3 flex items-center gap-2">
                    <Terminal className="w-5 h-5" />
                    Informações necessárias:
                  </h3>
                  <ul className="space-y-2 text-sm text-blue-800">
                    <li className="flex items-start gap-2">
                      <span className="font-bold">•</span>
                      <span><strong>Servidor:</strong> Endereço IP ou nome do servidor SQL Server</span>
                    </li>
                    <li className="flex items-start gap-2">
                      <span className="font-bold">•</span>
                      <span><strong>Usuário:</strong> Usuário com permissão de administrador</span>
                    </li>
                    <li className="flex items-start gap-2">
                      <span className="font-bold">•</span>
                      <span><strong>Senha:</strong> Senha do usuário do banco de dados</span>
                    </li>
                  </ul>
                  <p className="text-sm text-blue-700 mt-3 italic">
                    💡 Se você não tem esses dados, consulte o administrador do servidor.
                  </p>
                </div>

                {/* Campos do Formulário */}
                <div className="space-y-5">
                  {/* Servidor */}
                  <div>
                    <label className="block text-sm font-semibold text-gray-700 mb-2">
                      Servidor <span className="text-error-500">*</span>
                    </label>
                    <input
                      type="text"
                      value={servidor}
                      onChange={(e) => setServidor(e.target.value)}
                      className="w-full px-4 py-3 border-2 border-gray-300 rounded-xl text-gray-800 placeholder-gray-400 focus:outline-none focus:ring-2 focus:ring-primary-500 focus:border-transparent transition-all duration-200"
                      placeholder="Ex: 192.168.1.100 ou servidor.empresa.com"
                    />
                    <p className="text-xs text-gray-500 mt-1.5">
                      Endereço IP ou nome do servidor onde está o SQL Server
                    </p>
                  </div>

                  {/* Porta (opcional) */}
                  <div>
                    <label className="block text-sm font-semibold text-gray-700 mb-2">
                      Porta <span className="text-gray-400 font-normal">(opcional)</span>
                    </label>
                    <input
                      type="text"
                      value={porta}
                      onChange={(e) => setPorta(e.target.value.replace(/\D/g, ''))}
                      className="w-full px-4 py-3 border-2 border-gray-300 rounded-xl text-gray-800 placeholder-gray-400 focus:outline-none focus:ring-2 focus:ring-primary-500 focus:border-transparent transition-all duration-200"
                      placeholder="Ex: 1433 (padrão)"
                      maxLength={5}
                    />
                    <p className="text-xs text-gray-500 mt-1.5">
                      Deixe em branco para usar a porta padrão (1433)
                    </p>
                  </div>

                  {/* Usuário */}
                  <div>
                    <label className="block text-sm font-semibold text-gray-700 mb-2">
                      Usuário <span className="text-error-500">*</span>
                    </label>
                    <input
                      type="text"
                      value={usuario}
                      onChange={(e) => setUsuario(e.target.value)}
                      className="w-full px-4 py-3 border-2 border-gray-300 rounded-xl text-gray-800 placeholder-gray-400 focus:outline-none focus:ring-2 focus:ring-primary-500 focus:border-transparent transition-all duration-200"
                      placeholder="Ex: sa ou admin_mhacesso"
                      autoComplete="username"
                    />
                    <p className="text-xs text-gray-500 mt-1.5">
                      Usuário com permissão para criar bancos no servidor
                    </p>
                  </div>

                  {/* Senha */}
                  <div>
                    <label className="block text-sm font-semibold text-gray-700 mb-2">
                      Senha <span className="text-error-500">*</span>
                    </label>
                    <div className="relative">
                      <input
                        type={showSenha ? 'text' : 'password'}
                        value={senha}
                        onChange={(e) => setSenha(e.target.value)}
                        className="w-full px-4 py-3 pr-12 border-2 border-gray-300 rounded-xl text-gray-800 placeholder-gray-400 focus:outline-none focus:ring-2 focus:ring-primary-500 focus:border-transparent transition-all duration-200"
                        placeholder="••••••••"
                        autoComplete="current-password"
                      />
                      <button
                        type="button"
                        onClick={() => setShowSenha(!showSenha)}
                        className="absolute right-3 top-1/2 -translate-y-1/2 p-2 text-gray-400 hover:text-gray-600 transition-colors duration-200"
                      >
                        {showSenha ? (
                          <EyeOff className="w-5 h-5" />
                        ) : (
                          <Eye className="w-5 h-5" />
                        )}
                      </button>
                    </div>
                    <p className="text-xs text-gray-500 mt-1.5">
                      Senha do usuário do banco de dados
                    </p>
                  </div>
                </div>

                {/* Informação Adicional */}
                <div className="bg-yellow-50 border border-yellow-200 rounded-xl p-4 mt-6">
                  <p className="text-sm text-yellow-800 text-center">
                    ⚠️ <strong>Importante:</strong> Certifique-se de que o servidor SQL Server está acessível na rede e que as credenciais estão corretas.
                  </p>
                </div>

                {/* Botões */}
                <div className="flex items-center gap-4 mt-8">
                  <button
                    onClick={() => {
                      clearNetworkPassword();
                      onBack();
                    }}
                    className="flex-1 bg-white text-gray-700 font-semibold py-4 px-6 rounded-xl border-2 border-gray-300 hover:bg-gray-50 hover:border-gray-400 focus:outline-none focus:ring-2 focus:ring-gray-400 focus:ring-offset-2 transition-all duration-200 shadow-sm hover:shadow-md"
                  >
                    Voltar
                  </button>

                  <button
                    onClick={handleTestConnection}
                    disabled={!isFormValid()}
                    className="flex-1 bg-gradient-to-r from-primary-500 to-primary-600 text-white font-semibold py-4 px-6 rounded-xl hover:from-primary-600 hover:to-primary-700 focus:outline-none focus:ring-2 focus:ring-primary-500 focus:ring-offset-2 transition-all duration-200 disabled:opacity-50 disabled:cursor-not-allowed shadow-lg hover:shadow-xl hover:-translate-y-0.5 active:translate-y-0"
                  >
                    Testar Conexão
                  </button>
                </div>

                {!isFormValid() && (
                  <p className="text-center text-sm text-gray-500 mt-4">
                    Preencha todos os campos para continuar
                  </p>
                )}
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
                    {status === 'testing' && 'Conectando ao servidor SQL Server...'}
                    {status === 'success' && 'Servidor acessível! Prosseguindo com a configuração...'}
                    {status === 'error' && errorMessage}
                  </p>
                </div>

                {/* Detalhes de Sucesso */}
                {status === 'success' && (
                  <div className="bg-green-50 border-2 border-green-200 rounded-xl p-6">
                    <h3 className="text-lg font-semibold text-green-900 mb-4">
                      ✓ Conexão Estabelecida:
                    </h3>
                    <div className="space-y-2 text-green-800">
                      <p><strong>Servidor:</strong> {servidor}</p>
                      <p><strong>Usuário:</strong> {usuario}</p>
                      <p className="text-sm text-green-700 mt-3 italic">
                        Configuração salva. Avançando para criação do banco...
                      </p>
                    </div>
                  </div>
                )}

                {/* Console-like Output */}
                <div className="bg-gray-900 rounded-xl border-2 border-gray-700 overflow-hidden shadow-2xl">
                  {/* Console Header */}
                  <div className="bg-gray-800 px-4 py-2 border-b border-gray-700 flex items-center gap-2">
                    <Terminal className="w-4 h-4 text-gray-400" />
                    <span className="text-sm font-mono text-gray-300">MH ACESSO - Teste de Conexão</span>
                    <div className="ml-auto flex items-center gap-2">
                      <div className="w-3 h-3 rounded-full bg-red-500"></div>
                      <div className="w-3 h-3 rounded-full bg-yellow-500"></div>
                      <div className="w-3 h-3 rounded-full bg-green-500"></div>
                    </div>
                  </div>

                  {/* Console Content */}
                  <div className="p-4 font-mono text-sm max-h-80 overflow-y-auto custom-scrollbar">
                    {consoleLogs.length === 0 ? (
                      <div className="text-gray-500 italic">Aguardando teste de conexão...</div>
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

                {/* Ações em Caso de Erro */}
                {status === 'error' && (
                  <div className="space-y-4">
                    <div className="bg-red-50 border-2 border-red-200 rounded-xl p-6">
                      <h4 className="text-lg font-semibold text-red-900 mb-3">
                        Possíveis Causas:
                      </h4>
                      <ul className="space-y-2 text-sm text-red-800">
                        <li className="flex items-start gap-2">
                          <span className="font-bold">1.</span>
                          <span>Servidor não está acessível na rede</span>
                        </li>
                        <li className="flex items-start gap-2">
                          <span className="font-bold">2.</span>
                          <span>Usuário ou senha incorretos</span>
                        </li>
                        <li className="flex items-start gap-2">
                          <span className="font-bold">3.</span>
                          <span>SQL Server não está rodando no servidor</span>
                        </li>
                        <li className="flex items-start gap-2">
                          <span className="font-bold">4.</span>
                          <span>Firewall bloqueando a porta do SQL Server (padrão: 1433)</span>
                        </li>
                        <li className="flex items-start gap-2">
                          <span className="font-bold">5.</span>
                          <span>Usuário sem permissões suficientes</span>
                        </li>
                      </ul>
                    </div>

                    <div className="flex items-center gap-4">
                      <button
                        onClick={() => {
                          clearNetworkPassword();
                          onBack();
                        }}
                        className="flex-1 bg-white text-gray-700 font-semibold py-3 px-6 rounded-xl border-2 border-gray-300 hover:bg-gray-50 transition-all duration-200"
                      >
                        Voltar
                      </button>
                      <button
                        onClick={() => {
                          setStatus('idle');
                          setConsoleLogs([]);
                        }}
                        className="flex-1 bg-gradient-to-r from-error-500 to-error-600 text-white font-semibold py-3 px-6 rounded-xl hover:from-error-600 hover:to-error-700 transition-all duration-200 shadow-lg"
                      >
                        Corrigir Dados
                      </button>
                    </div>
                  </div>
                )}

                {/* Botão Avançar (apenas quando success) */}
                {status === 'success' && (
                  <button
                    onClick={onComplete}
                    className="w-full bg-gradient-to-r from-success-500 to-success-600 text-white font-semibold py-4 px-6 rounded-xl hover:from-success-600 hover:to-success-700 transition-all duration-200 shadow-lg flex items-center justify-center gap-2"
                  >
                    Avançar
                    <ArrowRight className="w-5 h-5" />
                  </button>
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
