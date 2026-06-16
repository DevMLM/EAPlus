using EAPlus.Server.Data;
using EAPlus.Shared.Dtos;
using EAPlus.Shared.Protocol.Payloads;
using Microsoft.Data.Sqlite;

namespace EAPlus.Server.Services;

public static class RelatorioService
{
    public static RelatorioDto Gerar(TipoRelatorio tipo, DateTime? de, DateTime? ate)
    {
        using var conn = Db.Abrir();
        var dto = new RelatorioDto { DataInicio = de, DataFim = ate };

        dto.TotalEventos    = EscalarInt(conn, "SELECT COUNT(*) FROM Eventos;");
        dto.TotalInscricoes = EscalarInt(conn, "SELECT COUNT(*) FROM Inscricoes;");
        dto.TotalNaFila     = EscalarInt(conn, "SELECT COUNT(*) FROM FilaEspera;");

        // Coluna e join usados para filtrar, dependendo do tipo escolhido
        string colFiltro = tipo switch
        {
            TipoRelatorio.DataCriacaoEvento    => "e.CriadoEm",
            TipoRelatorio.DataRealizacaoEvento => "e.DataRealizacao",
            _                                  => null!   // QuantidadePorEvento: sem filtro de data
        };

        // Inscrições no período (só quando há filtro de data)
        using (var cmd = conn.CreateCommand())
        {
            if (colFiltro != null)
            {
                cmd.CommandText = $@"SELECT COUNT(*) FROM Inscricoes i
                    JOIN Eventos e ON e.Id = i.EventoId WHERE 1=1"
                    + (de  != null ? $" AND {colFiltro} >= $de"  : "")
                    + (ate != null ? $" AND {colFiltro} <= $ate" : "") + ";";
                if (de  != null) cmd.Parameters.AddWithValue("$de",  de.Value.ToString("o"));
                if (ate != null) cmd.Parameters.AddWithValue("$ate", ate.Value.ToString("o"));
            }
            else
            {
                cmd.CommandText = "SELECT COUNT(*) FROM Inscricoes;";
            }
            dto.InscricoesNoPeriodo = Convert.ToInt32(cmd.ExecuteScalar());
        }

        // Lista de eventos (filtrada ou completa)
        using (var cmd = conn.CreateCommand())
        {
            string where = colFiltro != null
                ? $"WHERE 1=1"
                  + (de  != null ? $" AND {colFiltro} >= $de"  : "")
                  + (ate != null ? $" AND {colFiltro} <= $ate" : "")
                : "";
            string order = tipo == TipoRelatorio.DataRealizacaoEvento
                ? "ORDER BY DataRealizacao, Nome"
                : tipo == TipoRelatorio.DataCriacaoEvento
                    ? "ORDER BY CriadoEm, Nome"
                    : "ORDER BY Nome";

            cmd.CommandText = $"SELECT Nome, Categoria, VagasOcupadas, MaxVagas, DataRealizacao FROM Eventos {where} {order};";
            if (colFiltro != null)
            {
                if (de  != null) cmd.Parameters.AddWithValue("$de",  de.Value.ToString("o"));
                if (ate != null) cmd.Parameters.AddWithValue("$ate", ate.Value.ToString("o"));
            }
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                dto.Eventos.Add(new EventoOcupacao
                {
                    Nome           = r.GetString(0),
                    Categoria      = r.GetString(1),
                    Ocupadas       = r.GetInt32(2),
                    Max            = r.GetInt32(3),
                    DataRealizacao = r.IsDBNull(4) ? null : DateTime.Parse(r.GetString(4))
                });
            }
        }
        return dto;
    }

    private static int EscalarInt(SqliteConnection conn, string sql)
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        return Convert.ToInt32(cmd.ExecuteScalar());
    }
}
