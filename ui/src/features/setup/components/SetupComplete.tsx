import { CheckCircle, ArrowRight, Database, Shield, Zap } from 'lucide-react';

interface SetupCompleteProps {
  onGoToLogin: () => void;
  databaseType: 'local' | 'network';
}

export function SetupComplete({ onGoToLogin, databaseType }: SetupCompleteProps) {
  return (
    <div className="min-h-screen max-h-screen overflow-y-auto bg-gradient-to-br from-gray-50 via-gray-100 to-gray-200 flex items-start justify-center p-4">
      {/* Background Decorativo */}
      <div className="absolute inset-0 overflow-hidden pointer-events-none">
        <div className="absolute -top-40 -right-40 w-80 h-80 bg-success-500/10 rounded-full blur-3xl"></div>
        <div className="absolute -bottom-40 -left-40 w-80 h-80 bg-success-500/10 rounded-full blur-3xl"></div>
      </div>

      {/* Card Principal */}
      <div className="relative w-full max-w-3xl">
        <div className="bg-white rounded-2xl shadow-xl border border-gray-200 overflow-hidden">
          {/* Header */}
          <div className="bg-gradient-to-r from-success-500 to-success-600 px-8 py-10 text-center">
            <div className="w-24 h-24 bg-white/20 backdrop-blur-sm rounded-full flex items-center justify-center mx-auto mb-6 animate-scale-in">
              <div className="w-20 h-20 bg-white rounded-full flex items-center justify-center shadow-lg">
                <CheckCircle className="w-12 h-12 text-success-600" />
              </div>
            </div>
            <h1 className="text-4xl font-bold text-white mb-3">Configuração concluída!</h1>
            <p className="text-success-50 text-lg">Sistema configurado com sucesso</p>
          </div>

          {/* Content */}
          <div className="p-10">
            {/* Mensagem Principal */}
            <div className="text-center mb-10 animate-fade-in">
              <h2 className="text-2xl font-bold text-gray-800 mb-4">
                Tudo pronto para começar!
              </h2>
              <p className="text-gray-600 text-base max-w-2xl mx-auto leading-relaxed">
                O banco foi configurado com sucesso e está pronto para uso.
                Você pode fazer login agora e começar a utilizar o sistema.
              </p>
            </div>

            {/* Resumo da Configuração */}
            <div className="bg-gradient-to-br from-success-50 to-success-100 border-2 border-success-200 rounded-xl p-6 mb-8 animate-fade-in">
              <h3 className="text-lg font-semibold text-success-900 mb-4 flex items-center gap-2">
                <CheckCircle className="w-5 h-5" />
                Resumo da Configuração
              </h3>

              <div className="space-y-3">
                <div className="flex items-start gap-3">
                  <div className="w-8 h-8 rounded-full bg-success-200 flex items-center justify-center flex-shrink-0">
                    <Database className="w-4 h-4 text-success-700" />
                  </div>
                  <div>
                    <p className="text-success-900 font-semibold">
                      {databaseType === 'local' ? 'Banco de Dados Local' : 'Banco de Dados em Rede'}
                    </p>
                    <p className="text-sm text-success-700">
                      {databaseType === 'local'
                        ? 'Criado no seu computador e pronto para uso'
                        : 'Conectado ao servidor e sincronizado'}
                    </p>
                  </div>
                </div>

                <div className="flex items-start gap-3">
                  <div className="w-8 h-8 rounded-full bg-success-200 flex items-center justify-center flex-shrink-0">
                    <Shield className="w-4 h-4 text-success-700" />
                  </div>
                  <div>
                    <p className="text-success-900 font-semibold">Estrutura Criada</p>
                    <p className="text-sm text-success-700">
                      Todas as tabelas e relacionamentos foram configurados
                    </p>
                  </div>
                </div>

                <div className="flex items-start gap-3">
                  <div className="w-8 h-8 rounded-full bg-success-200 flex items-center justify-center flex-shrink-0">
                    <Zap className="w-4 h-4 text-success-700" />
                  </div>
                  <div>
                    <p className="text-success-900 font-semibold">Sistema Inicializado</p>
                    <p className="text-sm text-success-700">
                      Configurações salvas e sistema pronto para login
                    </p>
                  </div>
                </div>
              </div>
            </div>

            {/* Informação Adicional */}
            <div className="bg-yellow-50 border border-yellow-200 rounded-xl p-4 mb-8 animate-fade-in">
              <p className="text-sm text-yellow-800 text-center">
                <strong>Dica:</strong> Se precisar reconfigurar o banco de dados no futuro,
                você pode acessar as configurações do sistema após fazer login.
              </p>
            </div>

            {/* Botão de ação */}
            <button
              onClick={onGoToLogin}
              className="w-full bg-gradient-to-r from-success-500 to-success-600 text-white font-bold py-5 px-8 rounded-xl hover:from-success-600 hover:to-success-700 focus:outline-none focus:ring-2 focus:ring-success-500 focus:ring-offset-2 transition-all duration-200 shadow-xl hover:shadow-2xl hover:-translate-y-0.5 active:translate-y-0 flex items-center justify-center gap-3 text-lg group"
            >
              <span>Ir para Login</span>
              <ArrowRight className="w-6 h-6 group-hover:translate-x-1 transition-transform duration-200" />
            </button>

            {/* Mensagem de Encorajamento */}
            <p className="text-center text-sm text-gray-500 mt-6 animate-fade-in">
              Estamos prontos para começar!
            </p>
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
