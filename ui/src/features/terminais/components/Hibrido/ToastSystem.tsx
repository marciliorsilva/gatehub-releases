/**
 * Terminal Híbrido - Sistema de Toast Notifications
 * Feedback visual discreto e rápido para o usuário
 */

import { useState, useCallback, createContext, useContext, ReactNode } from 'react';
import { CheckCircle, AlertCircle, AlertTriangle, Info, X } from 'lucide-react';

// ============================================
// TIPOS
// ============================================

export type ToastType = 'sucesso' | 'erro' | 'alerta' | 'info';

export interface Toast {
  id: string;
  tipo: ToastType;
  titulo: string;
  mensagem?: string;
  duracao?: number;
}

interface ToastContextType {
  toasts: Toast[];
  mostrarToast: (toast: Omit<Toast, 'id'>) => void;
  removerToast: (id: string) => void;
  sucesso: (titulo: string, mensagem?: string) => void;
  erro: (titulo: string, mensagem?: string) => void;
  alerta: (titulo: string, mensagem?: string) => void;
  info: (titulo: string, mensagem?: string) => void;
}

// ============================================
// CONTEXTO
// ============================================

const ToastContext = createContext<ToastContextType | undefined>(undefined);

export function ToastProvider({ children }: { children: ReactNode }) {
  const [toasts, setToasts] = useState<Toast[]>([]);

  const mostrarToast = useCallback((toast: Omit<Toast, 'id'>) => {
    const id = `toast-${Date.now()}-${Math.random().toString(36).slice(2)}`;
    const duracao = toast.duracao ?? (toast.tipo === 'erro' ? 5000 : 3000);

    setToasts(prev => [...prev, { ...toast, id }]);

    // Auto-remover após duração
    setTimeout(() => {
      setToasts(prev => prev.filter(t => t.id !== id));
    }, duracao);
  }, []);

  const removerToast = useCallback((id: string) => {
    setToasts(prev => prev.filter(t => t.id !== id));
  }, []);

  // Helpers
  const sucesso = useCallback((titulo: string, mensagem?: string) => {
    mostrarToast({ tipo: 'sucesso', titulo, mensagem });
  }, [mostrarToast]);

  const erro = useCallback((titulo: string, mensagem?: string) => {
    mostrarToast({ tipo: 'erro', titulo, mensagem, duracao: 5000 });
  }, [mostrarToast]);

  const alerta = useCallback((titulo: string, mensagem?: string) => {
    mostrarToast({ tipo: 'alerta', titulo, mensagem, duracao: 4000 });
  }, [mostrarToast]);

  const info = useCallback((titulo: string, mensagem?: string) => {
    mostrarToast({ tipo: 'info', titulo, mensagem });
  }, [mostrarToast]);

  return (
    <ToastContext.Provider value={{ toasts, mostrarToast, removerToast, sucesso, erro, alerta, info }}>
      {children}
      <ToastContainer toasts={toasts} onRemove={removerToast} />
    </ToastContext.Provider>
  );
}

export function useToast() {
  const context = useContext(ToastContext);
  if (!context) {
    throw new Error('useToast deve ser usado dentro de ToastProvider');
  }
  return context;
}

// ============================================
// COMPONENTE DE TOAST
// ============================================

interface ToastItemProps {
  toast: Toast;
  onRemove: () => void;
}

function ToastItem({ toast, onRemove }: ToastItemProps) {
  const config = {
    sucesso: {
      icon: CheckCircle,
      bg: 'bg-success-500',
      border: 'border-success-600',
    },
    erro: {
      icon: AlertCircle,
      bg: 'bg-error-500',
      border: 'border-error-600',
    },
    alerta: {
      icon: AlertTriangle,
      bg: 'bg-warning-500',
      border: 'border-warning-600',
    },
    info: {
      icon: Info,
      bg: 'bg-primary-500',
      border: 'border-primary-600',
    },
  };

  const cfg = config[toast.tipo];
  const Icon = cfg.icon;

  return (
    <div
      className={`
        flex items-start gap-3 p-4 rounded-xl shadow-lg border-l-4
        ${cfg.bg} ${cfg.border} text-white
        animate-slide-in-right min-w-[320px] max-w-[400px]
      `}
    >
      <Icon className="w-5 h-5 shrink-0 mt-0.5" />
      <div className="flex-1 min-w-0">
        <p className="font-semibold">{toast.titulo}</p>
        {toast.mensagem && (
          <p className="text-sm opacity-90 mt-0.5">{toast.mensagem}</p>
        )}
      </div>
      <button
        onClick={onRemove}
        className="p-1 hover:bg-white/20 rounded-lg transition-colors shrink-0"
      >
        <X className="w-4 h-4" />
      </button>
    </div>
  );
}

// ============================================
// CONTAINER DE TOASTS
// ============================================

interface ToastContainerProps {
  toasts: Toast[];
  onRemove: (id: string) => void;
}

function ToastContainer({ toasts, onRemove }: ToastContainerProps) {
  if (toasts.length === 0) return null;

  return (
    <div className="fixed top-4 right-4 z-[9999] flex flex-col gap-2">
      {toasts.map(toast => (
        <ToastItem
          key={toast.id}
          toast={toast}
          onRemove={() => onRemove(toast.id)}
        />
      ))}
    </div>
  );
}

// ============================================
// ESTILOS CSS (adicionar ao index.css)
// ============================================

/*
@keyframes slide-in-right {
  from {
    transform: translateX(100%);
    opacity: 0;
  }
  to {
    transform: translateX(0);
    opacity: 1;
  }
}

.animate-slide-in-right {
  animation: slide-in-right 0.3s ease-out;
}
*/
