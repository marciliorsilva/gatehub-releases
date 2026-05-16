using System;

namespace comandasXml.Models
{
    /// <summary>
    /// Entidade que representa um QR Code dinmico para comanda digital.
    /// O cliente escaneia o QR Code com seu celular para abrir a comanda.
    /// Ideal para estabelecimentos que querem reduzir contato físico.
    /// </summary>
    /// <remarks>
    /// Regras de Negócio:
    /// 1. Cada QR Code tem um código único gerado automaticamente
    /// 2. O QR Code pode ser de uso único (expira aps liberao) ou reutilizvel
    /// 3. QR Codes tm validade configurvel
    /// 4. O token de sessão identifica a sessão ativa do cliente
    /// 5. QR Codes vinculados a mesa so fixos; avulsos podem ser temporrios
    /// </remarks>
    public class QrCode
    {
        /// <summary>
        /// ID único do QR Code não banco de dados
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Código único do QR Code (GUID ou hash).
        /// Este  o valor codificado não QR Code físico/digital.
        /// </summary>
        public string CodigoUnico { get; set; } = Guid.NewGuid().ToString("N");

        /// <summary>
        /// Token de sessão ativa do cliente.
        /// Gerado quando o cliente escaneia o QR Code.
        /// NULL se não h sessão ativa.
        /// </summary>
        public string? TokenSessao { get; set; }

        /// <summary>
        /// Tipo de QR Code: FIXO (vinculado a mesa) ou AVULSO (temporrio)
        /// </summary>
        public TipoQrCode Tipo { get; set; } = TipoQrCode.Avulso;

        /// <summary>
        /// ID da mesa associada (quando Tipo = FIXO)
        /// </summary>
        public int? MesaId { get; set; }

        /// <summary>
        /// URL completa para acesso ao QR Code.
        /// Exemplo: "https://mhacesso.com.br/qr/abc123def456"
        /// </summary>
        public string? UrlAcesso { get; set; }

        /// <summary>
        /// Data/hora de criação do QR Code
        /// </summary>
        public DateTime CriadoEm { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Data/hora de expirao do QR Code.
        /// NULL = não expira.
        /// </summary>
        public DateTime? ExpiraEm { get; set; }

        /// <summary>
        /// Data/hora do último escaneamento
        /// </summary>
        public DateTime? UltimoEscaneamento { get; set; }

        /// <summary>
        /// Contador de quantas vezes o QR Code foi escaneado
        /// </summary>
        public int TotalEscaneamentos { get; set; } = 0;

        /// <summary>
        /// Indica se o QR Code está ativo e pode ser usado
        /// </summary>
        public bool Ativo { get; set; } = true;

        /// <summary>
        /// Indica se  de uso único (expira aps primeira utilizao)
        /// </summary>
        public bool UsoUnico { get; set; } = false;

        /// <summary>
        /// Descrio ou identificao do QR Code.
        /// Exemplo: "QR Mesa 5", "QR Evento Festa 01/02"
        /// </summary>
        public string? Descricao { get; set; }

        // ===== RELACIONAMENTOS =====

        /// <summary>
        /// ID da comanda associada (relacionamento 1:1)
        /// </summary>
        public int ComandaId { get; set; }

        /// <summary>
        /// Comanda associada a este QR Code
        /// </summary>
        public Comanda? Comanda { get; set; }

        /// <summary>
        /// Mesa associada (quando Tipo = FIXO)
        /// </summary>
        public Mesa? Mesa { get; set; }

        // ===== MTODOS DE DOMNIO =====

        /// <summary>
        /// Verifica se o QR Code est vlido (ativo e não expirado)
        /// </summary>
        public bool EstaValido()
        {
            if (!Ativo) return false;
            if (ExpiraEm.HasValue && DateTime.UtcNow > ExpiraEm.Value) return false;
            if (UsoUnico && TotalEscaneamentos > 0) return false;
            return true;
        }

        /// <summary>
        /// Registra um escaneamento do QR Code
        /// </summary>
        public void RegistrarEscaneamento()
        {
            UltimoEscaneamento = DateTime.UtcNow;
            TotalEscaneamentos++;
        }

        /// <summary>
        /// Gera uma nova sessão para o cliente
        /// </summary>
        public string GerarSessao()
        {
            TokenSessao = Guid.NewGuid().ToString("N");
            RegistrarEscaneamento();
            return TokenSessao;
        }

        /// <summary>
        /// Encerra a sessão ativa
        /// </summary>
        public void EncerrarSessao()
        {
            TokenSessao = null;
        }

        /// <summary>
        /// Invalida o QR Code (uso único foi consumido ou expirou)
        /// </summary>
        public void Invalidar()
        {
            Ativo = false;
        }

        /// <summary>
        /// Renova a validade do QR Code
        /// </summary>
        public void RenovarValidade(int diasValidade)
        {
            ExpiraEm = DateTime.UtcNow.AddDays(diasValidade);
            Ativo = true;
        }

        /// <summary>
        /// Gera a URL de acesso completa
        /// </summary>
        public string GerarUrlAcesso(string baseUrl)
        {
            UrlAcesso = $"{baseUrl.TrimEnd('/')}/qr/{CodigoUnico}";
            return UrlAcesso;
        }

        /// <summary>
        /// Gera um novo código único (para regenerar QR Code)
        /// </summary>
        public void RegenerarCodigo()
        {
            CodigoUnico = Guid.NewGuid().ToString("N");
            TotalEscaneamentos = 0;
            Ativo = true;
        }
    }

    /// <summary>
    /// Tipo de QR Code
    /// </summary>
    public enum TipoQrCode
    {
        /// <summary>
        /// QR Code fixo vinculado a uma mesa
        /// </summary>
        Fixo = 1,

        /// <summary>
        /// QR Code avulso/temporrio
        /// </summary>
        Avulso = 2
    }
}
