namespace comandasXml.Models.AccessControl
{
    /// <summary>
    /// Status completo da controladora obtido via consulta UDP.
    /// Representa o estado dos componentes físicos do dispositivo no momento da leitura.
    ///
    /// PROTOCOLO SEC (55 AA):
    ///   A placa envia pacotes com funcao (byte[2]) que determina quais campos são válidos.
    ///   - Funcao 0x00: conexão verificada → Tcp1Connected, Tcp2Connected
    ///   - Funcao 0x02: monitoramento → Relay1/2, Ser1/2, Rb0-3, Rg6, TempoRele1/2
    ///   - Funcao 0x03: IO → Relay1/2, Led2/3, H2/3, E0/1, G4/5
    ///
    /// Campos sem sufixo nullable (bool) são preenchidos de acordo com a funcao recebida.
    /// Campos nullable (bool?) são opcionais — só presentes em determinadas funções.
    /// </summary>
    public class TurnstileStatus
    {
        /// <summary>Indica se a leitura do status foi bem-sucedida</summary>
        public bool IsValid { get; set; }

        /// <summary>Timestamp da leitura</summary>
        public DateTime ReadAt { get; set; } = DateTime.UtcNow;

        /// <summary>Bytes brutos da resposta UDP para diagnóstico</summary>
        public byte[] RawBytes { get; set; } = Array.Empty<byte>();

        /// <summary>
        /// Código de função da resposta (byte[2] do frame 55 AA).
        /// 0x00 = verify, 0x02 = monitor, 0x03 = IO
        /// </summary>
        public byte Funcao { get; set; }

        // --- Relés (disponível em funcao 0x02 e 0x03) ---

        /// <summary>Estado do Relé 1 (true = ativado)</summary>
        public bool Relay1Active { get; set; }

        /// <summary>Estado do Relé 2 (true = ativado)</summary>
        public bool Relay2Active { get; set; }

        // --- LEDs (disponível em funcao 0x03) ---

        /// <summary>Estado do LED 1 — não mapeado no protocolo 55 AA atual</summary>
        public bool Led1On { get; set; }

        /// <summary>Estado do LED 2 (true = aceso) — funcao 0x03: bit 4 de B0</summary>
        public bool Led2On { get; set; }

        /// <summary>Estado do LED 3 (true = aceso) — funcao 0x03: bit 5 de B0</summary>
        public bool Led3On { get; set; }

        // --- Entradas digitais / botões (mapeados via funcao 0x03) ---

        /// <summary>Entrada digital E0 — mapeada como Button1 para compatibilidade com frontend</summary>
        public bool Button1Pressed { get; set; }

        /// <summary>Entrada digital E1 — mapeada como Button2 para compatibilidade com frontend</summary>
        public bool Button2Pressed { get; set; }

        // --- Conexões TCP (disponível em funcao 0x00) ---

        /// <summary>Indica se TCP1 estava ativo segundo o status do dispositivo</summary>
        public bool Tcp1Connected { get; set; }

        /// <summary>Indica se TCP2 estava ativo segundo o status do dispositivo</summary>
        public bool Tcp2Connected { get; set; }

        // -----------------------------------------------------------------------
        // Campos específicos do protocolo 55 AA (Python como referência)
        // -----------------------------------------------------------------------

        /// <summary>
        /// Temporização do Relé 1 em ticks de hardware (funcao 0x02, byte B3).
        /// Unidade exata depende do firmware — validar com hardware real.
        /// </summary>
        public int? TempoRele1 { get; set; }

        /// <summary>
        /// Temporização do Relé 2 em ticks de hardware (funcao 0x02, byte B4).
        /// </summary>
        public int? TempoRele2 { get; set; }

        // --- Serial / portas (funcao 0x02: byte B2, lógica invertida) ---

        /// <summary>SER1 ativo — bit 5 de B2 == 0 (lógica invertida)</summary>
        public bool? Ser1Ativo { get; set; }

        /// <summary>SER2 ativo — bit 6 de B2 == 0 (lógica invertida)</summary>
        public bool? Ser2Ativo { get; set; }

        // --- Portas RB (funcao 0x02: byte B2, lógica invertida) ---

