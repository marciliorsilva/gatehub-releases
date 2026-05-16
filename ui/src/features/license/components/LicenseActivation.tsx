import { useEffect, useRef, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import {
  AlertCircle,
  CheckCircle,
  KeyRound,
  RefreshCw,
  ShieldCheck,
  Wifi,
  WifiOff,
} from 'lucide-react';
import { useLicense } from '../../../app/contexts/LicenseContext';
import type { LicenseStatusCode } from '../services/licenseService';

const STATUS_MESSAGES: Record<LicenseStatusCode, string | null> = {
  none: null,
  valid: null,
  valid_offline: null,
  expired: 'Sua licença expirou. Informe um novo serial para continuar.',
  invalid: 'Licença inválida. Informe o serial para ativar novamente.',
  blocked: 'Esta licença está bloqueada. Entre em contato com o suporte para regularizar o acesso.',
  network_error: 'Não foi possível validar a licença. Verifique sua conexão e tente novamente.',
};

export function LicenseActivation() {
  const { licenseStatus, isChecking, checkLicense, activateLicense } = useLicense();
  const navigate = useNavigate();

  const [serial, setSerial] = useState('');
  const [isActivating, setIsActivating] = useState(false);
  const [errorMsg, setErrorMsg] = useState<string | null>(null);
  const [successMsg, setSuccessMsg] = useState<string | null>(null);

  const inputRef = useRef<HTMLInputElement>(null);

  useEffect(() => {
    if (!isChecking) {
      inputRef.current?.focus();
    }
  }, [isChecking]);

  const handleSerialChange = (value: string) => {
    const clean = value.toUpperCase().replace(/[^A-Z0-9]/g, '');
    const variable = clean.startsWith('MH') ? clean.slice(2) : clean;
    const capped = variable.slice(0, 12);

    if (capped.length === 0) {
      setSerial('');
      setErrorMsg(null);
      return;
    }

    let formatted = `MH-${capped.slice(0, 4)}`;
    if (capped.length > 4) formatted += `-${capped.slice(4, 8)}`;
    if (capped.length > 8) formatted += `-${capped.slice(8, 12)}`;

    setSerial(formatted);
    setErrorMsg(null);
  };

  const isSerialComplete = serial.length === 17;

  const handleActivate = async () => {
    if (!serial.trim()) {
      setErrorMsg('Informe o serial da licença.');
      inputRef.current?.focus();
      return;
    }

    if (!isSerialComplete) {
      setErrorMsg('Informe o serial completo no formato MH-XXXX-XXXX-XXXX.');
      inputRef.current?.focus();
      return;
    }

    setIsActivating(true);
    setErrorMsg(null);
    setSuccessMsg(null);

    const result = await activateLicense(serial.trim());

    setIsActivating(false);

    if (result.success) {
      setSuccessMsg('Licença ativada com sucesso! Carregando o sistema...');
      setTimeout(() => {
        navigate('/login', { replace: true });
      }, 1500);
    } else {
      setErrorMsg(result.message ?? 'Erro ao ativar licença.');
      inputRef.current?.focus();
    }
  };

  const handleKeyDown = (e: React.KeyboardEvent) => {
    if (e.key === 'Enter' && isSerialComplete && !isActivating) {
      handleActivate();
    }
  };

  const contextMsg = licenseStatus ? STATUS_MESSAGES[licenseStatus.status] : null;
  const isOfflineError = licenseStatus?.status === 'network_error';

  if (isChecking) {
    return (
      <div className="min-h-screen bg-gradient-to-br from-dark-50 via-dark-100 to-dark-200 flex items-center justify-center">
        <div className="absolute inset-0 overflow-hidden pointer-events-none">
          <div className="absolute -top-40 -right-40 h-80 w-80 rounded-full bg-primary-500/12 blur-3xl" />
          <div className="absolute -bottom-40 -left-40 h-80 w-80 rounded-full bg-dark-800/6 blur-3xl" />
        </div>
        <div className="relative flex flex-col items-center gap-4 animate-fade-in">
          <div className="flex h-16 w-16 items-center justify-center rounded-2xl bg-white shadow-xl ring-1 ring-dark-100">
            <RefreshCw className="h-8 w-8 animate-spin text-primary-500" />
          </div>
          <p className="font-medium text-dark-600">Verificando licença...</p>
        </div>
      </div>
    );
  }

  return (
    <div className="min-h-screen max-h-screen overflow-y-auto bg-gradient-to-br from-dark-50 via-dark-100 to-dark-200 flex items-start justify-center p-4">
      <div className="absolute inset-0 overflow-hidden pointer-events-none">
        <div className="absolute -top-40 -right-40 h-80 w-80 rounded-full bg-primary-500/12 blur-3xl" />
        <div className="absolute -bottom-40 -left-40 h-80 w-80 rounded-full bg-dark-800/6 blur-3xl" />
      </div>

      <div className="relative mt-8 w-full max-w-lg">
        <div className="overflow-hidden rounded-2xl border border-dark-100 bg-white shadow-xl">
          <div className="relative overflow-hidden bg-gradient-to-br from-dark-800 to-dark-900 px-8 py-10 text-center">
            <div className="absolute inset-x-0 bottom-0 h-1 bg-primary-500" />
            <div className="mx-auto mb-5 flex h-20 w-20 items-center justify-center rounded-2xl bg-white/20 backdrop-blur-sm animate-scale-in">
              <div className="flex h-16 w-16 items-center justify-center rounded-xl bg-white shadow-lg">
                <ShieldCheck className="h-9 w-9 text-primary-500" />
              </div>
            </div>
            <h1 className="mb-2 text-3xl font-bold text-white">Ativação de Licença</h1>
            <p className="text-sm text-dark-100">MH Acesso - Sistema de Comandas</p>
          </div>

          <div className="animate-fade-in p-8">
            {contextMsg && !errorMsg && !successMsg && (
              <div
                className={`mb-5 flex items-start gap-3 rounded-xl border px-4 py-3 text-sm ${
                  isOfflineError
                    ? 'border-yellow-200 bg-yellow-50 text-yellow-800'
                    : 'border-red-200 bg-red-50 text-red-800'
                }`}
              >
                {isOfflineError ? (
                  <WifiOff className="mt-0.5 h-4 w-4 flex-shrink-0" />
                ) : (
                  <AlertCircle className="mt-0.5 h-4 w-4 flex-shrink-0" />
                )}
                <span>{contextMsg}</span>
              </div>
            )}

            {errorMsg && (
              <div className="mb-5 flex items-start gap-3 rounded-xl border border-red-200 bg-red-50 px-4 py-3 text-sm text-red-800 animate-shake">
                <AlertCircle className="mt-0.5 h-4 w-4 flex-shrink-0" />
                <span>{errorMsg}</span>
              </div>
            )}

            {successMsg && (
              <div className="mb-5 flex items-start gap-3 rounded-xl border border-green-200 bg-green-50 px-4 py-3 text-sm text-green-800 animate-fade-in">
                <CheckCircle className="mt-0.5 h-4 w-4 flex-shrink-0" />
                <span>{successMsg}</span>
              </div>
            )}

            <p className="mb-6 text-sm leading-relaxed text-dark-500">
              Informe o serial da sua licença para ativar o sistema. O serial tem o formato{' '}
              <span className="font-mono font-semibold text-dark-800">MH-XXXX-XXXX-XXXX</span>.
            </p>

            <div className="mb-5">
              <label className="mb-2 block text-sm font-medium text-dark-700">Serial da Licença</label>
              <div className="relative">
                <div className="absolute left-3 top-1/2 -translate-y-1/2 text-dark-400">
                  <KeyRound className="h-5 w-5" />
                </div>
                <input
                  ref={inputRef}
                  type="text"
                  value={serial}
                  onChange={(e) => handleSerialChange(e.target.value)}
                  onKeyDown={handleKeyDown}
                  placeholder="MH-XXXX-XXXX-XXXX"
                  maxLength={17}
                  disabled={isActivating || !!successMsg}
                  className="w-full rounded-xl border border-dark-200 bg-dark-50 py-3 pl-10 pr-4 font-mono text-lg uppercase tracking-wider text-dark-800 placeholder:text-dark-400 placeholder:normal-case placeholder:tracking-normal transition-all focus:border-primary-500 focus:bg-white focus:outline-none focus:ring-2 focus:ring-primary-400 disabled:opacity-60"
                />
              </div>
            </div>

            <button
              onClick={handleActivate}
              disabled={!isSerialComplete || isActivating || !!successMsg}
              className="flex w-full items-center justify-center gap-3 rounded-xl bg-primary-500 px-6 py-3.5 font-semibold text-dark-950 shadow-lg transition-all duration-200 hover:-translate-y-0.5 hover:bg-primary-600 hover:shadow-xl focus:outline-none focus:ring-2 focus:ring-primary-400 focus:ring-offset-2 disabled:cursor-not-allowed disabled:opacity-50 disabled:shadow-none"
            >
              {isActivating ? (
                <>
                  <RefreshCw className="h-5 w-5 animate-spin" />
                  <span>Ativando...</span>
                </>
              ) : (
                <>
                  <ShieldCheck className="h-5 w-5" />
                  <span>Ativar Licença</span>
                </>
              )}
            </button>

            {isOfflineError && !successMsg && (
              <button
                onClick={checkLicense}
                disabled={isChecking}
                className="mt-3 flex w-full items-center justify-center gap-2 rounded-xl border border-dark-200 px-4 py-2.5 text-sm text-dark-600 transition-all duration-200 hover:border-primary-300 hover:text-dark-900 disabled:opacity-50"
              >
                <Wifi className="h-4 w-4" />
                <span>Tentar validar novamente</span>
              </button>
            )}
          </div>
        </div>

        <div className="mt-5 space-y-1 text-center text-xs text-dark-400 animate-fade-in">
          <p>© 2026 MH ACESSO. Todos os direitos reservados.</p>
          {licenseStatus?.machineId && <p className="font-mono text-dark-300">ID: {licenseStatus.machineId}</p>}
        </div>
      </div>
    </div>
  );
}
