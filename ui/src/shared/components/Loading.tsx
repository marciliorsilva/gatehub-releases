interface LoadingProps {
  message?: string;
}

/**
 * Componente de loading global com ícone do sistema pulsando
 */
export function Loading({ message = 'Carregando...' }: LoadingProps) {
  return (
    <div className="fixed inset-0 bg-[rgba(15,23,42,0.38)] backdrop-blur-sm flex items-center justify-center z-50">
      <div className="flex flex-col items-center gap-4 rounded-2xl bg-white/95 px-10 py-8 shadow-2xl ring-1 ring-dark-100">
        {/* Ícone pulsando */}
        <div className="relative">
          {/* Efeito de onda */}
          <div className="absolute inset-0 animate-ping opacity-20">
            <img 
              src="/icon-comanda.ico" 
              alt="Loading" 
              className="w-24 h-24"
            />
          </div>
          
          {/* Ícone principal */}
          <img 
            src="/icon-comanda.ico" 
            alt="Loading" 
            className="w-24 h-24 opacity-80 animate-pulse"
          />
        </div>
        
        {/* Mensagem */}
        {message && (
          <p className="text-dark-600 font-medium text-lg animate-pulse">
            {message}
          </p>
        )}
        
        {/* Spinner de pontos */}
        <div className="flex gap-2">
          <div className="w-2 h-2 bg-primary-500 rounded-full animate-bounce" style={{ animationDelay: '0ms' }}></div>
          <div className="w-2 h-2 bg-primary-500 rounded-full animate-bounce" style={{ animationDelay: '150ms' }}></div>
          <div className="w-2 h-2 bg-primary-500 rounded-full animate-bounce" style={{ animationDelay: '300ms' }}></div>
        </div>
      </div>
    </div>
  );
}
