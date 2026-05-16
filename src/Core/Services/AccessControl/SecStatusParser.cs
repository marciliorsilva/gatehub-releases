using comandasXml.Models.AccessControl;

namespace comandasXml.Services.AccessControl
{
    /// <summary>
    /// Parser de status da placa SEC (protocolo 55 AA).
    ///
    /// Implementa exatamente a lógica do Python parse_status_udp():
    ///
    ///   Estrutura do frame UDP de status:
    ///     Byte 0: 0x55  (header 1)
    ///     Byte 1: 0xAA  (header 2)
    ///     Byte 2: funcao (0x00=verify, 0x02=monitor, 0x03=IO)
    ///     Byte 3: tamanho dos dados
    ///     Byte 4+: bytes de status (offset 4 para funcao != 0x02)
    ///     Byte 5+: bytes de status (offset 5 para funcao == 0x02)
    ///
    ///   Bytes de status B0..B5 a partir do offset:
    ///     B0: relay/LED/TCP flags
    ///     B1: H/E/G flags (funcao 0x03)
    ///     B2: SER/RB flags (funcao 0x02, lógica invertida)
    ///     B3: tempo_rele1 (funcao 0x02)
    ///     B4: tempo_rele2 (funcao 0x02)
    ///
    /// NÃO há checksum neste protocolo — Python não valida checksum.
    /// </summary>
    public static class SecStatusParser
    {
        private const byte PROTO_H1 = 0x55;
        private const byte PROTO_H2 = 0xAA;

        private const byte FUNC_VERIFY  = 0x00;
        private const byte FUNC_MONITOR = 0x02;
        private const byte FUNC_IO      = 0x03;

        // Python: if len(data) < 5: raise PlacaErro(...)
        private const int MIN_RESPONSE_LENGTH = 5;

