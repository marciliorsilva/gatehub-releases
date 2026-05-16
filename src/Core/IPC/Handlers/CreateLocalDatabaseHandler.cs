using comandasXml.IPC;
using comandasXml.Services;

namespace comandasXml.IPC.Handlers
{
    /// <summary>
    /// Handler para criar banco de dados local usando DatabaseProvisionService
    /// </summary>
    public class CreateLocalDatabaseHandler : IIPCHandler
    {
        private readonly LocalDbDetectionService _detectionService;
        private readonly DatabaseProvisionService _provisionService;
        private readonly DatabaseConfigService _configService;
        private readonly LoggingService _logger;

        public string ActionName => IPCActions.CREATE_LOCAL_DATABASE;

        public CreateLocalDatabaseHandler()
        {
            _detectionService = new LocalDbDetectionService();
            _provisionService = new DatabaseProvisionService();
            _configService = new DatabaseConfigService();
            _logger = LoggingService.Instance;
        }

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            const string dbName = "MHAcessoDB";

            try
            {
                _logger.LogDatabaseProvisionStart(dbName);
                Console.WriteLine("\n===========================================");
                Console.WriteLine("CRIANDO BANCO DE DADOS LOCAL");
                Console.WriteLine("===========================================");

                // ETAPA 1: Validar se LocalDB está instalado
                Console.WriteLine("→ Verificando instalação do LocalDB...");
                _logger.LogInfo("[Database Creation] Validando LocalDB");
                bool isInstalled = _detectionService.IsLocalDbInstalled();

                if (!isInstalled)
                {
                    Console.WriteLine("✗ LocalDB não está instalado");
                    Console.WriteLine("===========================================\n");

                    _logger.LogError($"[Database Creation] LocalDB não instalado - impossível criar banco '{dbName}'");
                    _logger.LogDatabaseProvisionEnd(dbName, false, "LocalDB não instalado");

                    return IPCResponse.CreateError(
                        "LocalDB não está instalado. Por favor, instale o LocalDB antes de criar o banco de dados.",
                        message.RequestId
                    );
                }

                Console.WriteLine("✓ LocalDB instalado e acessível");
                _logger.LogInfo("[Database Creation] LocalDB validado");

                // ETAPA 2: Provisionar banco de dados completo
                Console.WriteLine("→ Provisionando banco de dados...");
                _logger.LogInfo($"[Database Creation] Iniciando provisionamento de '{dbName}'");
                var (success, statusMessage) = await _provisionService.ProvisionDatabaseAsync();

                if (success)
                {
                    Console.WriteLine("✓ Banco criado com sucesso");
                    _logger.LogDatabaseCreation(dbName, true, statusMessage);

                    // ETAPA 3: Salvar configuração não appsettings.json
                    Console.WriteLine("→ Salvando configuração não appsettings.json...");
                    var config = new DatabaseConfig
                    {
                        Type = "local",
                        Server = "(localdb)\\MSSQLLocalDB",
                        Database = dbName,
                        IntegratedSecurity = true
                    };
                    _configService.SaveDatabaseConfig(config, setupCompleted: true);
                    Console.WriteLine("✓ Configuração salva com SetupCompleted=true");

                    // ETAPA 4: Obter informações do banco
                    var dbInfo = await _provisionService.GetDatabaseInfoAsync();

                    if (dbInfo != null)
                    {
                        Console.WriteLine($"   📊 Banco: {dbInfo.DatabaseName}");
                        Console.WriteLine($"   📊 Tamanho: {dbInfo.SizeMB:F2} MB");
                        Console.WriteLine($"   📊 Usuários: {dbInfo.UserCount}");
                        Console.WriteLine("===========================================\n");

                        _logger.LogInfo($"[Database Creation] Banco: {dbInfo.DatabaseName}, Tamanho: {dbInfo.SizeMB:F2} MB, Usuários: {dbInfo.UserCount}");
                        _logger.LogDatabaseProvisionEnd(dbName, true, statusMessage);

                        return IPCResponse.CreateSuccess(
                            new
                            {
                                message = statusMessage,
                                database = new
                                {
                                    name = dbInfo.DatabaseName,
                                    instance = dbInfo.ServerInstance,
                                    sizeMB = Math.Round(dbInfo.SizeMB, 2),
                                    userCount = dbInfo.UserCount,
                                    comandaCount = dbInfo.ComandaCount
                                }
                            },
                            message.RequestId
                        );
                    }
                    else
                    {
                        Console.WriteLine("===========================================\n");
                        _logger.LogDatabaseProvisionEnd(dbName, true, statusMessage);
                        
                        return IPCResponse.CreateSuccess(
                            new { message = statusMessage },
                            message.RequestId
                        );
                    }
                }
                else
                {
                    Console.WriteLine($"? Erro: {statusMessage}");
                    Console.WriteLine("===========================================\n");
                    
                    _logger.LogDatabaseCreation(dbName, false, statusMessage);
                    
                    // Determinar mensagem amigável baseada não erro
                    string friendlyMessage = statusMessage;
                    
                    if (statusMessage.Contains("Cannot open database"))
                    {
                        friendlyMessage = "Não foi possível conectar ao banco de dados. Verifique se o LocalDB está em execução.";
                        _logger.LogError("[Database Creation] Erro de conexão com banco");
                    }
                    else if (statusMessage.Contains("permission", StringComparison.OrdinalIgnoreCase))
                    {
                        friendlyMessage = "Permissão negada. Execute a aplicação como administrador.";
                        _logger.LogError("[Database Creation] Erro de permissão");
                    }
                    else if (statusMessage.Contains("timeout", StringComparison.OrdinalIgnoreCase))
                    {
                        friendlyMessage = "Tempo limite excedido ao conectar ao banco. O LocalDB pode estar muito lento.";
                        _logger.LogError("[Database Creation] Timeout de conexão");
                    }
                    else if (statusMessage.Contains("já configurado"))
                    {
                        // Se banco já existe e está configurado, salvar config e retornar sucesso
                        Console.WriteLine("→ Banco já estava configurado");
                        _logger.LogInfo($"[Database Creation] Banco '{dbName}' já estava configurado");

                        // Salvar configuração mesmo assim
                        var config = new DatabaseConfig
                        {
                            Type = "local",
                            Server = "(localdb)\\MSSQLLocalDB",
                            Database = dbName,
                            IntegratedSecurity = true
                        };
                        _configService.SaveDatabaseConfig(config, setupCompleted: true);
                        Console.WriteLine("✓ Configuração atualizada com SetupCompleted=true");

                        var dbInfo = await _provisionService.GetDatabaseInfoAsync();
                        if (dbInfo != null)
                        {
                            _logger.LogDatabaseProvisionEnd(dbName, true, "Banco já configurado");
                            
                            return IPCResponse.CreateSuccess(
                                new
                                {
                                    message = "Banco de dados já estava configurado e pronto para uso.",
                                    database = new
                                    {
                                        name = dbInfo.DatabaseName,
                                        instance = dbInfo.ServerInstance,
                                        sizeMB = Math.Round(dbInfo.SizeMB, 2),
                                        userCount = dbInfo.UserCount,
                                        comandaCount = dbInfo.ComandaCount
                                    }
                                },
                                message.RequestId
                            );
                        }
                    }
                    
                    _logger.LogDatabaseProvisionEnd(dbName, false, friendlyMessage);
                    
                    return IPCResponse.CreateError(
                        $"Erro ao criar banco de dados: {friendlyMessage}",
                        message.RequestId
                    );
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"? Exceção não tratada: {ex.Message}");
                Console.WriteLine($"   Stack: {ex.StackTrace}");
                Console.WriteLine("===========================================\n");
                
                _logger.LogError($"[Database Creation] Exceção não tratada ao criar '{dbName}'", ex);
                _logger.LogDatabaseProvisionEnd(dbName, false, $"Exceção: {ex.Message}");
                
                return IPCResponse.CreateError(
                    $"Erro inesperado ao criar banco: {ex.Message}. Verifique os logs para mais detalhes.",
                    message.RequestId
                );
            }
        }
    }
}

