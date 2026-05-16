import { AppLoadingScreen } from './AppLoadingScreen';

interface DependencyLoadingScreenProps {
  message?: string;
  progress?: number;
}

export function DependencyLoadingScreen({
  message = 'Verificando componentes...',
  progress
}: DependencyLoadingScreenProps) {
  return (
    <AppLoadingScreen
      title="Preparando ambiente do sistema"
      message={message}
      progress={progress}
    />
  );
}
