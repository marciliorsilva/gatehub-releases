import { useState } from 'react';
import { HardDrive, Server, ArrowRight, ArrowLeft, CheckCircle } from 'lucide-react';

interface DatabaseTypeProps {
  onContinue: (type: 'local' | 'network') => void;
  onBack: () => void;
}

type DatabaseType = 'local' | 'network';

export function DatabaseType({ onContinue, onBack }: DatabaseTypeProps) {
  const [selectedType, setSelectedType] = useState<DatabaseType | null>(null);

  const handleContinue = () => {
    if (selectedType) {
      onContinue(selectedType);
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
      <div className="relative w-full max-w-4xl">
        <div className="bg-white rounded-2xl shadow-xl border border-gray-200 overflow-hidden">
          {/* Header */}
          <div className="bg-gradient-to-r from-dark-800 to-dark-900 px-8 py-10 text-center transform-gpu">
            <h1 className="text-3xl font-bold text-white mb-2">Tipo de Banco de Dados</h1>
            <p className="text-dark-300 text-base">Escolha onde os dados serão armazenados</p>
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

                <div className="w-16 h-0.5 bg-primary-500"></div>

                <div className="flex items-center gap-2">
                  <div className="w-8 h-8 rounded-full bg-primary-500 flex items-center justify-center">
                    <span className="text-sm font-bold text-dark-900">2</span>
                  </div>
                  <span className="text-sm font-medium text-dark-700">Tipo de Banco</span>
                </div>

                <div className="w-16 h-0.5 bg-gray-300"></div>

                <div className="flex items-center gap-2">
                  <div className="w-8 h-8 rounded-full bg-gray-300 flex items-center justify-center">
                    <span className="text-sm font-bold text-gray-500">3</span>
                  </div>
                  <span className="text-sm text-gray-500">Configuração</span>
                </div>
              </div>
            </div>

            {/* Mensagem Explicativa */}
            <div className="text-center mb-8 animate-fade-in">
              <h2 className="text-2xl font-bold text-gray-800 mb-3">
                Onde você quer armazenar os dados?
              </h2>
              <p className="text-gray-600 text-base max-w-2xl mx-auto">
                Escolha entre armazenamento local (mais simples) ou em rede (compartilhado entre vários computadores).
              </p>
            </div>

            {/* Cards de Opção */}
            <div className="grid grid-cols-2 gap-8 mb-8">
              {/* Banco Local */}
              <button
                onClick={() => setSelectedType('local')}
                className={`group relative p-8 rounded-2xl border-2 transition-all duration-300 text-left ${
                  selectedType === 'local'
                    ? 'border-primary-500 bg-primary-50 shadow-2xl scale-105'
                    : 'border-dark-200 bg-white hover:border-dark-300 hover:shadow-xl hover:scale-102'
                }`}
              >
                {/* Ícone e Checkmark */}
                <div className="flex items-start justify-between mb-6">
                  <div className={`w-20 h-20 rounded-2xl flex items-center justify-center transition-all duration-300 ${
                    selectedType === 'local'
                      ? 'bg-primary-100 scale-110'
                      : 'bg-dark-100 group-hover:bg-dark-200'
                  }`}>
                    <HardDrive className={`w-10 h-10 ${
                      selectedType === 'local' ? 'text-dark-800' : 'text-dark-500'
                    }`} />
                  </div>

                  {selectedType === 'local' && (
                    <div className="w-12 h-12 rounded-full bg-primary-500 flex items-center justify-center animate-scale-in">
                      <CheckCircle className="w-7 h-7 text-dark-900" />
                    </div>
                  )}
                </div>

                {/* Conteúdo */}
                <div>
                  <h3 className="text-2xl font-bold text-gray-800 mb-3">
                    Banco Local
                  </h3>
                  <p className="text-gray-600 mb-6 leading-relaxed">
                    Os dados ficam salvos apenas neste computador.
                    Ideal para uso individual ou quando você não precisa compartilhar informações com outros computadores.
                  </p>

                  {/* Características */}
                  <div className="space-y-3">
                    <div className="flex items-start gap-3">
                      <div className="w-5 h-5 rounded-full bg-success-100 flex items-center justify-center flex-shrink-0 mt-0.5">
                        <span className="text-success-600 text-xs">✓</span>
                      </div>
                      <p className="text-sm text-gray-700">
                        <strong>Não precisa de servidor:</strong> Funciona direto no seu computador
                      </p>
                    </div>
                  </div>
                </div>

                {/* Indicador de Seleção */}
                {selectedType === 'local' && (
                  <div className="mt-6 pt-6 border-t-2 border-primary-300 animate-fade-in">
                    <p className="text-center text-sm font-semibold text-dark-800">
                      ✓ Opção Selecionada
                    </p>
                  </div>
                )}
              </button>

              {/* Banco em Rede */}
              <button
                onClick={() => setSelectedType('network')}
                className={`group relative p-8 rounded-2xl border-2 transition-all duration-300 text-left ${
                  selectedType === 'network'
                    ? 'border-primary-500 bg-primary-50 shadow-2xl scale-105'
                    : 'border-dark-200 bg-white hover:border-dark-300 hover:shadow-xl hover:scale-102'
                }`}
              >
                {/* Ícone e Checkmark */}
                <div className="flex items-start justify-between mb-6">
                  <div className={`w-20 h-20 rounded-2xl flex items-center justify-center transition-all duration-300 ${
                    selectedType === 'network'
                      ? 'bg-primary-100 scale-110'
                      : 'bg-dark-100 group-hover:bg-dark-200'
                  }`}>
                    <Server className={`w-10 h-10 ${
                      selectedType === 'network' ? 'text-dark-800' : 'text-dark-500'
                    }`} />
                  </div>

                  {selectedType === 'network' && (
                    <div className="w-12 h-12 rounded-full bg-primary-500 flex items-center justify-center animate-scale-in">
                      <CheckCircle className="w-7 h-7 text-dark-900" />
                    </div>
                  )}
                </div>

                {/* Conteúdo */}
                <div>
                  <h3 className="text-2xl font-bold text-gray-800 mb-3">
                    Banco em Rede
                  </h3>
                  <p className="text-gray-600 mb-6 leading-relaxed">
                    Os dados ficam em um servidor compartilhado.
                    Ideal quando vários computadores precisam acessar as mesmas informações ao mesmo tempo.
                  </p>

                  {/* Características */}
                  <div className="space-y-3">
                    <div className="flex items-start gap-3">
                      <div className="w-5 h-5 rounded-full bg-warning-100 flex items-center justify-center flex-shrink-0 mt-0.5">
                        <span className="text-warning-600 text-xs">!</span>
                      </div>
                      <p className="text-sm text-gray-700">
                        <strong>Requer servidor:</strong> Precisa de um SQL Server instalado
                      </p>
                    </div>
                  </div>
                </div>

                {/* Indicador de Seleção */}
                {selectedType === 'network' && (
                  <div className="mt-6 pt-6 border-t-2 border-primary-300 animate-fade-in">
                    <p className="text-center text-sm font-semibold text-dark-800">
                      ✓ Opção Selecionada
                    </p>
                  </div>
                )}
              </button>
            </div>

            {/* Dica Amigável */}
            {!selectedType && (
              <div className="bg-blue-50 border border-blue-200 rounded-xl p-4 mb-6 animate-fade-in">
                <p className="text-sm text-blue-800 text-center transform-gpu">
                  <strong>Dica:</strong> Se você tem dúvidas, escolha o <strong>Banco Local</strong>.
                  É mais simples e você pode mudar depois se precisar.
                </p>
              </div>
            )}

            {/* Aviso se selecionou rede */}
            {selectedType === 'network' && (
              <div className="bg-orange-50 border border-orange-200 rounded-xl p-4 mb-6 animate-fade-in">
                <p className="text-sm text-orange-800 text-center transform-gpu">
                  <strong>Atenção:</strong> Você precisará informar o endereço do servidor SQL Server na próxima etapa.
                </p>
              </div>
            )}

            {/* Botões de ação */}
            <div className="flex items-center gap-4">
              <button
                onClick={onBack}
                className="flex-1 bg-white text-gray-700 font-semibold py-4 px-6 rounded-xl border-2 border-gray-300 hover:bg-gray-50 hover:border-gray-400 focus:outline-none focus:ring-2 focus:ring-gray-400 focus:ring-offset-2 transition-all duration-200 flex items-center justify-center gap-3 shadow-sm hover:shadow-md"
              >
                <ArrowLeft className="w-5 h-5" />
                <span className="text-lg">Voltar</span>
              </button>

              <button
                onClick={handleContinue}
                disabled={!selectedType}
                className="flex-1 bg-gradient-to-r from-primary-500 to-primary-600 text-white font-semibold py-4 px-6 rounded-xl hover:from-primary-600 hover:to-primary-700 focus:outline-none focus:ring-2 focus:ring-primary-500 focus:ring-offset-2 transition-all duration-200 disabled:opacity-50 disabled:cursor-not-allowed flex items-center justify-center gap-3 shadow-lg hover:shadow-xl hover:-translate-y-0.5 active:translate-y-0 group"
              >
                <span className="text-lg">Continuar</span>
                <ArrowRight className="w-5 h-5 group-hover:translate-x-1 transition-transform duration-200" />
              </button>
            </div>

            {!selectedType && (
              <p className="text-center text-sm text-gray-500 mt-4 animate-fade-in">
                Selecione uma opção acima para continuar
              </p>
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
