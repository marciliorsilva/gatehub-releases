import { createContext, useContext, useState, useEffect, ReactNode } from 'react';
import * as authService from '../../features/auth/services/authService';
import type { UserInfo, LoginCredentials, LoginResult } from '../../features/auth/services/authService';
import { useAppSettings } from './AppSettingsContext';

/**
 * Context de Autenticação
 */
interface AuthContextType {
  user: UserInfo | null;
  isAuthenticated: boolean;
  isLoading: boolean;
  login: (credentials: LoginCredentials) => Promise<LoginResult>;
  logout: () => void;
  isAdminMaster: boolean;
  isAdmin: boolean;
  isOperadorSaida: boolean;
  isOperadorEntrada: boolean;
  isOperadorGeral: boolean;
}

const AuthContext = createContext<AuthContextType | undefined>(undefined);

/**
 * Provider Props
 */
interface AuthProviderProps {
  children: ReactNode;
}

/**
 * Provider do AuthContext
 */
export function AuthProvider({ children }: AuthProviderProps) {
  const [user, setUser] = useState<UserInfo | null>(null);
  const [isLoading, setIsLoading] = useState(true);
  const { loadSettings, clearSettings } = useAppSettings();

  // Carregar sessão ao iniciar
  useEffect(() => {
    const currentUser = authService.getCurrentUser();
    if (currentUser) {
      setUser(currentUser);
      console.log('[AuthContext] Sessão restaurada:', currentUser.username);
      
      // Carregar configurações após restaurar sessão
      loadSettings().catch(error => {
        console.error('[AuthContext] Erro ao carregar configurações:', error);
      });
    }
    setIsLoading(false);
  }, [loadSettings]);

  /**
   * Realiza login
   */
  const login = async (credentials: LoginCredentials): Promise<LoginResult> => {
    setIsLoading(true);
    
    try {
      const result = await authService.login(credentials);
      
      if (result.success && result.user) {
        // Não autenticar no contexto quando senha precisa ser trocada —
        // evita que RedirectIfAuth redirecione para o terminal antes de
        // LoginPage chamar navigate('/change-password').
        if (!result.user.passwordResetRequired) {
          setUser(result.user);
          console.log('[AuthContext] Login bem-sucedido:', result.user.username, 'Role:', result.user.role);
          await loadSettings();
        } else {
          console.log('[AuthContext] Senha temporária detectada para:', result.user.username, '— aguardando troca');
        }
      }
      
      return result;
    } finally {
      setIsLoading(false);
    }
  };

  /**
   * Realiza logout
   */
  const logout = () => {
    authService.logout();
    setUser(null);
    
    // Limpar configurações do cache
    clearSettings();
    
    console.log('[AuthContext] Logout realizado');
  };

  const contextValue: AuthContextType = {
    user,
    isAuthenticated: user !== null,
    isLoading,
    login,
    logout,
    isAdminMaster: user?.isAdminMaster ?? false,
    isAdmin: user?.isAdmin ?? false,
    isOperadorSaida: user?.isOperadorSaida ?? false,
    isOperadorEntrada: user?.isOperadorEntrada ?? false,
    isOperadorGeral: user?.isOperadorGeral ?? false
  };

  return (
    <AuthContext.Provider value={contextValue}>
      {children}
    </AuthContext.Provider>
  );
}

/**
 * Hook para usar o AuthContext
 */
export function useAuth() {
  const context = useContext(AuthContext);
  
  if (context === undefined) {
    throw new Error('useAuth must be used within an AuthProvider');
  }
  
  return context;
}
