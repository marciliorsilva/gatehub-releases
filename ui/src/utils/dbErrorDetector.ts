/**
 * Detecta se um erro retornado pelo backend é de banco de dados não configurado
 * ou inacessível, para exibir mensagem amigável ao invés de travar o terminal.
 */

/** Códigos e keywords que identificam erro de DB */
const DB_ERROR_CODES = ['DB_NOT_CONFIGURED'];

const DB_ERROR_KEYWORDS = [
  'SQL Network Interfaces',
  'Local Database Runtime',
  'Unable to locate a Local Database',
  'SQL Server Express',
  'server was not found or was not accessible',
  'não configurado',
  'not configured',
  'connection string',
];

export interface DbErrorInfo {
  isDbError: boolean;
  isNotConfigured: boolean;
  message: string;
}

/**
 * Analisa uma resposta IPC e determina se é um erro de banco de dados.
 * @param errorCode - errorCode retornado pelo IPCResponse
 * @param errorMessage - mensagem de erro retornada pelo backend
 */
export function detectDbError(errorCode?: string | null, errorMessage?: string | null): DbErrorInfo {
  const notConfigured =
    DB_ERROR_CODES.includes(errorCode ?? '') ||
    DB_ERROR_KEYWORDS.some(k => (errorMessage ?? '').toLowerCase().includes(k.toLowerCase()));

  const isSqlError =
    notConfigured ||
    (errorMessage ?? '').toLowerCase().includes('sql') ||
    (errorMessage ?? '').toLowerCase().includes('sqlexception') ||
    (errorMessage ?? '').toLowerCase().includes('connection');

  return {
    isDbError: isSqlError || notConfigured,
    isNotConfigured: notConfigured,
    message: errorMessage ?? 'Erro de banco de dados',
  };
}
