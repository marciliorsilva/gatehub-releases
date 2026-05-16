/**
 * Terminal de Consumo - Componente Principal
 * Apenas modo consumo (lançamento de produtos)
 */

import { useState } from 'react';
import { TerminalProvider } from './ComandaContext';
import { ToastProvider } from './ToastSystem';
import { useKeyboardShortcuts } from './useKeyboardShortcuts';
import { TerminalLayout } from './TerminalLayout';
import { ConsumptionMode } from './ConsumptionMode';
import { FeedbackOverlay, FeedbackConfig } from '../TerminalComponents';

// ============================================
// CONTEÚDO DO TERMINAL
// ============================================

function TerminalContent() {
  const [feedback, setFeedback] = useState<FeedbackConfig | null>(null);

  // Configurar atalhos de teclado
  useKeyboardShortcuts({
    onLimpar: () => {
      if (feedback) {
        setFeedback(null);
      }
    },
  });

  return (
    <TerminalLayout online={true}>
      {/* Modo Consumo (único modo) */}
      <ConsumptionMode onFeedback={setFeedback} />

      {/* Feedback Overlay */}
      <FeedbackOverlay config={feedback} onClose={() => setFeedback(null)} />
    </TerminalLayout>
  );
}

// ============================================
// COMPONENTE EXPORTADO
// ============================================

export function TerminalHibrido() {
  return (
    <ToastProvider>
      <TerminalProvider>
        <TerminalContent />
      </TerminalProvider>
    </ToastProvider>
  );
}

// Exportar também como default
export default TerminalHibrido;
