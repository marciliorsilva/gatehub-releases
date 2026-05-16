import { useState } from 'react';
import { FolderOpen, Database, RotateCcw, RefreshCw } from 'lucide-react';
import { ConfiguracaoPastaXML } from './ConfiguracaoPastaXML';
import { ConfiguracaoBancoDados } from './ConfiguracaoBancoDados';
import { AtualizacaoSistema } from './AtualizacaoSistema';
import { ResetSettings } from '../../setup/components/ResetSettings';
import { useAuth } from '../../../app/contexts/AuthContext';

type TabType = 'banco' | 'pastaxml' | 'atualizacao' | 'reset';

export function ConfiguracoesContent() {
  const { user } = useAuth();
  const [activeTab, setActiveTab] = useState<TabType>('banco');

  // Verificar se usuário tem permissão
  const isAdminMaster = user?.role === 'ADMIN_MASTER';
  const isAdmin = user?.role === 'ADMIN' || isAdminMaster;
  const hasXmlPermission = isAdmin;
  const hasUpdatePermission = isAdmin;
  const hasResetPermission = isAdminMaster;

  return (
    <div className="h-full w-full overflow-y-auto bg-gray-50 p-6">
      <div className="max-w-6xl mx-auto">
        {/* Header */}
        <div className="mb-6">
          <h2 className="text-2xl font-semibold text-gray-800">Configurações</h2>
          <p className="text-gray-500 mt-1">Gerencie as configurações do sistema</p>
        </div>

        {/* Tabs */}
        <div className="bg-white rounded-xl border border-gray-200 shadow-sm overflow-hidden">
          {/* Tab Headers */}
          <div className="flex border-b border-gray-200 bg-gray-50">
            {hasXmlPermission && (
              <>
                <button
                  onClick={() => setActiveTab('banco')}
                  className={`flex items-center gap-2 px-6 py-4 text-sm font-medium transition-all ${
                    activeTab === 'banco'
                      ? 'text-primary-600 border-b-2 border-primary-600 bg-white'
                      : 'text-gray-600 hover:text-gray-800 hover:bg-gray-100'
                  }`}
                >
                  <Database className="w-4 h-4" />
                  <span>Banco de Dados</span>
                </button>

                <button
                  onClick={() => setActiveTab('pastaxml')}
                  className={`flex items-center gap-2 px-6 py-4 text-sm font-medium transition-all ${
                    activeTab === 'pastaxml'
                      ? 'text-primary-600 border-b-2 border-primary-600 bg-white'
                      : 'text-gray-600 hover:text-gray-800 hover:bg-gray-100'
                  }`}
                >
                  <FolderOpen className="w-4 h-4" />
                  <span>Pasta XML</span>
                </button>
              </>
            )}

            {hasUpdatePermission && (
              <button
                onClick={() => setActiveTab('atualizacao')}
                className={`flex items-center gap-2 px-6 py-4 text-sm font-medium transition-all ${
                  activeTab === 'atualizacao'
                    ? 'text-primary-600 border-b-2 border-primary-600 bg-white'
                    : 'text-gray-600 hover:text-gray-800 hover:bg-gray-100'
                }`}
              >
                <RefreshCw className="w-4 h-4" />
                <span>Atualização</span>
              </button>
            )}

            {hasResetPermission && (
              <button
                onClick={() => setActiveTab('reset')}
                className={`flex items-center gap-2 px-6 py-4 text-sm font-medium transition-all ${
                  activeTab === 'reset'
                    ? 'text-error-600 border-b-2 border-error-600 bg-white'
                    : 'text-gray-600 hover:text-gray-800 hover:bg-gray-100'
                }`}
              >
                <RotateCcw className="w-4 h-4" />
                <span>Resetar Sistema</span>
              </button>
            )}
          </div>

          {/* Tab Content */}
          <div className="p-6">
            {activeTab === 'banco' && hasXmlPermission && (
              <div className="-m-6">
                <ConfiguracaoBancoDados showHeader={false} />
              </div>
            )}

            {activeTab === 'pastaxml' && hasXmlPermission && (
              <div className="-m-6">
                <ConfiguracaoPastaXML showHeader={false} />
              </div>
            )}

            {activeTab === 'atualizacao' && hasUpdatePermission && (
              <div className="-m-6">
                <AtualizacaoSistema />
              </div>
            )}

            {activeTab === 'reset' && hasResetPermission && <ResetSettings />}
          </div>
        </div>
      </div>
    </div>
  );
}
