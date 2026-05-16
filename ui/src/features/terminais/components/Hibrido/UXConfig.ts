/**
 * Terminal Híbrido - Configuração UX para Restaurantes
 * Otimizado para uso rápido em ambientes com pressa e ruído
 */

// ============================================
// CONFIGURAÇÃO DE TAMANHOS (Touch-friendly)
// ============================================

export const UX_CONFIG = {
  // Tamanhos mínimos para toque (48px = recomendação Google)
  touch: {
    minHeight: 48,        // Altura mínima botões
    minWidth: 48,         // Largura mínima botões
    spacing: 12,          // Espaço entre elementos tocáveis
    largeButton: 64,      // Botões de ação principal
    extraLargeButton: 80, // Botões críticos (confirmar/cancelar)
  },

  // Tamanhos de fonte legíveis à distância
  fonts: {
    display: '4rem',      // 64px - números grandes (input)
    title: '2rem',        // 32px - títulos
    subtitle: '1.5rem',   // 24px - subtítulos
    body: '1.25rem',      // 20px - texto normal
    small: '1rem',        // 16px - detalhes
    tiny: '0.875rem',     // 14px - badges/tags
  },

  // Cores com alto contraste
  colors: {
    // Sucesso - Verde vibrante
    success: {
      bg: '#10B981',
      text: '#FFFFFF',
      light: '#D1FAE5',
    },
    // Erro - Vermelho forte
    error: {
      bg: '#EF4444',
      text: '#FFFFFF',
      light: '#FEE2E2',
    },
    // Alerta - Amarelo/Laranja
    warning: {
      bg: '#F59E0B',
      text: '#000000',
      light: '#FEF3C7',
    },
    // Primário - Azul
    primary: {
      bg: '#3B82F6',
      text: '#FFFFFF',
      light: '#DBEAFE',
    },
  },

  // Tempos de feedback
  timing: {
    toastDuration: 3000,       // 3s para sucesso
    toastErrorDuration: 5000,  // 5s para erro
    feedbackFlash: 500,        // Flash rápido de confirmação
    debounce: 300,             // Debounce de inputs
    autoFocus: 100,            // Delay para foco automático
  },

  // Sons (opcional - pode ser habilitado)
  sounds: {
    enabled: false,            // Desabilitado por padrão
    success: '/sounds/success.mp3',
    error: '/sounds/error.mp3',
    beep: '/sounds/beep.mp3',
  },
} as const;

// ============================================
// CLASSES TAILWIND PRÉ-DEFINIDAS
// ============================================

export const UX_CLASSES = {
  // Botão grande de ação (confirmar, abrir comanda)
  buttonPrimary: `
    min-h-[64px] px-8 py-4
    text-xl font-bold
    rounded-2xl
    transition-all duration-150
    active:scale-95
    focus:outline-none focus:ring-4
    disabled:opacity-50 disabled:cursor-not-allowed
    select-none
  `,

  // Botão de ação secundária
  buttonSecondary: `
    min-h-[48px] px-6 py-3
    text-lg font-semibold
    rounded-xl
    transition-all duration-150
    active:scale-95
    select-none
  `,

  // Input grande e legível
  inputLarge: `
    w-full
    text-center font-mono
    text-5xl md:text-6xl
    py-6 px-4
    border-4 rounded-2xl
    bg-white
    transition-all duration-200
    focus:outline-none focus:ring-4
    placeholder:text-gray-300
    select-none
  `,

  // Card de produto tocável
  productCard: `
    min-h-[120px] p-4
    bg-white rounded-xl
    border-2 border-gray-100
    hover:border-primary-300 hover:shadow-lg
    active:scale-95
    transition-all duration-150
    cursor-pointer
    select-none
  `,

  // Item na lista (sidebar)
  listItem: `
    min-h-[60px] p-3
    transition-all duration-150
    cursor-pointer
    select-none
  `,

  // Badge/Tag
  badge: `
    px-3 py-1.5
    text-sm font-bold
    rounded-full
    select-none
  `,

  // Número grande (quantidade, preço)
  numberDisplay: `
    font-mono font-bold
    text-2xl md:text-3xl
    tabular-nums
  `,
} as const;

