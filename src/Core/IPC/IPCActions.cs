namespace comandasXml.IPC
{
    /// <summary>
    /// Constantes de ações IPC do sistema
    /// </summary>
    public static class IPCActions
    {
        // Ações de licenciamento
        public const string CHECK_LICENSE    = "checkLicense";
        public const string ACTIVATE_LICENSE = "activateLicense";

        // Ações de sistema
        public const string PING = "ping";
        public const string GET_STATUS = "getStatus";
        public const string GET_APPLICATION_STARTUP_STATUS = "getApplicationStartupStatus";
        public const string CHECK_APP_UPDATE = "checkAppUpdate";
        public const string DOWNLOAD_APP_UPDATE = "downloadAppUpdate";
        public const string APPLY_APP_UPDATE = "applyAppUpdate";
        public const string CHECK_STARTUP_DEPENDENCIES = "checkStartupDependencies";
        public const string ENSURE_STARTUP_DEPENDENCIES = "ensureStartupDependencies";

        // Ações de configuração de banco de dados
        public const string CHECK_LOCALDB = "checkLocalDb";
        public const string INSTALL_LOCALDB = "installLocalDb";
        public const string INSTALL_LOCALDB_INTERACTIVE = "installLocalDbInteractive";
        public const string CREATE_LOCAL_DATABASE = "createLocalDatabase";
        public const string PROVISION_LOCAL_DATABASE = "provisionLocalDatabase";
        public const string TEST_NETWORK_CONNECTION = "testNetworkConnection";
        public const string CREATE_NETWORK_DATABASE = "createNetworkDatabase";

        // Ações de autenticação
        public const string LOGIN = "login";
        public const string LOGOUT = "logout";

        // Ações de gerenciamento de usuários
        public const string CREATE_USER = "createUser";
        public const string LIST_USERS = "listUsers";
        public const string TOGGLE_USER_STATUS = "toggleUserStatus";
        public const string UPDATE_USER = "updateUser";
        public const string DELETE_USER = "deleteUser";
        public const string RESET_USER_PASSWORD = "resetUserPassword";
        public const string CHANGE_PASSWORD = "changePassword";

        // Ações de comandas - Operações por origem
        public const string ABRIR_COMANDA_CARTÃO = "abrirComandaCartao";
        public const string ABRIR_COMANDA_MESA = "abrirComandaMesa";
        public const string ABRIR_COMANDA_QRCODE = "abrirComandaQrCode";
        public const string FECHAR_COMANDA = "fecharComanda";
        public const string VINCULAR_ORIGEM = "vincularOrigem";

        // Ações de comandas - Consultas
        public const string CONSULTAR_COMANDA_NUMERO = "consultarComandaNumero";
        public const string CONSULTAR_COMANDA_CARTÃO = "consultarComandaCartao";
        public const string CONSULTAR_COMANDA_MESA = "consultarComandaMesa";
        public const string CONSULTAR_COMANDA_QRCODE = "consultarComandaQrCode";
        public const string LISTAR_MESAS_DISPONIVEIS = "listarMesasDisponiveis";
        public const string LISTAR_CARTOES_DISPONIVEIS = "listarCartoesDisponiveis";
        public const string LISTAR_CARTOES_EM_USO = "listarCartoesEmUso";

        // Ações de monitoramento
        public const string GET_ALERTAS_ATIVOS = "getAlertasAtivos";
        public const string GET_ESTATISTICAS_MONITORAMENTO = "getEstatisticasMonitoramento";
        public const string MARCAR_ALERTA_VISUALIZADO = "marcarAlertaVisualizado";
        public const string MARCAR_ALERTA_RESOLVIDO = "marcarAlertaResolvido";
        public const string ATUALIZAR_CONFIG_MONITORAMENTO = "atualizarConfigMonitoramento";
        public const string INICIAR_MONITORAMENTO = "iniciarMonitoramento";
        public const string PARAR_MONITORAMENTO = "pararMonitoramento";

        // Ações de perdas e cancelamentos
        public const string REGISTRAR_PERDA = "registrarPerda";
        public const string LISTAR_PERDAS = "listarPerdas";
        public const string PROCESSAR_PERDA = "processarPerda";
        public const string GET_METRICAS_PERDAS = "getMetricasPerdas";
        public const string GET_TIPOS_PERDAS = "getTiposPerdas";

        // Logs de sistema
        public const string GET_SYSTEM_LOGS   = "getSystemLogs";
        public const string CLEAR_SYSTEM_LOGS = "clearSystemLogs";

        // Realtime LAN (experimental)
        public const string GET_REALTIME_STATUS = "getRealtimeStatus";
        public const string START_REALTIME      = "startRealtime";
        public const string STOP_REALTIME       = "stopRealtime";

        // Diagnóstico operacional (ADMIN_MASTER)
        public const string GET_DIAGNOSTIC_INFO = "getDiagnosticInfo";

        // Ações de sistema — utilitários
        public const string PING_LEGACY          = "ping";
        public const string GET_STATUS_LEGACY    = "getStatus";
        public const string CLOSE_APPLICATION    = "close-application";
        public const string SELECT_FOLDER        = "select-folder";
        public const string TEST_IPC             = "testIpc";

        // Ações de configuração de banco de dados — variantes
        public const string CHECK_DATABASE_HEALTH   = "check-database-health";
        public const string CHECK_SETUP_COMPLETED   = "check-setup-completed";
        public const string GET_DATABASE_CONFIG     = "get-database-config";
        public const string SAVE_DATABASE_CONFIG    = "save-database-config";
        public const string TEST_DATABASE_CONNECTION = "test-database-connection";

        // Ações de app settings
        public const string GET_APP_SETTING    = "get-app-setting";
        public const string UPDATE_APP_SETTING = "update-app-setting";

        // Ações de reset
        public const string RESET_CONFIGURATIONS = "reset-configurations";
        public const string RESET_FOR_NEW_SETUP  = "reset-for-new-setup";

        // Ações de comandas — CRUD
        public const string LIST_COMANDAS       = "list-comandas";
        public const string LISTAR_TODAS_COMANDAS = "listarTodasComandas";
        public const string CREATE_COMANDA      = "create-comanda";
        public const string CREATE_COMANDA_RANGE = "create-comanda-range";
        public const string UPDATE_COMANDA      = "update-comanda";
        public const string DELETE_COMANDA      = "delete-comanda";
        public const string SAVE_COMANDA_XML    = "save-comanda-xml";

        // Ações de dashboard
        public const string GET_DASHBOARD_METRICS = "get-dashboard-metrics";
        public const string GET_DASHBOARD_HEATMAP = "get-dashboard-heatmap";

        // Ações de admin — mesas
        public const string ADMIN_LISTAR_MESAS         = "admin-listar-mesas";
        public const string ADMIN_CRIAR_MESA            = "admin-criar-mesa";
        public const string ADMIN_ATUALIZAR_MESA        = "admin-atualizar-mesa";
        public const string ADMIN_DELETAR_MESA          = "admin-deletar-mesa";
        public const string ADMIN_RESERVAR_MESA         = "admin-reservar-mesa";
        public const string ADMIN_CANCELAR_RESERVA_MESA = "admin-cancelar-reserva-mesa";
        public const string ADMIN_ALTERNAR_MESA         = "admin-alternar-mesa";
        public const string ADMIN_LISTAR_SETORES        = "admin-listar-setores";

        // Ações de admin — cartões físicos
        public const string ADMIN_LISTAR_CARTOES        = "admin-listar-cartoes";
        public const string ADMIN_CRIAR_CARTAO          = "admin-criar-cartao";
        public const string ADMIN_CRIAR_CARTOES_LOTE    = "admin-criar-cartoes-lote";
        public const string ADMIN_DELETAR_CARTAO        = "admin-deletar-cartao";
        public const string ADMIN_DELETAR_TODOS_CARTOES = "admin-deletar-todos-cartoes";
        public const string ADMIN_ALTERNAR_CARTAO       = "admin-alternar-cartao";

        // Ações de admin — QR codes
        public const string ADMIN_LISTAR_QRCODES     = "admin-listar-qrcodes";
        public const string ADMIN_CRIAR_QRCODE       = "admin-criar-qrcode";
        public const string ADMIN_GERAR_QRCODES_LOTE = "admin-gerar-qrcodes-lote";
        public const string ADMIN_DELETAR_QRCODE     = "admin-deletar-qrcode";
        public const string ADMIN_ALTERNAR_QRCODE    = "admin-alternar-qrcode";
    }
}
