import { Database, ArrowRight, Server, HardDrive } from 'lucide-react';

interface SetupStartProps {
  onStart: () => void;
}

export function SetupStart({ onStart }: SetupStartProps) {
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
          <div className="bg-gradient-to-r from-dark-800 to-dark-900 px-8 py-12 text-center">
            <div className="w-20 h-20 bg-white/10 backdrop-blur-sm rounded-2xl flex items-center justify-center mx-auto mb-6 animate-scale-in">
              <div className="w-16 h-16 bg-primary-500 rounded-xl flex items-center justify-center shadow-lg">
                <Database className="w-10 h-10 text-dark-900" />
              </div>
            </div>
            <h1 className="text-4xl font-bold text-white mb-3">Bem-vindo ao MH Acesso - Comandas</h1>
            <p className="text-dark-300 text-lg">Configuração Inicial do Sistema</p>
          </div>

          {/* Content */}
          <div className="p-10">
            {/* Mensagem Principal */}
            <div className="text-center mb-10 animate-fade-in">
              <h2 className="text-2xl font-bold text-gray-800 mb-3">
                Vamos configurar o banco de dados do sistema
              </h2>
              <p className="text-gray-600 text-base max-w-2xl mx-auto">
                Antes de começar a usar o sistema, precisamos configurar onde os dados serão armazenados.
                Na próxima tela você poderá escolher entre banco local ou em rede.
              </p>
            </div>

            {/* Cards Informativos */}
            <div className="grid grid-cols-2 gap-6 mb-10">
              {/* Banco Local */}
              <div className="p-6 rounded-xl border-2 border-gray-200 bg-white">
                <div className="flex items-start gap-4">
                  <div className="w-16 h-16 rounded-xl flex items-center justify-center flex-shrink-0 bg-gray-100">
                    <HardDrive className="w-8 h-8 text-gray-600" />
                  </div>

                  <div className="flex-1">
                    <div className="flex items-center gap-2 mb-2">
                      <h3 className="text-lg font-semibold text-gray-800">Banco Local</h3>
                    </div>
                    <p className="text-sm text-gray-600 mb-4">
                      Armazenamento no computador local. Ideal para uso individual ou estações de trabalho independentes.
                    </p>

                    <div className="space-y-2">
                      <div className="flex items-center gap-2 text-xs text-gray-600">
                        <Database className="w-4 h-4 text-success-500" />
                        <span>Não requer servidor</span>
                      </div>
                    </div>
                  </div>
                </div>
              </div>

              {/* Banco em Rede */}
              <div className="p-6 rounded-xl border-2 border-gray-200 bg-white">
                <div className="flex items-start gap-4">
                  <div className="w-16 h-16 rounded-xl flex items-center justify-center flex-shrink-0 bg-gray-100">
                    <Server className="w-8 h-8 text-gray-600" />
                  </div>

                  <div className="flex-1">
                    <div className="flex items-center gap-2 mb-2">
                      <h3 className="text-lg font-semibold text-gray-800">Banco em Rede</h3>
                    </div>
                    <p className="text-sm text-gray-600 mb-4">
                      Servidor remoto compartilhado. Ideal para múltiplos usuários acessando os mesmos dados.
                    </p>

                    <div className="space-y-2">
                      <div className="flex items-center gap-2 text-xs text-gray-600">
                        <Database className="w-4 h-4 text-info-500" />
                        <span>Requer SQL Server</span>
                      </div>
                    </div>
                  </div>
                </div>
              </div>
            </div>

            {/* Botão de Ação */}
            <button
              onClick={onStart}
              className="w-full bg-gradient-to-r from-primary-500 to-primary-600 text-white font-semibold py-4 px-6 rounded-xl hover:from-primary-600 hover:to-primary-700 focus:outline-none focus:ring-2 focus:ring-primary-500 focus:ring-offset-2 transition-all duration-200 flex items-center justify-center gap-3 shadow-lg hover:shadow-xl hover:-translate-y-0.5 active:translate-y-0 group"
            >
              <span className="text-lg">Iniciar Configuração</span>
              <ArrowRight className="w-5 h-5 group-hover:translate-x-1 transition-transform duration-200" />
            </button>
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
