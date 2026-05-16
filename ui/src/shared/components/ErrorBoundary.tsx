import { Component, type ErrorInfo, type ReactNode } from 'react';

interface Props {
  children: ReactNode;
  fallback?: ReactNode;
  onError?: (error: Error, info: ErrorInfo) => void;
}

interface State {
  hasError: boolean;
  error: Error | null;
}

/**
 * Captura erros React em qualquer componente da sub-árvore.
 * Sem isso, um crash de componente derruba a tela inteira do operador.
 * Use ao redor de cada rota principal em App.tsx.
 */
export class ErrorBoundary extends Component<Props, State> {
  state: State = { hasError: false, error: null };

  static getDerivedStateFromError(error: Error): State {
    return { hasError: true, error };
  }

  componentDidCatch(error: Error, info: ErrorInfo) {
    this.props.onError?.(error, info);
    // Loga no console em dev; em produção o logger do frontend capturaria isso
    console.error('[ErrorBoundary] Componente lançou exceção:', error, info.componentStack);
  }

  private handleReset = () => {
    this.setState({ hasError: false, error: null });
  };

  render() {
    if (this.state.hasError) {
      if (this.props.fallback) {
        return this.props.fallback;
      }

      return (
        <div className="flex min-h-screen flex-col items-center justify-center bg-dark-900 px-6 text-center">
          <div className="w-full max-w-md rounded-lg border border-white/10 bg-dark-800 p-8 shadow-xl">
            <div className="mb-4 text-4xl">⚠</div>
            <h2 className="text-xl font-bold text-white">Erro inesperado</h2>
            <p className="mt-2 text-sm text-dark-300">
              Ocorreu um erro nesta tela. Tente recarregar ou voltar ao início.
            </p>
            {this.state.error && (
              <details className="mt-4 text-left">
                <summary className="cursor-pointer text-xs text-dark-400 hover:text-dark-200">
                  Detalhes técnicos
                </summary>
                <pre className="mt-2 overflow-auto rounded bg-dark-950 p-3 text-xs text-red-400">
                  {this.state.error.message}
                </pre>
              </details>
            )}
            <div className="mt-6 flex justify-center gap-3">
              <button
                type="button"
                onClick={this.handleReset}
                className="rounded-md bg-primary-500 px-4 py-2 text-sm font-semibold text-dark-950 transition hover:bg-primary-600"
              >
                Tentar novamente
              </button>
              <button
                type="button"
                onClick={() => window.location.reload()}
                className="rounded-md border border-white/20 px-4 py-2 text-sm font-semibold text-white transition hover:bg-white/10"
              >
                Recarregar
              </button>
            </div>
          </div>
        </div>
      );
    }

    return this.props.children;
  }
}
