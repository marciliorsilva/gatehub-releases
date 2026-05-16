import { AlertTriangle, Clock, WifiOff } from 'lucide-react';
import { useLicense } from '../../app/contexts';

interface LicenseExpiryBannerProps {
  /** Modo compacto para terminais — texto menor, padding reduzido */
  compact?: boolean;
}

/**
 * Calcula quantos dias inteiros restam até a data informada.
 * Retorna null se a data for inválida ou ausente.
 */
function getDaysUntil(dateStr: string | undefined): number | null {
  if (!dateStr) return null;
  const target = new Date(dateStr);
  if (isNaN(target.getTime())) return null;
  const now = new Date();
  const diffMs = target.getTime() - now.getTime();
  return Math.floor(diffMs / (1000 * 60 * 60 * 24));
}

function formatExpiryDate(dateStr: string): string {
  const d = new Date(dateStr);
  return d.toLocaleDateString('pt-BR', { day: '2-digit', month: '2-digit', year: 'numeric' });
}

/**
 * Banner de aviso de vencimento de licença.
 *
 * Exibe três níveis de urgência:
 * - Crítico  (≤ 7 dias) : vermelho
 * - Alerta   (≤ 30 dias): laranja
 * - Aviso    (≤ 60 dias): amarelo
 *
 * Também mostra aviso específico quando o app está em modo offline (valid_offline).
 * Não renderiza nada fora dessas condições.
 */
export function LicenseExpiryBanner({ compact = false }: LicenseExpiryBannerProps) {
  const { licenseStatus } = useLicense();

  if (!licenseStatus?.isLicensed) return null;

  const { status, expirationDate, offlineGraceDays } = licenseStatus;
  const isOffline = status === 'valid_offline';
  const daysLeft = getDaysUntil(expirationDate);

  // Offline: exibe aviso apenas — sem contagem de dias de validade
  if (isOffline) {
    const px = compact ? 'px-4 py-1.5' : 'px-6 py-2';
    return (
      <div className={`border-b border-blue-200 bg-blue-50 ${px}`}>
        <div className="flex items-center gap-2">
          <WifiOff className={`flex-shrink-0 text-blue-500 ${compact ? 'h-3.5 w-3.5' : 'h-4 w-4'}`} />
          <p className={`font-medium text-blue-800 ${compact ? 'text-xs' : 'text-sm'}`}>
            Sem conexão com o servidor.
            {offlineGraceDays != null && offlineGraceDays > 0
              ? ` Funcionando offline — reconecte dentro de ${offlineGraceDays} dias para renovar a validação.`
              : ' Reconecte para renovar a validação.'}
          </p>
        </div>
      </div>
    );
  }

  // Sem data de expiração ou muito longe → não exibe nada
  if (daysLeft === null || daysLeft > 60) return null;

  const px = compact ? 'px-4 py-1.5' : 'px-6 py-2';

  if (daysLeft <= 0) {
    return (
      <div className={`border-b border-red-300 bg-red-50 ${px}`}>
        <div className="flex items-center gap-2">
          <AlertTriangle className={`flex-shrink-0 text-red-600 ${compact ? 'h-3.5 w-3.5' : 'h-4 w-4'}`} />
          <p className={`font-semibold text-red-800 ${compact ? 'text-xs' : 'text-sm'}`}>
            Sua licença venceu
            {expirationDate ? ` em ${formatExpiryDate(expirationDate)}` : ''}.
            {' '}Entre em contato para renovar.
          </p>
        </div>
      </div>
    );
  }

  if (daysLeft <= 7) {
    return (
      <div className={`border-b border-red-300 bg-red-50 ${px}`}>
        <div className="flex items-center gap-2">
          <AlertTriangle className={`flex-shrink-0 animate-pulse text-red-600 ${compact ? 'h-3.5 w-3.5' : 'h-4 w-4'}`} />
          <p className={`font-semibold text-red-800 ${compact ? 'text-xs' : 'text-sm'}`}>
            Sua licença vence em <strong>{daysLeft} {daysLeft === 1 ? 'dia' : 'dias'}</strong>
            {expirationDate ? ` (${formatExpiryDate(expirationDate)})` : ''}.
            {' '}Renove agora para evitar interrupção.
          </p>
        </div>
      </div>
    );
  }

  if (daysLeft <= 30) {
    return (
      <div className={`border-b border-warning-300 bg-warning-50 ${px}`}>
        <div className="flex items-center gap-2">
          <Clock className={`flex-shrink-0 text-warning-600 ${compact ? 'h-3.5 w-3.5' : 'h-4 w-4'}`} />
          <p className={`font-medium text-warning-800 ${compact ? 'text-xs' : 'text-sm'}`}>
            Sua licença vence em <strong>{daysLeft} dias</strong>
            {expirationDate ? ` (${formatExpiryDate(expirationDate)})` : ''}.
            {' '}Renove em breve para manter o acesso.
          </p>
        </div>
      </div>
    );
  }

  // 31–60 dias: aviso leve
  return (
    <div className={`border-b border-yellow-200 bg-yellow-50 ${px}`}>
      <div className="flex items-center gap-2">
        <Clock className={`flex-shrink-0 text-yellow-600 ${compact ? 'h-3.5 w-3.5' : 'h-4 w-4'}`} />
        <p className={`text-yellow-800 ${compact ? 'text-xs' : 'text-sm'}`}>
          Sua licença vence em <strong>{daysLeft} dias</strong>
          {expirationDate ? ` (${formatExpiryDate(expirationDate)})` : ''}.
        </p>
      </div>
    </div>
  );
}