        /// <summary>RB0 ativo — bit 4 de B2 == 0 (lógica invertida)</summary>
        public bool? Rb0Ativo { get; set; }

        /// <summary>RB1 ativo — bit 3 de B2 == 0 (lógica invertida)</summary>
        public bool? Rb1Ativo { get; set; }

        /// <summary>RB2 ativo — bit 2 de B2 == 0 (lógica invertida)</summary>
        public bool? Rb2Ativo { get; set; }

        /// <summary>RB3 ativo — bit 1 de B2 == 0 (lógica invertida)</summary>
        public bool? Rb3Ativo { get; set; }

        /// <summary>RG6 ativo — bit 0 de B2 == 0 (lógica invertida)</summary>
        public bool? Rg6Ativo { get; set; }

        // --- Portas H, E, G (funcao 0x03: byte B1, lógica direta) ---

        /// <summary>H2 ativo — bit 4 de B1 == 1</summary>
        public bool? H2Ativo { get; set; }

        /// <summary>H3 ativo — bit 5 de B1 == 1</summary>
        public bool? H3Ativo { get; set; }

        /// <summary>E0 ativo — bit 2 de B1 == 1</summary>
        public bool? E0Ativo { get; set; }

        /// <summary>E1 ativo — bit 3 de B1 == 1</summary>
        public bool? E1Ativo { get; set; }

        /// <summary>G4 ativo — bit 0 de B1 == 1</summary>
        public bool? G4Ativo { get; set; }

        /// <summary>G5 ativo — bit 1 de B1 == 1</summary>
        public bool? G5Ativo { get; set; }

        // -----------------------------------------------------------------------
        // Versão/temperatura (mantidos para compatibilidade — não usados no 55 AA)
        // -----------------------------------------------------------------------

        /// <summary>Versão de firmware reportada pelo dispositivo (se disponível)</summary>
        public string? FirmwareVersion { get; set; }

        /// <summary>Temperatura interna do dispositivo em °C (se disponível)</summary>
        public float? TemperatureCelsius { get; set; }

        /// <summary>Mensagem de erro caso IsValid seja false</summary>
        public string? ErrorMessage { get; set; }

        // -----------------------------------------------------------------------
        // Factories
        // -----------------------------------------------------------------------

        /// <summary>
        /// Cria uma instância de status inválida com mensagem de erro
        /// </summary>
        public static TurnstileStatus CreateInvalid(string errorMessage) => new()
        {
            IsValid = false,
            ErrorMessage = errorMessage
        };

        // -----------------------------------------------------------------------
        // Formatação
        // -----------------------------------------------------------------------

        /// <summary>
        /// Retorna um resumo textual do status para log/diagnóstico
        /// </summary>
        public string ToSummary()
        {
            if (!IsValid)
                return $"[INVÁLIDO] {ErrorMessage}";

            var parts = new System.Text.StringBuilder();
            parts.Append($"Funcao=0x{Funcao:X2} ");

            if (Funcao == 0x00)
            {
                parts.Append($"TCP1={Tcp1Connected} TCP2={Tcp2Connected}");
            }
            else if (Funcao == 0x02)
            {
                parts.Append($"Relay1={Relay1Active} Relay2={Relay2Active} ");
                parts.Append($"TCP1={Tcp1Connected} TCP2={Tcp2Connected} ");
                if (TempoRele1.HasValue) parts.Append($"T1={TempoRele1} T2={TempoRele2} ");
            }
            else if (Funcao == 0x03)
            {
                parts.Append($"Relay1={Relay1Active} Relay2={Relay2Active} ");
                parts.Append($"Led2={Led2On} Led3={Led3On} ");
                parts.Append($"E0={E0Ativo} E1={E1Ativo}");
            }
            else
            {
                parts.Append($"Relay1={Relay1Active} Relay2={Relay2Active} ");
                parts.Append($"Led2={Led2On} Led3={Led3On} ");
                parts.Append($"TCP1={Tcp1Connected} TCP2={Tcp2Connected}");
            }

            parts.Append($" LidoEm={ReadAt:HH:mm:ss.fff}");
            return parts.ToString();
        }
    }
}
