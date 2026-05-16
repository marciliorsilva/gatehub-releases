import { useState } from 'react';
import { useLocation, useNavigate } from 'react-router-dom';
import { CheckCircle, Eye, EyeOff, KeyRound, Lock, ShieldAlert } from 'lucide-react';
import { changePassword } from '../services/authService';
import { useAuth } from '../../../app/contexts/AuthContext';

interface LocationState {
  username: string;
  tempPassword: string;
  /** Rota de destino após troca bem-sucedida */
  redirectTo: string;
}

export function ForcePasswordChangePage() {
  const location = useLocation();
  const navigate = useNavigate();
  const { login } = useAuth();
  const state = location.state as LocationState | null;

  const [newPassword, setNewPassword] = useState('');
  const [confirmPassword, setConfirmPassword] = useState('');
  const [showNew, setShowNew] = useState(false);
  const [showConfirm, setShowConfirm] = useState(false);
  const [isLoading, setIsLoading] = useState(false);
  const [error, setError] = useState('');
  const [successMessage, setSuccessMessage] = useState('');

  // Proteção: se não há estado de navegação, redirecionar para login
  if (!state?.username || !state?.tempPassword) {
    navigate('/login', { replace: true });
    return null;
  }

  const { username, tempPassword, redirectTo } = state;

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setError('');

    if (newPassword.length < 6) {
      setError('A nova senha deve ter no mínimo 6 caracteres.');
      return;
    }

    if (newPassword !== confirmPassword) {
      setError('As senhas não coincidem.');
      return;
    }

    if (newPassword === tempPassword) {
      setError('A nova senha não pode ser igual à senha temporária.');
      return;
    }

    setIsLoading(true);
    try {
      const result = await changePassword(username, tempPassword, newPassword);
      if (result.success) {
        setSuccessMessage('Senha redefinida com sucesso!');

        // Auto-login com a nova senha
        const loginResult = await login({ username, password: newPassword });
        if (loginResult.success) {
          navigate(redirectTo ?? '/dashboard', { replace: true });
        } else {
          // Senha trocada mas login falhou — redirecionar para login manual
          navigate('/login', { replace: true });
        }
      } else {
        setError(result.message);
      }
    } catch (err) {
      setError('Erro ao alterar senha. Tente novamente.');
    } finally {
      setIsLoading(false);
    }
  };

  return (
    <div className="min-h-screen bg-gradient-to-br from-dark-50 via-dark-100 to-dark-200 flex items-center justify-center p-4">
      <div className="relative w-full max-w-md">
        <div className="overflow-hidden rounded-2xl border border-gray-200 bg-white shadow-xl">
          {/* Header */}
          <div className="relative overflow-hidden bg-gradient-to-br from-warning-700 to-warning-900 px-8 py-10 text-center">
            <div className="absolute inset-x-0 bottom-0 h-1 bg-warning-400" />
            <div className="mx-auto mb-4 flex h-16 w-16 items-center justify-center rounded-2xl bg-warning-400/20">
              <ShieldAlert className="h-10 w-10 text-warning-200" strokeWidth={1.5} />
            </div>
            <h1 className="mb-1 text-xl font-bold text-white">Troca de senha obrigatória</h1>
            <p className="text-xs text-warning-200">
              Sua senha foi redefinida pelo administrador.
              <br />
              Defina uma nova senha para continuar.
            </p>
          </div>

          {/* Form */}
          <div className="p-8">
            <p className="mb-6 text-center text-sm text-dark-500">
              Usuário: <span className="font-semibold text-dark-800">{username}</span>
            </p>

            <form onSubmit={handleSubmit} className="space-y-5">
              {/* Nova senha */}
              <div className="space-y-2">
                <label htmlFor="newPassword" className="block text-sm font-medium text-gray-700">
                  Nova senha <span className="text-dark-400 font-normal">(mínimo 6 caracteres)</span>
                </label>
                <div className="relative group">
                  <div className="pointer-events-none absolute inset-y-0 left-0 flex items-center pl-4">
                    <Lock className="h-5 w-5 text-gray-400 group-focus-within:text-primary-500 transition-colors duration-200" />
                  </div>
                  <input
                    id="newPassword"
                    type={showNew ? 'text' : 'password'}
                    value={newPassword}
                    onChange={(e) => setNewPassword(e.target.value)}
                    className="w-full rounded-xl border border-dark-200 bg-dark-50 py-3 pl-11 pr-12 text-dark-900 placeholder-gray-400 transition-all duration-200 focus:border-primary-500 focus:bg-white focus:outline-none focus:ring-2 focus:ring-primary-300"
                    placeholder="Digite a nova senha"
                    disabled={isLoading}
                    autoComplete="new-password"
                  />
                  <button
                    type="button"
                    onClick={() => setShowNew(!showNew)}
                    className="absolute inset-y-0 right-0 flex items-center pr-4 text-gray-400 hover:text-gray-600 transition-colors"
                    tabIndex={-1}
                  >
                    {showNew ? <EyeOff className="h-5 w-5" /> : <Eye className="h-5 w-5" />}
                  </button>
                </div>
              </div>

              {/* Confirmar senha */}
              <div className="space-y-2">
                <label htmlFor="confirmPassword" className="block text-sm font-medium text-gray-700">
                  Confirmar nova senha
                </label>
                <div className="relative group">
                  <div className="pointer-events-none absolute inset-y-0 left-0 flex items-center pl-4">
                    <KeyRound className="h-5 w-5 text-gray-400 group-focus-within:text-primary-500 transition-colors duration-200" />
                  </div>
                  <input
                    id="confirmPassword"
                    type={showConfirm ? 'text' : 'password'}
                    value={confirmPassword}
                    onChange={(e) => setConfirmPassword(e.target.value)}
                    className="w-full rounded-xl border border-dark-200 bg-dark-50 py-3 pl-11 pr-12 text-dark-900 placeholder-gray-400 transition-all duration-200 focus:border-primary-500 focus:bg-white focus:outline-none focus:ring-2 focus:ring-primary-300"
                    placeholder="Repita a nova senha"
                    disabled={isLoading}
                    autoComplete="new-password"
                  />
                  <button
                    type="button"
                    onClick={() => setShowConfirm(!showConfirm)}
                    className="absolute inset-y-0 right-0 flex items-center pr-4 text-gray-400 hover:text-gray-600 transition-colors"
                    tabIndex={-1}
                  >
                    {showConfirm ? <EyeOff className="h-5 w-5" /> : <Eye className="h-5 w-5" />}
                  </button>
                </div>
              </div>

              {successMessage && (
                <div className="flex items-center gap-3 rounded-xl border border-green-200 bg-green-50 p-4 text-sm text-green-700">
                  <CheckCircle className="h-5 w-5 shrink-0 text-green-500" />
                  <span>{successMessage}</span>
                </div>
              )}

              {error && (
                <div className="rounded-xl border border-red-200 bg-red-50 p-4 text-sm text-red-600">
                  {error}
                </div>
              )}

              <button
                type="submit"
                disabled={isLoading || !!successMessage || !newPassword || !confirmPassword}
                className="flex w-full items-center justify-center gap-2 rounded-xl bg-primary-500 px-4 py-3.5 font-semibold text-dark-950 shadow-lg shadow-primary-500/25 transition-all duration-200 hover:bg-primary-600 disabled:cursor-not-allowed disabled:opacity-50"
              >
                {isLoading ? (
                  <>
                    <div className="h-5 w-5 animate-spin rounded-full border-2 border-white/30 border-t-white" />
                    <span>Salvando...</span>
                  </>
                ) : (
                  <>
                    <KeyRound className="h-5 w-5" />
                    <span>Definir nova senha</span>
                  </>
                )}
              </button>
            </form>
          </div>
        </div>
      </div>
    </div>
  );
}