        /// <summary>
        /// Interpreta os bytes de uma resposta UDP de status.
        /// Implementa parse_status_udp() do Python.
        ///
        /// Retorna TurnstileStatus com IsValid=false se os bytes forem inválidos.
        /// </summary>
        public static TurnstileStatus Parse(byte[] data)
        {
            // Python: if len(data) < 5:
            if (data == null || data.Length < MIN_RESPONSE_LENGTH)
            {
                return TurnstileStatus.CreateInvalid(
                    $"Pacote UDP insuficiente: {data?.Length ?? 0} bytes (mínimo {MIN_RESPONSE_LENGTH})");
            }

            // Python: if data[0] != 0x55 or data[1] != 0xAA:
            if (data[0] != PROTO_H1 || data[1] != PROTO_H2)
            {
                return TurnstileStatus.CreateInvalid(
                    $"Cabeçalho inválido: {data[0]:X2} {data[1]:X2} (esperado 55 AA)");
            }

            var funcao = data[2];

            // Python: offset = 5 if funcao == 0x02 else 4
            var offset = funcao == FUNC_MONITOR ? 5 : 4;

            // Python: if len(data) < offset + 1:
            if (data.Length < offset + 1)
            {
                return TurnstileStatus.CreateInvalid(
                    $"Pacote muito curto para funcao 0x{funcao:X2}: {data.Length} bytes");
            }

            try
            {
                // Python: status_bytes = {f"B{i}": data[offset+i] if offset+i < len(data) else 0 for i in range(6)}
                var b0 = offset + 0 < data.Length ? data[offset + 0] : (byte)0;
                var b1 = offset + 1 < data.Length ? data[offset + 1] : (byte)0;
                var b2 = offset + 2 < data.Length ? data[offset + 2] : (byte)0;
                var b3 = offset + 3 < data.Length ? data[offset + 3] : (byte)0;
                var b4 = offset + 4 < data.Length ? data[offset + 4] : (byte)0;

                var status = new TurnstileStatus
                {
                    IsValid = true,
                    Funcao = funcao,
                    RawBytes = data
                };

                // -----------------------------------------------------------------------
                // Python: _bit_from_label_style(bits, index)
                // bits = format(byte, "08b")  → string MSB-first
                // bits[0] = MSB = bit7, bits[7] = LSB = bit0
                // Conversão: index N → máscara = (0x80 >> N)
                // -----------------------------------------------------------------------

                if (funcao == FUNC_VERIFY)
                {
                    // Python (funcao 0x00):
                    //   status.tcp1_ativo = _bit_from_label_style(b0, 7) == 1  → bit0 de B0
                    //   status.tcp2_ativo = _bit_from_label_style(b0, 6) == 1  → bit1 de B0
                    status.Tcp1Connected = BitAt(b0, 7); // índice Python 7 = bit 0 (LSB)
                    status.Tcp2Connected = BitAt(b0, 6); // índice Python 6 = bit 1
                }

                if (funcao == FUNC_MONITOR)
                {
                    // Python (funcao 0x02):
                    //   rele1_ativo  = _bit_from_label_style(b0, 7) == 1  → bit0 de B0
                    //   rele2_ativo  = _bit_from_label_style(b0, 5) == 1  → bit2 de B0
                    //   ser2_ativo   = _bit_from_label_style(b2, 1) == 0  → bit6 de B2 (invertido)
                    //   ser1_ativo   = _bit_from_label_style(b2, 2) == 0  → bit5 de B2 (invertido)
                    //   rb0_ativo    = _bit_from_label_style(b2, 3) == 0  → bit4 de B2 (invertido)
                    //   rb1_ativo    = _bit_from_label_style(b2, 4) == 0  → bit3 de B2 (invertido)
                    //   rb2_ativo    = _bit_from_label_style(b2, 5) == 0  → bit2 de B2 (invertido)
                    //   rb3_ativo    = _bit_from_label_style(b2, 6) == 0  → bit1 de B2 (invertido)
                    //   rg6_ativo    = _bit_from_label_style(b2, 7) == 0  → bit0 de B2 (invertido)
                    //   tempo_rele1  = int(b3_bits, 2) = valor de B3
                    //   tempo_rele2  = int(b4_bits, 2) = valor de B4
                    status.Relay1Active = BitAt(b0, 7);
                    status.Relay2Active = BitAt(b0, 5);
                    status.Ser2Ativo    = !BitAt(b2, 1); // invertido
                    status.Ser1Ativo    = !BitAt(b2, 2); // invertido
                    status.Rb0Ativo     = !BitAt(b2, 3); // invertido
                    status.Rb1Ativo     = !BitAt(b2, 4); // invertido
                    status.Rb2Ativo     = !BitAt(b2, 5); // invertido
                    status.Rb3Ativo     = !BitAt(b2, 6); // invertido
                    status.Rg6Ativo     = !BitAt(b2, 7); // invertido
                    status.TempoRele1   = b3;
                    status.TempoRele2   = b4;
                }

                if (funcao == FUNC_IO)
                {
                    // Python (funcao 0x03):
                    //   led3_ativo  = _bit_from_label_style(b0, 2) == 1  → bit5 de B0
                    //   led2_ativo  = _bit_from_label_style(b0, 3) == 1  → bit4 de B0
                    //   rele2_ativo = _bit_from_label_style(b0, 5) == 1  → bit2 de B0
                    //   rele1_ativo = _bit_from_label_style(b0, 7) == 1  → bit0 de B0
                    //   h3_ativo    = _bit_from_label_style(b1, 2) == 1  → bit5 de B1
                    //   h2_ativo    = _bit_from_label_style(b1, 3) == 1  → bit4 de B1
                    //   e1_ativo    = _bit_from_label_style(b1, 4) == 1  → bit3 de B1
                    //   e0_ativo    = _bit_from_label_style(b1, 5) == 1  → bit2 de B1
                    //   g5_ativo    = _bit_from_label_style(b1, 6) == 1  → bit1 de B1
                    //   g4_ativo    = _bit_from_label_style(b1, 7) == 1  → bit0 de B1
                    status.Led3On       = BitAt(b0, 2);
                    status.Led2On       = BitAt(b0, 3);
                    status.Relay2Active = BitAt(b0, 5);
                    status.Relay1Active = BitAt(b0, 7);
                    status.H3Ativo      = BitAt(b1, 2);
                    status.H2Ativo      = BitAt(b1, 3);
                    status.E1Ativo      = BitAt(b1, 4);
                    status.E0Ativo      = BitAt(b1, 5);
                    status.G5Ativo      = BitAt(b1, 6);
                    status.G4Ativo      = BitAt(b1, 7);

                    // Mapeamento para campos genéricos do frontend
                    status.Button1Pressed = status.E0Ativo ?? false;
                    status.Button2Pressed = status.E1Ativo ?? false;
                }

                return status;
            }
            catch (Exception ex)
            {
                return TurnstileStatus.CreateInvalid($"Erro ao parsear status: {ex.Message}");
            }
        }

