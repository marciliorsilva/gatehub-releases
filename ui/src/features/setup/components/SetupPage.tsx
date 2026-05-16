import { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { LocalDatabase } from './LocalDatabase';
import { SetupProgress } from './SetupProgress';
import { SetupComplete } from './SetupComplete';
import { Database, AlertCircle } from 'lucide-react';
import { useSetup } from '../../../app/contexts/SetupContext';

type SetupStep = 'local' | 'progress' | 'complete' | 'error';

export function SetupPage() {
  const navigate = useNavigate();
  const { startSetup, updateDatabaseConfig, completeSetup } = useSetup();
  const [step, setStep] = useState<SetupStep>('local');
  const [errorMessage, setErrorMessage] = useState('');

  const handleLocalDatabaseComplete = async () => {
    startSetup('local');
    updateDatabaseConfig({ type: 'local' });
    setStep('progress');
  };

  const handleProgressComplete = () => {
    completeSetup();
    setStep('complete');
  };

  const handleGoToApp = () => {
    navigate('/controladoras');
  };

  const handleBackToLocal = () => {
    setStep('local');
  };

  const handleRetry = () => {
    setStep('local');
    setErrorMessage('');
  };

  if (step === 'local') {
    return <LocalDatabase onComplete={handleLocalDatabaseComplete} onBack={handleBackToLocal} />;
  }

  if (step === 'progress') {
    return <SetupProgress onComplete={handleProgressComplete} onBack={handleBackToLocal} databaseType="local" />;
  }

  if (step === 'complete') {
    return <SetupComplete onGoToApp={handleGoToApp} />;
  }

  // error
  return (
    <div className="min-h-screen bg-gradient-to-br from-gray-50 via-gray-100 to-gray-200 flex items-center justify-center p-4">
      <div className="absolute inset-0 overflow-hidden pointer-events-none">
        <div className="absolute -top-40 -right-40 w-80 h-80 bg-primary-500/10 rounded-full blur-3xl"></div>
        <div className="absolute -bottom-40 -left-40 w-80 h-80 bg-primary-500/10 rounded-full blur-3xl"></div>
      </div>

      <div className="relative w-full max-w-2xl">
        <div className="bg-white rounded-2xl shadow-xl border border-gray-200 overflow-hidden animate-fade-in">
          <div className="bg-gradient-to-r from-error-500 to-error-600 px-8 py-10 text-center">
            <div className="w-16 h-16 bg-white/20 backdrop-blur-sm rounded-2xl flex items-center justify-center mx-auto mb-4 animate-scale-in">
              <div className="w-12 h-12 bg-white rounded-xl flex items-center justify-center shadow-lg">
                <Database className="w-6 h-6 text-error-600" />
              </div>
            </div>
            <h1 className="text-3xl font-bold text-white mb-2">Erro na Configuração</h1>
            <p className="text-error-50 text-sm">Não foi possível concluir a configuração</p>
          </div>

          <div className="p-8">
            <div className="text-center py-8 space-y-6 animate-fade-in">
              <div className="w-24 h-24 mx-auto bg-error-50 rounded-full flex items-center justify-center">
                <AlertCircle className="w-12 h-12 text-error-600" />
              </div>
              <div>
                <h3 className="text-xl font-semibold text-gray-800 mb-2">Erro na Configuração</h3>
                <p className="text-gray-500 text-sm mb-4">{errorMessage}</p>
              </div>
              <button
                onClick={handleRetry}
                className="w-full bg-gradient-to-r from-error-500 to-error-600 text-white font-semibold py-3 px-6 rounded-xl hover:from-error-600 hover:to-error-700 focus:outline-none focus:ring-2 focus:ring-error-500 focus:ring-offset-2 transition-all duration-200 shadow-lg hover:shadow-xl hover:-translate-y-0.5 active:translate-y-0"
              >
                Tentar Novamente
              </button>
            </div>
          </div>
        </div>

        <div className="text-center mt-6 text-sm text-gray-500 animate-fade-in">
          <p>© 2026 MH Controladoras. Todos os direitos reservados.</p>
        </div>
      </div>
    </div>
  );
}