// ============================================
// FEEDBACK SONORO (opcional)
// ============================================

class SoundManager {
  private enabled: boolean = UX_CONFIG.sounds.enabled;
  private audioContext: AudioContext | null = null;

  enable() {
    this.enabled = true;
    if (!this.audioContext) {
      this.audioContext = new AudioContext();
    }
  }

  disable() {
    this.enabled = false;
  }

  async playBeep(frequency: number = 800, duration: number = 100) {
    if (!this.enabled || !this.audioContext) return;

    const oscillator = this.audioContext.createOscillator();
    const gainNode = this.audioContext.createGain();

    oscillator.connect(gainNode);
    gainNode.connect(this.audioContext.destination);

    oscillator.frequency.value = frequency;
    oscillator.type = 'sine';

    gainNode.gain.setValueAtTime(0.3, this.audioContext.currentTime);
    gainNode.gain.exponentialRampToValueAtTime(0.01, this.audioContext.currentTime + duration / 1000);

    oscillator.start(this.audioContext.currentTime);
    oscillator.stop(this.audioContext.currentTime + duration / 1000);
  }

  success() {
    this.playBeep(1000, 100);
    setTimeout(() => this.playBeep(1200, 100), 100);
  }

  error() {
    this.playBeep(300, 200);
    setTimeout(() => this.playBeep(300, 200), 250);
  }

  click() {
    this.playBeep(600, 50);
  }
}

export const soundManager = new SoundManager();

// ============================================
// HELPERS DE FORMATAÇÃO
// ============================================

/**
 * Formata valor monetário para exibição grande
 */
export function formatCurrency(value: number): string {
  return value.toLocaleString('pt-BR', {
    style: 'currency',
    currency: 'BRL',
    minimumFractionDigits: 2,
  });
}

/**
 * Formata número do cartão com padding
 */
export function formatCardNumber(number: number | string): string {
  return String(number).padStart(3, '0');
}

/**
 * Formata tempo decorrido
 */
export function formatElapsedTime(startTime: Date): string {
  const diff = Date.now() - startTime.getTime();
  const minutes = Math.floor(diff / 60000);
  const hours = Math.floor(minutes / 60);
  
  if (hours > 0) {
    return `${hours}h ${minutes % 60}min`;
  }
  return `${minutes}min`;
}

/**
 * Formata hora atual
 */
export function formatCurrentTime(): string {
  return new Date().toLocaleTimeString('pt-BR', {
    hour: '2-digit',
    minute: '2-digit',
  });
}

// ============================================
// VIBRAÇÃO (dispositivos móveis)
// ============================================

export function vibrate(pattern: number | number[] = 50) {
  if ('vibrate' in navigator) {
    navigator.vibrate(pattern);
  }
}

export function vibrateSuccess() {
  vibrate([50, 50, 50]);
}

export function vibrateError() {
  vibrate([100, 50, 100, 50, 100]);
}

// ============================================
// PREVENÇÃO DE CLIQUES ACIDENTAIS
// ============================================

/**
 * Debounce para prevenir cliques duplos
 */
export function createClickGuard(delay: number = 300) {
  let lastClick = 0;
  
  return function guard(): boolean {
    const now = Date.now();
    if (now - lastClick < delay) {
      return false; // Bloqueado
    }
    lastClick = now;
    return true; // Permitido
  };
}

/**
 * Hook-like para uso em eventos
 */
export function withClickGuard(
  handler: () => void,
  delay: number = 300
): () => void {
  const guard = createClickGuard(delay);
  return () => {
    if (guard()) {
      handler();
    }
  };
}
