/**
 * AppLoadingScreen - Tela de carregamento da aplicação
 * Exibe o ícone animado durante carregamentos
 */

import { useAppVersion } from '../../hooks/useAppVersion';

interface AppLoadingScreenProps {
  message?: string;
  title?: string;
  progress?: number;
  fullScreen?: boolean;
}

export function AppLoadingScreen({
  message = 'Carregando...',
  title = 'MH ACESSO',
  progress,
  fullScreen = true
}: AppLoadingScreenProps) {
  const { version } = useAppVersion();
  const containerClasses = fullScreen 
    ? 'fixed inset-0 z-[9999] bg-gradient-to-br from-dark-800 to-dark-900'
    : 'w-full h-full min-h-[200px] bg-dark-50';

  return (
    <div className={`${containerClasses} flex flex-col items-center justify-center`}>
      {/* Background Decorativo */}
      {fullScreen && (
        <div className="absolute inset-0 overflow-hidden pointer-events-none">
          <div className="absolute -top-40 -right-40 w-80 h-80 bg-primary-500/20 rounded-full blur-3xl"></div>
          <div className="absolute -bottom-40 -left-40 w-80 h-80 bg-white/10 rounded-full blur-3xl"></div>
        </div>
      )}

      {/* Container do Loading */}
      <div className="relative flex flex-col items-center gap-6 animate-fade-in">
        {/* Ícone com animação contornando */}
        <div className="relative flex items-center justify-center">
          {/* Borda estática de fundo */}
          <div className="absolute w-28 h-28 rounded-2xl border-4 border-white/10"></div>

          {/* SVG com animação contornando o quadrado arredondado */}
          <svg 
            className="absolute w-28 h-28" 
            viewBox="0 0 112 112"
          >
            <defs>
              <linearGradient id="borderGradient" x1="0%" y1="0%" x2="100%" y2="0%">
                <stop offset="0%" stopColor="#FACC15" />
                <stop offset="50%" stopColor="#EAB308" />
                <stop offset="100%" stopColor="#FACC15" stopOpacity="0" />
              </linearGradient>
            </defs>
            {/* Retângulo arredondado que será animado */}
            <rect
              x="4"
              y="4"
              width="104"
              height="104"
              rx="16"
              ry="16"
              fill="none"
              stroke="url(#borderGradient)"
              strokeWidth="4"
              strokeLinecap="round"
              strokeDasharray="120 999"
              className="animate-border-spin"
            />
          </svg>

          {/* Container do ícone */}
          <div className="relative w-24 h-24 bg-white rounded-2xl shadow-xl ring-1 ring-dark-100 flex items-center justify-center overflow-hidden z-10">
            <img 
              src="/icon-comanda.ico" 
              alt="MH Acesso" 
              className="w-16 h-16 object-contain"
              onError={(e) => {
                // Fallback se o ícone não carregar
                const target = e.target as HTMLImageElement;
                target.style.display = 'none';
                const parent = target.parentElement;
                if (parent) {
                  parent.innerHTML = '<div class="w-16 h-16 bg-primary-500 rounded-xl flex items-center justify-center"><span class="text-2xl font-bold text-dark-950">MH</span></div>';
                }
              }}
            />
          </div>
        </div>

        {/* Texto */}
        <div className="text-center">
          <h2 className="text-xl font-bold text-white mb-2">{title}</h2>
          <p className="text-sm text-dark-300 animate-pulse">{message}</p>
        </div>

        {/* Barra de progresso animada */}
        <div className="w-48 h-1 bg-white/15 rounded-full overflow-hidden">
          <div
            className={`h-full bg-gradient-to-r from-primary-400 via-primary-500 to-primary-600 rounded-full ${progress === undefined ? 'animate-loading-bar' : 'transition-all duration-500 ease-out'}`}
            style={progress === undefined ? undefined : { width: `${Math.max(5, Math.min(progress, 100))}%` }}
          ></div>
        </div>
      </div>

      {/* Versão */}
      {fullScreen && (
        <div className="absolute bottom-6 text-xs text-dark-300">
          Versão {version}
        </div>
      )}
    </div>
  );
}