        // -----------------------------------------------------------------------
        // Comparação de dois snapshots
        // -----------------------------------------------------------------------

        /// <summary>
        /// Compara dois snapshots de status e retorna as propriedades que mudaram.
        /// </summary>
        public static Dictionary<string, (object? Before, object? After)> CompareStatus(
            TurnstileStatus before,
            TurnstileStatus after)
        {
            if (before == null) throw new ArgumentNullException(nameof(before));
            if (after == null) throw new ArgumentNullException(nameof(after));

            var changes = new Dictionary<string, (object?, object?)>();

            void Check<T>(string name, T b, T a) where T : IEquatable<T>
            {
                if (!b.Equals(a))
                    changes[name] = (b, a);
            }

            Check(nameof(TurnstileStatus.Relay1Active), before.Relay1Active, after.Relay1Active);
            Check(nameof(TurnstileStatus.Relay2Active), before.Relay2Active, after.Relay2Active);
            Check(nameof(TurnstileStatus.Led2On), before.Led2On, after.Led2On);
            Check(nameof(TurnstileStatus.Led3On), before.Led3On, after.Led3On);
            Check(nameof(TurnstileStatus.Button1Pressed), before.Button1Pressed, after.Button1Pressed);
            Check(nameof(TurnstileStatus.Button2Pressed), before.Button2Pressed, after.Button2Pressed);
            Check(nameof(TurnstileStatus.Tcp1Connected), before.Tcp1Connected, after.Tcp1Connected);
            Check(nameof(TurnstileStatus.Tcp2Connected), before.Tcp2Connected, after.Tcp2Connected);

            return changes;
        }

        /// <summary>
        /// Valida se o array tem cabeçalho 55 AA válido.
        /// </summary>
        public static bool IsValidFrame(byte[]? data) =>
            data is { Length: >= 3 } && data[0] == PROTO_H1 && data[1] == PROTO_H2;

        /// <summary>
        /// Formata bytes como string hexadecimal para log.
        /// </summary>
        public static string FormatHex(byte[]? data) =>
            data is { Length: > 0 } ? BitConverter.ToString(data).Replace("-", " ") : "(vazio)";

        // -----------------------------------------------------------------------
        // Helper de bit
        // -----------------------------------------------------------------------

        /// <summary>
        /// Extrai um bit de um byte usando o indexing MSB-first do Python.
        ///
        /// Python: bits = format(byte_value, "08b")  → string MSB-first
        ///         _bit_from_label_style(bits, index) == 1
        ///
        /// Conversão: índice Python N → máscara C# = (0x80 >> N)
        ///   index 0 = bit 7 (MSB) = 0x80
        ///   index 1 = bit 6      = 0x40
        ///   index 7 = bit 0 (LSB) = 0x01
        /// </summary>
        private static bool BitAt(byte value, int pythonIndex)
        {
            // pythonIndex 0 = MSB = shift 7, pythonIndex 7 = LSB = shift 0
            var mask = (byte)(0x80 >> pythonIndex);
            return (value & mask) != 0;
        }
    }
}
