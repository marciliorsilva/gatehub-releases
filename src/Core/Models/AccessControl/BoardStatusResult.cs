namespace comandasXml.Models.AccessControl
{
    /// <summary>
    /// Resultado completo de consulta de diagnóstico da placa SEC.
    ///
    /// Combina resposta do comando VERIFY (55 AA 00 00) e MONITOR (55 AA 02 00):
    ///   - TCP status → Tcp1Connected, Tcp2Connected
    ///   - I/O status → relés, temporização, LEDs, entradas (botões/sensores)
    ///
    /// RawHex preservado para seção técnica da modal de diagnóstico.
    /// </summary>
    public class BoardStatusResult
    {
        public bool    Success      { get; set; }
        public string? ErrorMessage { get; set; }
        public DateTime ReadAt      { get; set; } = DateTime.UtcNow;

        // ── Comunicação TCP ──────────────────────────────────────────────────────
        // Fonte: FUNC_VERIFY (0x00) — bit0/bit1 de B0
        public bool Tcp1Connected { get; set; }
        public bool Tcp2Connected { get; set; }

        // ── Relés ────────────────────────────────────────────────────────────────
        // Fonte: FUNC_MONITOR (0x02) — B0 bits 0-3; B3=tempo rele1, B4=tempo rele2
        public bool Relay1On    { get; set; }
        public bool Relay1Timed { get; set; }   // bit1 de B0 → relé 1 com temporizador ativo
        public bool Relay2On    { get; set; }
        public bool Relay2Timed { get; set; }   // bit3 de B0 → relé 2 com temporizador ativo
        public int? Relay1RemainingTime { get; set; }   // B3: tempo restante relé 1
        public int? Relay2RemainingTime { get; set; }   // B4: tempo restante relé 2

        // ── LEDs ─────────────────────────────────────────────────────────────────
        // Fonte: FUNC_MONITOR (0x02) — B0 bits 4-7
        public bool Led0On { get; set; }
        public bool Led1On { get; set; }
        public bool Led2On { get; set; }
        public bool Led3On { get; set; }

        // ── Entradas (botões/sensores) ───────────────────────────────────────────
        // Fonte: FUNC_MONITOR (0x02) — B2, lógica invertida (0=ativo/fechado)
        // Mapeamento: Botão1=bit0(Rg6), Botão2=bit1(Rb3), Botão3=bit2(Rb2),
        //             Botão4=bit3(Rb1), Botão5=bit4(Rb0), Botão6=bit5(Ser1)
        public bool? Button1Active { get; set; }
        public bool? Button2Active { get; set; }
        public bool? Button3Active { get; set; }
        public bool? Button4Active { get; set; }
        public bool? Button5Active { get; set; }
        public bool? Button6Active { get; set; }

        // ── Seção técnica ────────────────────────────────────────────────────────
        public string TcpRequestHex  { get; set; } = string.Empty;
        public string TcpResponseHex { get; set; } = string.Empty;
        public string IoRequestHex   { get; set; } = string.Empty;
        public string IoResponseHex  { get; set; } = string.Empty;
    }
}
