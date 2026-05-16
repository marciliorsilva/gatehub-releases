import { useState, useEffect } from 'react';
import { Database, Server, CheckCircle, AlertCircle, Save, AlertTriangle, Info } from 'lucide-react';
import { databaseConfigService, type DatabaseConfig } from '../../setup/services/databaseConfigService';

interface ConfiguracaoBancoDadosProps {
  showHeader?: boolean;
}

export function ConfiguracaoBancoDados({ showHeader = true }: ConfiguracaoBancoDadosProps) {
  const [loading, setLoading] = useState(false);
  const [testing, setTesting] = useState(false);
  const [saving, setSaving] = useState(false);
  const [message, setMessage] = useState<{ type: 'success' | 'error'; text: string } | null>(null);
  
  const [databaseType, setDatabaseType] = useState<'local' | 'network'>('local');
  const [networkConfig, setNetworkConfig] = useState({
    server: '',
    port: '',
    database: 'MHAcessoDB',
    username: '',
    password: '',
    integratedSecurity: false
  });

  // Carregar configuração atual
  useEffect(() => {
    loadCurrentConfig();
  }, []);

  const loadCurrentConfig = async () => {
    try {
      setLoading(true);
      console.log('[ConfiguracaoBancoDados] Carregando configuração...');
      
      const config = await databaseConfigService.getConfig();
      
      setDatabaseType(config.type);
      
      if (config.type === 'network') {
        setNetworkConfig({
          server: config.server || '',
          port: config.port || '',
          database: config.database || 'MHAcessoDB',
          username: config.username || '',
          password: '', // Não retorna senha
          integratedSecurity: config.integratedSecurity || false
        });
      }
      
      setLoading(false);
    } catch (error) {
      console.error('[ConfiguracaoBancoDados] Erro ao carregar:', error);
      const errorMessage = error instanceof Error ? error.message : 'Erro ao carregar configuração';
      setMessage({ type: 'error', text: errorMessage });
      setLoading(false);
    }
  };

  const handleTestConnection = async () => {
    try {
      setTesting(true);
      setMessage(null);

      if (databaseType === 'network') {
        if (!networkConfig.server || !networkConfig.database) {
          setMessage({ type: 'error', text: 'Preencha o servidor e o banco de dados' });
          return;
        }

        if (!networkConfig.username || !networkConfig.password) {
          setMessage({ type: 'error', text: 'Preencha usuário e senha' });
          return;
        }
      }

      const config: DatabaseConfig = {
        type: databaseType,
        ...(databaseType === 'network' && {
          server: networkConfig.server,
          port: networkConfig.port || undefined,
          database: networkConfig.database,
          username: networkConfig.username,
          password: networkConfig.password,
          integratedSecurity: false
        })
      };

      const message = await databaseConfigService.testConnection(config);
      setMessage({ type: 'success', text: message });
    } catch (error) {
      console.error('[ConfiguracaoBancoDados] Erro ao testar:', error);
      const errorMessage = error instanceof Error ? error.message : 'Erro ao testar conexão';
      setMessage({ type: 'error', text: errorMessage });
    } finally {
      setTesting(false);
    }
  };

  const handleSave = async () => {
    try {
      setSaving(true);
      setMessage(null);

      const config: DatabaseConfig = {
        type: databaseType,
        ...(databaseType === 'network' && {
          server: networkConfig.server,
          port: networkConfig.port || undefined,
          database: networkConfig.database,
          username: networkConfig.username,
          password: networkConfig.password,
          integratedSecurity: false
        })
      };

      const message = await databaseConfigService.saveConfig(config);
      setMessage({ type: 'success', text: message });
    } catch (error) {
      console.error('[ConfiguracaoBancoDados] Erro ao salvar:', error);
      const errorMessage = error instanceof Error ? error.message : 'Erro ao salvar configuração';
      setMessage({ type: 'error', text: errorMessage });
    } finally {
      setSaving(false);
    }
  };

  if (loading) {
    return (
      <div className="flex items-center justify-center h-64">
        <div className="animate-spin rounded-full h-12 w-12 border-b-2 border-primary-600"></div>
      </div>
    );
  }

  return (
    <div className={showHeader ? 'p-6' : 'p-6'}>
      {showHeader && (
        <div className="mb-6">
          <h3 className="text-xl font-semibold text-gray-800 mb-2">Configuração do Banco de Dados</h3>
          <p className="text-gray-600 text-sm">Selecione o tipo de banco de dados e configure a conexão</p>
        </div>
      )}

      {/* Mensagem de feedback */}
      {message && (
        <div className={`mb-6 p-4 rounded-lg flex items-start gap-3 animate-fade-in ${
          message.type === 'success' 
            ? 'bg-success-50 border border-success-200' 
            : 'bg-error-50 border border-error-200'
        }`}>
          {message.type === 'success' ? (
            <CheckCircle className="w-5 h-5 text-success-600 flex-shrink-0 mt-0.5" />
          ) : (
            <AlertCircle className="w-5 h-5 text-error-600 flex-shrink-0 mt-0.5" />
          )}
          <p className={`text-sm font-medium ${
            message.type === 'success' ? 'text-success-800' : 'text-error-800'
          }`}>
            {message.text}
          </p>
        </div>
      )}

      {/* Seleção do tipo de banco */}
      <div className="mb-6">
        <label className="block text-sm font-medium text-gray-700 mb-3">
          Tipo de Banco de Dados
        </label>
        
        <div className="grid grid-cols-2 gap-4">
          {/* Banco Local */}
          <button
            onClick={() => setDatabaseType('local')}
            className={`p-4 border-2 rounded-lg transition-all ${
              databaseType === 'local'
                ? 'border-primary-500 bg-primary-50'
                : 'border-gray-200 hover:border-gray-300'
            }`}
          >
            <div className="flex items-start gap-3">
              <Database className={`w-6 h-6 flex-shrink-0 ${
                databaseType === 'local' ? 'text-primary-600' : 'text-gray-400'
              }`} />
              <div className="text-left">
                <h4 className={`font-semibold mb-1 ${
                  databaseType === 'local' ? 'text-primary-900' : 'text-gray-800'
                }`}>
                  Banco Local (LocalDB)
                </h4>
                <p className="text-xs text-gray-600">
                  SQL Server LocalDB - instalado localmente neste computador
                </p>
              </div>
            </div>
          </button>

          {/* Banco de Rede */}
          <button
            onClick={() => setDatabaseType('network')}
            className={`p-4 border-2 rounded-lg transition-all ${
              databaseType === 'network'
                ? 'border-primary-500 bg-primary-50'
                : 'border-gray-200 hover:border-gray-300'
            }`}
          >
            <div className="flex items-start gap-3">
              <Server className={`w-6 h-6 flex-shrink-0 ${
                databaseType === 'network' ? 'text-primary-600' : 'text-gray-400'
              }`} />
              <div className="text-left">
                <h4 className={`font-semibold mb-1 ${
                  databaseType === 'network' ? 'text-primary-900' : 'text-gray-800'
                }`}>
                  Banco de Rede
                </h4>
                <p className="text-xs text-gray-600">
                  SQL Server em servidor de rede - compartilhado entre terminais
                </p>
              </div>
            </div>
          </button>
        </div>
      </div>

      {/* Configuração do Banco Local */}
      {databaseType === 'local' && (
        <div className="bg-blue-50 border border-blue-200 rounded-lg p-4 mb-6">
          <div className="flex items-start gap-3">
            <Database className="w-5 h-5 text-blue-600 flex-shrink-0 mt-0.5" />
            <div>
              <h4 className="font-semibold text-blue-900 mb-1">Banco Local (LocalDB)</h4>
              <p className="text-sm text-blue-800 mb-2">
                O banco será criado automaticamente em:
              </p>
              <code className="block bg-blue-100 px-3 py-2 rounded text-xs text-blue-900 font-mono">
                Server=(localdb)\MSSQLLocalDB;Database=MHAcessoDB;Integrated Security=true
              </code>
              <div className="flex items-start gap-2 mt-2">
                <AlertTriangle className="w-4 h-4 text-blue-700 flex-shrink-0 mt-0.5" />
                <p className="text-xs text-blue-700">
                  Este banco é isolado e funciona apenas neste computador. Não é compartilhado com outros terminais.
                </p>
              </div>
            </div>
          </div>
        </div>
      )}

      {/* Configuração do Banco de Rede */}
      {databaseType === 'network' && (
        <div className="space-y-4 mb-6">
          <div className="bg-yellow-50 border border-yellow-200 rounded-lg p-4 mb-4">
            <div className="flex items-start gap-3">
              <AlertCircle className="w-5 h-5 text-yellow-600 flex-shrink-0 mt-0.5" />
              <div>
                <h4 className="font-semibold text-yellow-900 mb-1">Banco de Rede</h4>
                <p className="text-sm text-yellow-800">
                  Configure a conexão com o SQL Server de rede. Este banco será compartilhado entre todos os terminais.
                </p>
              </div>
            </div>
          </div>

          {/* Servidor */}
          <div>
            <label className="block text-sm font-medium text-gray-700 mb-2">
              Servidor *
            </label>
            <input
              type="text"
              value={networkConfig.server}
              onChange={(e) => setNetworkConfig({ ...networkConfig, server: e.target.value })}
              placeholder="Ex: 192.168.1.100 ou SERVIDOR\INSTANCIA"
              className="w-full px-4 py-2 border border-gray-300 rounded-lg focus:ring-2 focus:ring-primary-500 focus:border-transparent"
            />
            <p className="text-xs text-gray-500 mt-1">
              Endereço IP ou nome do servidor SQL Server
            </p>
          </div>

          {/* Porta */}
          <div>
            <label className="block text-sm font-medium text-gray-700 mb-2">
              Porta <span className="text-gray-400 font-normal">(opcional)</span>
            </label>
            <input
              type="text"
              value={networkConfig.port}
              onChange={(e) => setNetworkConfig({ ...networkConfig, port: e.target.value.replace(/\D/g, '') })}
              placeholder="1433 (padrão)"
              maxLength={5}
              className="w-full px-4 py-2 border border-gray-300 rounded-lg focus:ring-2 focus:ring-primary-500 focus:border-transparent"
            />
            <p className="text-xs text-gray-500 mt-1">
              Deixe em branco para usar a porta padrão (1433)
            </p>
          </div>

          {/* Banco de Dados */}
          <div>
            <label className="block text-sm font-medium text-gray-700 mb-2">
              Banco de Dados *
            </label>
            <input
              type="text"
              value={networkConfig.database}
              onChange={(e) => setNetworkConfig({ ...networkConfig, database: e.target.value })}
              placeholder="MHAcessoDB"
              className="w-full px-4 py-2 border border-gray-300 rounded-lg focus:ring-2 focus:ring-primary-500 focus:border-transparent"
            />
          </div>

          {/* Usuário e Senha */}
          <>
            <div>
              <label className="block text-sm font-medium text-gray-700 mb-2">
                Usuário *
              </label>
              <input
                type="text"
                value={networkConfig.username}
                onChange={(e) => setNetworkConfig({ ...networkConfig, username: e.target.value })}
                placeholder="sa"
                className="w-full px-4 py-2 border border-gray-300 rounded-lg focus:ring-2 focus:ring-primary-500 focus:border-transparent"
              />
            </div>

            <div>
              <label className="block text-sm font-medium text-gray-700 mb-2">
                Senha *
              </label>
              <input
                type="password"
                value={networkConfig.password}
                onChange={(e) => setNetworkConfig({ ...networkConfig, password: e.target.value })}
                placeholder="••••••••"
                className="w-full px-4 py-2 border border-gray-300 rounded-lg focus:ring-2 focus:ring-primary-500 focus:border-transparent"
              />
            </div>
          </>
        </div>
      )}

      {/* Botões de ação */}
      <div className="flex items-center gap-3 pt-4 border-t border-gray-200">
        <button
          onClick={handleTestConnection}
          disabled={testing || saving}
          className="px-6 py-2 border border-primary-600 text-primary-600 rounded-lg hover:bg-primary-50 transition-colors disabled:opacity-50 disabled:cursor-not-allowed flex items-center gap-2"
        >
          <Database className="w-4 h-4" />
          <span>{testing ? 'Testando...' : 'Testar Conexão'}</span>
        </button>

        <button
          onClick={handleSave}
          disabled={testing || saving}
          className="px-6 py-2 bg-primary-600 text-white rounded-lg hover:bg-primary-700 transition-colors disabled:opacity-50 disabled:cursor-not-allowed flex items-center gap-2"
        >
          <Save className="w-4 h-4" />
          <span>{saving ? 'Salvando...' : 'Salvar Configuração'}</span>
        </button>
      </div>

      {/* Avisos importantes */}
      <div className="mt-6 p-4 bg-gray-50 border border-gray-200 rounded-lg">
        <div className="flex items-start gap-2 mb-2">
          <Info className="w-5 h-5 text-gray-600 flex-shrink-0" />
          <h4 className="font-semibold text-gray-800 text-sm">Importante:</h4>
        </div>
        <ul className="space-y-1 text-xs text-gray-600 ml-7">
          <li>• Após salvar, <strong>reinicie a aplicação</strong> para aplicar as mudanças</li>
          <li>• Certifique-se de que o SQL Server está acessível na rede</li>
          <li>• O banco será criado automaticamente se não existir</li>
          <li>• Teste a conexão antes de salvar para evitar problemas</li>
        </ul>
      </div>
    </div>
  );
}
