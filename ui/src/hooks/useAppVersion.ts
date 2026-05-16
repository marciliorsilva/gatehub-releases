import { useState, useEffect } from 'react';
import { versionService } from '../shared/services/versionService';

interface UseAppVersionReturn {
  version: string;
  isLoading: boolean;
}

/**
 * Hook que retorna a versão atual do app buscada do backend via IPC.
 * Mostra "..." enquanto carrega e a versão real assim que disponível.
 * O resultado é cacheado — chamadas subsequentes são imediatas.
 *
 * Uso:
 *   const { version } = useAppVersion();
 *   // → "2.3.1"
 */
export function useAppVersion(): UseAppVersionReturn {
  const [version, setVersion] = useState<string>('...');
  const [isLoading, setIsLoading] = useState<boolean>(true);

  useEffect(() => {
    let cancelled = false;

    versionService.getVersion().then((v) => {
      if (!cancelled) {
        setVersion(v);
        setIsLoading(false);
      }
    });

    return () => {
      cancelled = true;
    };
  }, []);

  return { version, isLoading };
}
