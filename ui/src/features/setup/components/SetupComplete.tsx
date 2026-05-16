import { CheckCircle, ArrowRight, Database, Shield, Zap } from 'lucide-react';

interface SetupCompleteProps {
  onGoToApp: () => void;
}

export function SetupComplete({ onGoToApp }: SetupCompleteProps) {
  return (
    <div className="min-h-screen max-h-screen overflow-y-auto bg-gradient-to-br from-gray-50 via-gray-100 to-gray-200 flex items-start justify-center p-4">
      <div className="absolute inset-0 overflow-hidden pointer-events-none">
        <div className="absolute -top-40 -right-40 w-80 h-80 bg-success-500/10 rounded-full blur-3xl"></div>
        <div className="absolute -bottom-40 -left-40 w-80 h-80 bg-success-500/10 rounded-full blur-3xl"></div>
      </div>

      <div className="relative w-full max-w-3xl">
        <div className="bg-white rounded-2xl shadow-xl border border-gray-200 overflow-hidden">
          <div className="bg-gradient-to-r from-success-500 to-success-600 px-8 py-10 text-center">
            <div className="w-24 h-24 bg-white/20 backdrop-blur-sm rounded-full flex items-center justify-center mx-auto mb-6 animate-scale-in">
              <div className="w-20 h-20 bg-white rounded-full flex items-center justify-center shadow-lg">
                <CheckCircle className="w-12 h-12 text-success-600" />
              </div>
            </div>
            <h1 className="text-4xl font-bold text-white mb-3">Configuração concluída!</h1>
            <p className="text-success-50 text-lg">Sistema configurado com sucesso</p>
          </div>

          <div className="p-10">
            <div className="text-center mb-10 animate-fade-in">
              <h2 className="text-2xl font-bold text-gray-800 mb-4">
                Tudo pronto para começar!
              </h2>
              <p className="text-gray-600 text-base max-w-2xl mx-auto leading-relaxed">
                O banco foi configurado com sucesso. O MH Controladoras está pronto para uso.
              </p>
            </div>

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
                    <p className="text-success-900 font-semibold">Banco de Dados Local</p>
                    <p className="text-sm text-success-700">Criado no seu computador e pronto para uso</p>
                  </div>
                </div>

                <div className="flex items-start gap-3">
                  <div className="w-8 h-8 rounded-full bg-success-200 flex items-center justify-center flex-shrink-0">
                    <Shield className="w-4 h-4 text-success-700" />
                  </div>
                  <div>
                    <p className="text-success-900 font-semibold">Estrutura Criada</p>
                    <p className="text-sm text-success-700">Tabelas de controladoras e eventos XML configuradas</p>
                  </div>
                </div>

                <div className="flex items-start gap-3">
                  <div className="w-8 h-8 rounded-full bg-success-200 flex items-center justify-center flex-shrink-0">
                    <Zap className="w-4 h-4 text-success-700" />
                  </div>
                  <div>
                    <p className="text-success-900 font-semibold">Sistema Inicializado</p>
                    <p className="text-sm text-success-700">Configurações salvas e pronto para gerenciar controladoras</p>
                  </div>
                </div>
              </div>
            </div>

            <button
              onClick={onGoToApp}
              className="w-full bg-gradient-to-r from-success-500 to-success-600 text-white font-bold py-5 px-8 rounded-xl hover:from-success-600 hover:to-success-700 focus:outline-none focus:ring-2 focus:ring-success-500 focus:ring-offset-2 transition-all duration-200 shadow-xl hover:shadow-2xl hover:-translate-y-0.5 active:translate-y-0 flex items-center justify-center gap-3 text-lg group"
            >
              <span>Ir para MH Controladoras</span>
              <ArrowRight className="w-6 h-6 group-hover:translate-x-1 transition-transform duration-200" />
            </button>

            <p className="text-center text-sm text-gray-500 mt-6 animate-fade-in">
              Estamos prontos para começar!
            </p>
          </div>
        </div>

        <div className="text-center mt-6 text-sm text-gray-500 animate-fade-in">
          <p>© 2026 MH Controladoras. Todos os direitos reservados.</p>
        </div>
      </div>
    </div>
  );
}
