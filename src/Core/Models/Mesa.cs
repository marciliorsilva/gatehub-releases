using System;

namespace comandasXml.Models
{
    /// <summary>
    /// Entidade que representa uma Mesa fixa do estabelecimento.
    /// Mesas so pontos fixos onde clientes se sentam e consomem.
    /// A comanda da mesa acumula todos os pedidos feitos naquele local.
    /// </summary>
    /// <remarks>
    /// Regras de Negócio:
    /// 1. Cada mesa tem um identificador único (ex: "A01", "VARANDA-3", "VIP-1")
    /// 2. A mesa pode ser bloqueada para manuteno ou reserva
    /// 3. A capacidade define quantas pessoas podem sentar
    /// 4. O setor agrupa mesas por localização (Salo, Varanda, VIP, etc.)
    /// 5. Quando a mesa  liberada, a comanda associada também  liberada
    /// </remarks>
    public class Mesa
    {
        /// <summary>
        /// ID único da mesa não banco de dados
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Identificador visual da mesa.
        /// Pode ser número simples (1, 2, 3) ou código alfanumrico (A01, VIP-1).
        /// </summary>
        public string Identificador { get; set; } = string.Empty;

        /// <summary>
        /// Número sequencial da mesa (para ordenao)
        /// </summary>
        public int NumeroMesa { get; set; }

        /// <summary>
        /// Setor/rea onde a mesa est localizada.
        /// Exemplos: "Salo Principal", "Varanda", "rea VIP", "Terrao"
        /// </summary>
        public string? Setor { get; set; }

        /// <summary>
        /// Capacidade máxima de pessoas na mesa
        /// </summary>
        public int Capacidade { get; set; } = 4;

        /// <summary>
        /// Indica se a mesa est ativa e disponível para uso.
        /// FALSE se a mesa est em manuteno ou desativada.
        /// </summary>
        public bool Ativa { get; set; } = true;

        /// <summary>
        /// Indica se a mesa est reservada para um horrio específico
        /// </summary>
        public bool Reservada { get; set; } = false;

        /// <summary>
        /// Nome do cliente que fez a reserva (se houver)
        /// </summary>
        public string? NomeReserva { get; set; }

        /// <summary>
        /// Data/hora da reserva
        /// </summary>
        public DateTime? DataReserva { get; set; }

        /// <summary>
        /// Descrio ou observaes sobre a mesa
        /// Exemplo: "Mesa prxima  janela", "Cadeira de rodas acessvel"
        /// </summary>
        public string? Descricao { get; set; }

        /// <summary>
        /// Posio X não mapa do estabelecimento (para layout visual)
        /// </summary>
        public int? PosicaoX { get; set; }

        /// <summary>
        /// Posio Y não mapa do estabelecimento (para layout visual)
        /// </summary>
        public int? PosicaoY { get; set; }

        /// <summary>
        /// Data de criação do registro
        /// </summary>
        public DateTime CriadoEm { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Data da última atualização
        /// </summary>
        public DateTime? AtualizadoEm { get; set; }

        // ===== RELACIONAMENTOS =====

        /// <summary>
        /// ID da comanda associada (relacionamento 1:1)
        /// </summary>
        public int ComandaId { get; set; }

        /// <summary>
        /// Comanda associada a esta mesa
        /// </summary>
        public Comanda? Comanda { get; set; }

        // ===== MTODOS DE DOMNIO =====

        /// <summary>
        /// Verifica se a mesa pode receber novos clientes
        /// </summary>
        public bool PodeReceberClientes()
        {
            return Ativa && !Reservada && (Comanda?.EstaDisponivel() ?? true);
        }

        /// <summary>
        /// Gera identificador padro baseado não setor e número
        /// </summary>
        public static string GerarIdentificador(string? setor, int numero)
        {
            if (string.IsNullOrWhiteSpace(setor))
            {
                return $"M{numero:D2}";
            }

            // Pega as primeiras 3 letras do setor
            var prefixo = setor.Length >= 3 ? setor.Substring(0, 3).ToUpper() : setor.ToUpper();
            return $"{prefixo}-{numero:D2}";
        }

        /// <summary>
        /// Reserva a mesa para um cliente
        /// </summary>
        public void Reservar(string nomeCliente, DateTime dataHora)
        {
            Reservada = true;
            NomeReserva = nomeCliente;
            DataReserva = dataHora;
            AtualizadoEm = DateTime.UtcNow;
        }

        /// <summary>
        /// Cancela a reserva da mesa
        /// </summary>
        public void CancelarReserva()
        {
            Reservada = false;
            NomeReserva = null;
            DataReserva = null;
            AtualizadoEm = DateTime.UtcNow;
        }

        /// <summary>
        /// Bloqueia a mesa para manuteno
        /// </summary>
        public void BloquearParaManutencao(string motivo)
        {
            Ativa = false;
            Descricao = $"[MANUTENO] {motivo}";
            AtualizadoEm = DateTime.UtcNow;
        }

        /// <summary>
        /// Retorna a mesa para operação normal
        /// </summary>
        public void LiberarManutencao()
        {
            Ativa = true;
            Descricao = null;
            AtualizadoEm = DateTime.UtcNow;
        }
    }
}
