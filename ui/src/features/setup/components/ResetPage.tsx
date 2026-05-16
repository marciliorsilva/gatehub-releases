import { useEffect, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { RotateCcw, Check, AlertCircle } from 'lucide-react';

/**
 * Página de Reset - Limpa todas as configurações e reinicia o setup
 * Acesse via /reset para limpar o localStorage e voltar ao setup
 */
export function ResetPage() {
  const navigate = useNavigate();
  const [status, setStatus] = useState<'pending' | 'success' | 'error'>('pending');
  const [message, setMessage] = useState('Limpando configurações...');
  const [countdown, setCountdown] = useState(3);

  useEffect(() => {
    const performReset = async () => {
      try {
        console.log('[ResetPage] Iniciando reset de configurações...');

        // Limpar todas as chaves do localStorage relacionadas ao sistema
        const keysToRemove = [
          'mhacesso:setup-state',
          'system_config',
          'mhacesso:session',
          'mhacesso:credentials',
          'app_settings',
        ];

        keysToRemove.forEach(key => {
          if (localStorage.getItem(key)) {
            localStorage.removeItem(key);
            console.log(`[ResetPage] Removido: ${key}`);
          }
        });

        // Limpar sessionStorage também
        sessionStorage.clear();
        console.log('[ResetPage] SessionStorage limpo');

        setStatus('success');
        setMessage('Configurações limpas com sucesso!');

        // Countdown para redirecionar
        let count = 3;
        const timer = setInterval(() => {
          count--;
          setCountdown(count);
          if (count <= 0) {
            clearInterval(timer);
            // Forçar reload completo para limpar estados em memória
            window.location.href = '/setup';
          }
        }, 1000);

      } catch (error) {
        console.error('[ResetPage] Erro ao resetar:', error);
        setStatus('error');
        setMessage('Erro ao limpar configurações');
      }
    };

    performReset();
  }, []);

  return (
    <div className="min-h-screen bg-gradient-to-br from-gray-50 via-gray-100 to-gray-200 flex items-center justify-center p-4">
      <div className="bg-white rounded-2xl shadow-xl p-8 max-w-md w-full text-center">
        {/* Ícone */}
        <div className={`mx-auto w-16 h-16 rounded-full flex items-center justify-center mb-6 ${
          status === 'pending' ? 'bg-blue-100' :
          status === 'success' ? 'bg-green-100' :
          'bg-red-100'
        }`}>
          {status === 'pending' && (
            <RotateCcw className="w-8 h-8 text-blue-600 animate-spin" />
          )}
          {status === 'success' && (
            <Check className="w-8 h-8 text-green-600" />
          )}
          {status === 'error' && (
            <AlertCircle className="w-8 h-8 text-red-600" />
          )}
        </div>

        {/* Título */}
        <h1 className="text-2xl font-bold text-gray-800 mb-2">
          Reset de Configuração
        </h1>

        {/* Mensagem */}
        <p className={`text-lg mb-6 ${
          status === 'pending' ? 'text-gray-600' :
          status === 'success' ? 'text-green-600' :
          'text-red-600'
        }`}>
          {message}
        </p>

        {/* Countdown */}
        {status === 'success' && (
          <div className="text-gray-500">
            <p>Redirecionando para o setup em...</p>
            <p className="text-4xl font-bold text-primary-600 mt-2">{countdown}</p>
          </div>
        )}

        {/* Botão manual para erro */}
        {status === 'error' && (
          <button
            onClick={() => window.location.href = '/setup'}
            className="mt-4 px-6 py-3 bg-primary-600 text-white rounded-lg hover:bg-primary-700 transition-colors"
          >
            Ir para Setup
          </button>
        )}

        {/* Informações */}
        <div className="mt-8 p-4 bg-gray-50 rounded-lg text-left">
          <h3 className="font-semibold text-gray-700 mb-2">O que foi limpo:</h3>
          <ul className="text-sm text-gray-600 space-y-1">
            <li>? Estado do setup</li>
            <li>? Configuração do sistema</li>
            <li>? Sessão do usuário</li>
            <li>? Credenciais salvas</li>
            <li>? Configurações da aplicação</li>
          </ul>
        </div>
      </div>
    </div>
  );
}
