namespace comandasXml.Models
{
    public class ControladoraAcesso
    {
        public string Id { get; set; } = string.Empty;
        public string Descricao { get; set; } = string.Empty;
        public string Ip { get; set; } = string.Empty;
        public int PortaUdp { get; set; } = 2000;
        public int PortaTcp1 { get; set; } = 2000;
        public int PortaTcp2 { get; set; } = 2001;
        public string Leitora { get; set; } = "LEITOR_CARTAO";
        public string TipoAcesso { get; set; } = "ENTRADA";
        public string RelayAcesso { get; set; } = string.Empty;
        public string RelayRetroAcesso { get; set; } = string.Empty;
        public int TempoRelaySegundos { get; set; } = 3;
        public bool Ativo { get; set; } = true;
        public DateTime CriadoEm { get; set; }
        public DateTime? AtualizadoEm { get; set; }
    }
}
