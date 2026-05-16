import { Navigate } from 'react-router-dom';

interface AuthGuardProps {
  children: React.ReactNode;
  isAuthenticated: boolean;
}

/**
 * Guard que protege rotas autenticadas
 * Redireciona para /login se não autenticado
 */
export function AuthGuard({ children, isAuthenticated }: AuthGuardProps) {
  if (!isAuthenticated) {
    return <Navigate to="/login" replace />;
  }

  return <>{children}</>;
}
