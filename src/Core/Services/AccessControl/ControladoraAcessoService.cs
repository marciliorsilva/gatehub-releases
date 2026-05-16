using System.Data.SqlClient;
using comandasXml.Models;
using comandasXml.Services.Base;

namespace comandasXml.Services.AccessControl
{
    public class ControladoraAcessoService : BaseService
    {
        public async Task<List<ControladoraAcesso>> GetAllAsync()
        {
            var list = new List<ControladoraAcesso>();
            using var connection = await CreateConnectionAsync();
            const string sql = @"
                SELECT id, descricao, ip, porta_udp, porta_tcp1, porta_tcp2,
                       leitora, tipo_acesso, relay_acesso, relay_retroacesso,
                       tempo_relay_segundos, ativo, criado_em, atualizado_em
                FROM controladora_acesso
                WHERE ativo = 1
                ORDER BY criado_em ASC";
            using var cmd = new SqlCommand(sql, connection);
            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
                list.Add(MapFromReader(reader));
            return list;
        }

        public async Task<ControladoraAcesso?> GetByIdAsync(string id)
        {
            using var connection = await CreateConnectionAsync();
            const string sql = @"
                SELECT id, descricao, ip, porta_udp, porta_tcp1, porta_tcp2,
                       leitora, tipo_acesso, relay_acesso, relay_retroacesso,
                       tempo_relay_segundos, ativo, criado_em, atualizado_em
                FROM controladora_acesso
                WHERE id = @id";
            using var cmd = new SqlCommand(sql, connection);
            cmd.Parameters.AddWithValue("@id", id);
            using var reader = await cmd.ExecuteReaderAsync();
            if (await reader.ReadAsync())
                return MapFromReader(reader);
            return null;
        }

        public async Task<ControladoraAcesso> CreateAsync(ControladoraAcesso c)
        {
            if (string.IsNullOrWhiteSpace(c.Descricao))
                throw new ArgumentException("Descrição é obrigatória.");
            if (string.IsNullOrWhiteSpace(c.Ip))
                throw new ArgumentException("IP é obrigatório.");
            if (string.IsNullOrWhiteSpace(c.Id))
                c.Id = Guid.NewGuid().ToString("N")[..8];

            if (await IsIpInUseAsync(c.Ip))
                throw new InvalidOperationException($"O IP {c.Ip} já está associado a outra controladora.");

            const string sql = @"
                INSERT INTO controladora_acesso
                    (id, descricao, ip, porta_udp, porta_tcp1, porta_tcp2,
                     leitora, tipo_acesso, relay_acesso, relay_retroacesso,
                     tempo_relay_segundos, ativo, criado_em)
                VALUES
                    (@id, @descricao, @ip, @portaUdp, @portaTcp1, @portaTcp2,
                     @leitora, @tipoAcesso, @relayAcesso, @relayRetroAcesso,
                     @tempoRelay, 1, GETDATE())";

            await ExecuteNonQueryAsync(sql,
                new SqlParameter("@id", c.Id),
                new SqlParameter("@descricao", c.Descricao),
                new SqlParameter("@ip", c.Ip),
                new SqlParameter("@portaUdp", c.PortaUdp),
                new SqlParameter("@portaTcp1", c.PortaTcp1),
                new SqlParameter("@portaTcp2", c.PortaTcp2),
                new SqlParameter("@leitora", c.Leitora),
                new SqlParameter("@tipoAcesso", c.TipoAcesso),
                new SqlParameter("@relayAcesso", c.RelayAcesso),
                new SqlParameter("@relayRetroAcesso", c.RelayRetroAcesso),
                new SqlParameter("@tempoRelay", c.TempoRelaySegundos));

            LogSuccess($"Controladora '{c.Descricao}' criada com ID {c.Id}");
            return c;
        }

        public async Task<bool> UpdateAsync(ControladoraAcesso c)
        {
            if (string.IsNullOrWhiteSpace(c.Id)) return false;

            if (await IsIpInUseAsync(c.Ip, excludeId: c.Id))
                throw new InvalidOperationException($"O IP {c.Ip} já está associado a outra controladora.");

            const string sql = @"
                UPDATE controladora_acesso SET
                    descricao = @descricao, ip = @ip,
                    porta_udp = @portaUdp, porta_tcp1 = @portaTcp1, porta_tcp2 = @portaTcp2,
                    leitora = @leitora, tipo_acesso = @tipoAcesso,
                    relay_acesso = @relayAcesso, relay_retroacesso = @relayRetroAcesso,
                    tempo_relay_segundos = @tempoRelay, atualizado_em = GETDATE()
                WHERE id = @id";

            var rows = await ExecuteNonQueryAsync(sql,
                new SqlParameter("@id", c.Id),
                new SqlParameter("@descricao", c.Descricao),
                new SqlParameter("@ip", c.Ip),
                new SqlParameter("@portaUdp", c.PortaUdp),
                new SqlParameter("@portaTcp1", c.PortaTcp1),
                new SqlParameter("@portaTcp2", c.PortaTcp2),
                new SqlParameter("@leitora", c.Leitora),
                new SqlParameter("@tipoAcesso", c.TipoAcesso),
                new SqlParameter("@relayAcesso", c.RelayAcesso),
                new SqlParameter("@relayRetroAcesso", c.RelayRetroAcesso),
                new SqlParameter("@tempoRelay", c.TempoRelaySegundos));

            return rows > 0;
        }

        public async Task<bool> DeleteAsync(string id)
        {
            const string sql = "UPDATE controladora_acesso SET ativo = 0, atualizado_em = GETDATE() WHERE id = @id";
            var rows = await ExecuteNonQueryAsync(sql, new SqlParameter("@id", id));
            return rows > 0;
        }

        private async Task<bool> IsIpInUseAsync(string ip, string? excludeId = null)
        {
            using var connection = await CreateConnectionAsync();
            const string sql = @"
                SELECT COUNT(1) FROM controladora_acesso
                WHERE ip = @ip AND ativo = 1 AND (@excludeId IS NULL OR id != @excludeId)";
            using var cmd = new SqlCommand(sql, connection);
            cmd.Parameters.AddWithValue("@ip", ip);
            cmd.Parameters.AddWithValue("@excludeId", (object?)excludeId ?? DBNull.Value);
            var count = Convert.ToInt32(await cmd.ExecuteScalarAsync());
            return count > 0;
        }

        private static ControladoraAcesso MapFromReader(SqlDataReader r) => new()
        {
            Id                 = r.GetString(0),
            Descricao          = r.GetString(1),
            Ip                 = r.GetString(2),
            PortaUdp           = r.GetInt32(3),
            PortaTcp1          = r.GetInt32(4),
            PortaTcp2          = r.GetInt32(5),
            Leitora            = r.GetString(6),
            TipoAcesso         = r.GetString(7),
            RelayAcesso        = r.GetString(8),
            RelayRetroAcesso   = r.GetString(9),
            TempoRelaySegundos = r.GetInt32(10),
            Ativo              = r.GetBoolean(11),
            CriadoEm          = r.GetDateTime(12),
            AtualizadoEm      = r.IsDBNull(13) ? null : r.GetDateTime(13),
        };
    }
}
