import { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { Eye, EyeOff, Lock, LogIn, User } from 'lucide-react';
import { useAuth } from '../../../app/contexts/AuthContext';
import { useAppVersion } from '../../../hooks/useAppVersion';
import { validatePassword, validateUsername } from '../services/authService';
import { UpdateNotice } from '../../../shared/components/UpdateNotice';

export function LoginPage() {
  const [username, setUsername] = useState('');
  const [password, setPassword] = useState('');
  const [showPassword, setShowPassword] = useState(false);
  const [isLoading, setIsLoading] = useState(false);
  const [error, setError] = useState('');

  const { login } = useAuth();
  const navigate = useNavigate();
  const { version } = useAppVersion();

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setError('');

    const usernameValidation = validateUsername(username);
    if (!usernameValidation.valid) {
      setError(usernameValidation.message || 'Nome de usuário inválido');
      return;
    }

    const passwordValidation = validatePassword(password);
    if (!passwordValidation.valid) {
      setError(passwordValidation.message || 'Senha inválida');
      return;
    }

    setIsLoading(true);

    try {
      const result = await login({ username, password });

      if (result.success && result.user) {
        // Senha temporária — obrigar troca antes de acessar o sistema
        if (result.user.passwordResetRequired) {
          const redirectTo = result.user.isOperadorSaida
            ? '/atendimento/liberacao'
            : result.user.isOperadorEntrada
              ? '/atendimento/bloqueio'
              : result.user.isOperadorGeral
                ? '/atendimento/geral'
                : '/dashboard';

          navigate('/change-password', {
            replace: true,
            state: { username, tempPassword: password, redirectTo },
          });
          return;
        }

        if (result.user.isOperadorSaida) {
          navigate('/atendimento/liberacao', { replace: true });
        } else if (result.user.isOperadorEntrada) {
          navigate('/atendimento/bloqueio', { replace: true });
        } else if (result.user.isOperadorGeral) {
          navigate('/atendimento/geral', { replace: true });
        } else if (result.user.isAdmin || result.user.isAdminMaster) {
          navigate('/dashboard', { replace: true });
        } else {
          setError('Tipo de usuário não reconhecido');
        }
      } else {
        setError(result.message);
      }
    } catch (err) {
      console.error('[LoginPage] Exceção durante login:', err);
      setError('Erro ao conectar com o servidor. Tente novamente.');
    } finally {
      setIsLoading(false);
    }
  };

  return (
    <div className="min-h-screen bg-gradient-to-br from-dark-50 via-dark-100 to-dark-200 flex items-center justify-center p-4">
      <div className="absolute inset-0 overflow-hidden pointer-events-none">
        <div className="absolute -top-40 -right-40 h-80 w-80 rounded-full bg-primary-500/12 blur-3xl" />
        <div className="absolute -bottom-40 -left-40 h-80 w-80 rounded-full bg-dark-800/6 blur-3xl" />
      </div>

      <div className="relative w-full max-w-md">
        <div className="overflow-hidden rounded-2xl border border-gray-200 bg-white shadow-xl animate-fade-in">
          <div className="relative overflow-hidden bg-gradient-to-br from-dark-800 to-dark-900 px-8 py-10 text-center">
            <div className="absolute inset-x-0 bottom-0 h-1 bg-primary-500" />
            <div className="mx-auto mb-4 flex h-16 w-16 items-center justify-center rounded-2xl bg-primary-500/15 backdrop-blur-sm animate-scale-in">
              <div className="flex h-12 w-12 items-center justify-center rounded-xl bg-gray-100 p-1 shadow-lg">
                <img
                  src="/icon-comanda.ico"
                  alt="MH Acesso"
                  className="h-full w-full object-contain"
                />
              </div>
            </div>
            <h1 className="mb-1 text-2xl font-bold leading-tight text-white">MH ACESSO</h1>
            <p className="text-xs leading-tight text-dark-300">Sistema de Controle de Comandas</p>
          </div>

          <div className="p-8">
            <div className="mb-8 text-center">
              <h2 className="mb-2 text-2xl font-bold text-dark-900">Bem-vindo</h2>
              <p className="text-sm text-dark-500">Entre com suas credenciais para continuar</p>
            </div>

            <form onSubmit={handleSubmit} className="space-y-5">
              <div className="space-y-2">
                <label htmlFor="username" className="block text-sm font-medium text-gray-700">
                  Usuário
                </label>
                <div className="relative group">
                  <div className="pointer-events-none absolute inset-y-0 left-0 flex items-center pl-4">
                    <User className="h-5 w-5 text-gray-400 transition-colors duration-200 group-focus-within:text-primary-500" />
                  </div>
                  <input
                    id="username"
                    type="text"
                    value={username}
                    onChange={(e) => setUsername(e.target.value)}
                    className="w-full rounded-xl border border-dark-200 bg-dark-50 py-3 pl-11 pr-4 text-dark-900 placeholder-gray-400 transition-all duration-200 focus:border-primary-500 focus:bg-white focus:outline-none focus:ring-2 focus:ring-primary-300"
                    placeholder="Digite seu usuário"
                    disabled={isLoading}
                    autoComplete="username"
                  />
                </div>
              </div>

              <div className="space-y-2">
                <label htmlFor="password" className="block text-sm font-medium text-gray-700">
                  Senha
                </label>
                <div className="relative group">
                  <div className="pointer-events-none absolute inset-y-0 left-0 flex items-center pl-4">
                    <Lock className="h-5 w-5 text-gray-400 transition-colors duration-200 group-focus-within:text-primary-500" />
                  </div>
                  <input
                    id="password"
                    type={showPassword ? 'text' : 'password'}
                    value={password}
                    onChange={(e) => setPassword(e.target.value)}
                    className="w-full rounded-xl border border-dark-200 bg-dark-50 py-3 pl-11 pr-12 text-dark-900 placeholder-gray-400 transition-all duration-200 focus:border-primary-500 focus:bg-white focus:outline-none focus:ring-2 focus:ring-primary-300"
                    placeholder="Digite sua senha"
                    disabled={isLoading}
                    autoComplete="current-password"
                  />
                  <button
                    type="button"
                    onClick={() => setShowPassword(!showPassword)}
                    className="absolute inset-y-0 right-0 flex items-center pr-4 text-gray-400 transition-colors duration-200 hover:text-gray-600"
                    tabIndex={-1}
                  >
                    {showPassword ? <EyeOff className="h-5 w-5" /> : <Eye className="h-5 w-5" />}
                  </button>
                </div>
              </div>

              {error && (
                <div className="animate-shake rounded-xl border border-red-200 bg-red-50 p-4 text-sm text-red-600">
                  <div className="flex items-start gap-2">
                    <svg className="mt-0.5 h-5 w-5 flex-shrink-0" fill="currentColor" viewBox="0 0 20 20">
                      <path
                        fillRule="evenodd"
                        d="M18 10a8 8 0 11-16 0 8 8 0 0116 0zm-7 4a1 1 0 11-2 0 1 1 0 012 0zm-1-9a1 1 0 00-1 1v4a1 1 0 102 0V6a1 1 0 00-1-1z"
                        clipRule="evenodd"
                      />
                    </svg>
                    <span>{error}</span>
                  </div>
                </div>
              )}

              <button
                type="submit"
                disabled={isLoading || !username || !password}
                className="flex w-full items-center justify-center gap-2 rounded-xl bg-primary-500 px-4 py-3.5 font-semibold text-dark-950 shadow-lg shadow-primary-500/25 transition-all duration-200 hover:bg-primary-600 hover:shadow-xl hover:shadow-primary-500/30 focus:outline-none focus:ring-2 focus:ring-primary-300 focus:ring-offset-2 disabled:cursor-not-allowed disabled:opacity-50"
              >
                {isLoading ? (
                  <>
                    <div className="h-5 w-5 animate-spin rounded-full border-2 border-white/30 border-t-white" />
                    <span>Entrando...</span>
                  </>
                ) : (
                  <>
                    <LogIn className="h-5 w-5" />
                    <span>Entrar</span>
                  </>
                )}
              </button>
            </form>
          </div>
        </div>

        {/* Banner during grace period; mandatory modal is fixed overlay (works anywhere in tree) */}
        <UpdateNotice restrictToAdminMaster={false} />

        <p className="mt-4 text-center text-xs text-dark-500">Versão {version} · © 2026 MH ACESSO</p>
      </div>
    </div>
  );
}
