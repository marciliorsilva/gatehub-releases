namespace comandasXml.IPC
{
    /// <summary>
    /// Constantes de ações IPC do MH Controladoras.
    /// Cada constante corresponde a um handler registrado em IPCManager.
    /// Handlers AccessControl usam prefixo "ac-" definidos inline.
    /// </summary>
    public static class IPCActions
    {
        // Licenciamento
        public const string CHECK_LICENSE    = "checkLicense";
        public const string ACTIVATE_LICENSE = "activateLicense";

        // Sistema
        public const string PING                            = "ping";
        public const string GET_STATUS                      = "getStatus";
        public const string GET_APPLICATION_STARTUP_STATUS  = "getApplicationStartupStatus";
        public const string CHECK_STARTUP_DEPENDENCIES      = "checkStartupDependencies";
        public const string ENSURE_STARTUP_DEPENDENCIES     = "ensureStartupDependencies";
        public const string CLOSE_APPLICATION               = "close-application";
        public const string TEST_IPC                        = "testIpc";

        // Updates (Velopack)
        public const string CHECK_APP_UPDATE    = "checkAppUpdate";
        public const string DOWNLOAD_APP_UPDATE = "downloadAppUpdate";
        public const string APPLY_APP_UPDATE    = "applyAppUpdate";

        // Banco de dados local
        public const string CHECK_LOCALDB               = "checkLocalDb";
        public const string INSTALL_LOCALDB             = "installLocalDb";
        public const string INSTALL_LOCALDB_INTERACTIVE = "installLocalDbInteractive";
        public const string CREATE_LOCAL_DATABASE       = "createLocalDatabase";
        public const string PROVISION_LOCAL_DATABASE    = "provisionLocalDatabase";
        public const string CHECK_DATABASE_HEALTH       = "check-database-health";
        public const string TEST_DATABASE_CONNECTION    = "test-database-connection";
        public const string CHECK_SETUP_COMPLETED       = "check-setup-completed";
        public const string GET_DATABASE_CONFIG         = "get-database-config";
        public const string SAVE_DATABASE_CONFIG        = "save-database-config";

        // Logs de sistema
        public const string GET_SYSTEM_LOGS   = "getSystemLogs";
        public const string CLEAR_SYSTEM_LOGS = "clearSystemLogs";

        // App settings
        public const string GET_APP_SETTING    = "get-app-setting";
        public const string UPDATE_APP_SETTING = "update-app-setting";
        public const string SELECT_FOLDER      = "select-folder";

        // Reset / configuração
        public const string RESET_CONFIGURATIONS = "reset-configurations";
        public const string RESET_FOR_NEW_SETUP  = "reset-for-new-setup";
    }
}
