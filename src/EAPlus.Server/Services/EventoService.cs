using EAPlus.Server.Data;
using EAPlus.Shared;

namespace EAPlus.Server.Services;

public static class EventoService
{
    public static List<Evento> Listar()
    {
        var lista = new List<Evento>();
        using var conn = Db.Abrir();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT Id, Nome, Categoria, MaxVagas, VagasOcupadas, DataRealizacao FROM Eventos ORDER BY DataRealizacao, Nome;";
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            lista.Add(new Evento
            {
                Id = r.GetInt32(0),
                Nome = r.GetString(1),
                Categoria = r.GetString(2),
                MaxVagas = r.GetInt32(3),
                VagasOcupadas = r.GetInt32(4),
                DataRealizacao = r.IsDBNull(5) ? null : DateTime.Parse(r.GetString(5))
            });
        }
        return lista;
    }

    public static Evento? Buscar(string nome)
    {
        using var conn = Db.Abrir();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT Id, Nome, Categoria, MaxVagas, VagasOcupadas, DataRealizacao FROM Eventos WHERE Nome = $n LIMIT 1;";
        cmd.Parameters.AddWithValue("$n", nome);
        using var r = cmd.ExecuteReader();
        if (r.Read())
        {
            return new Evento
            {
                Id = r.GetInt32(0),
                Nome = r.GetString(1),
                Categoria = r.GetString(2),
                MaxVagas = r.GetInt32(3),
                VagasOcupadas = r.GetInt32(4),
                DataRealizacao = r.IsDBNull(5) ? null : DateTime.Parse(r.GetString(5))
            };
        }
        return null;
    }

    public static (bool ok, string msg) Remover(string nome)
    {
        using var conn = Db.Abrir();
        using var tx = conn.BeginTransaction();
        try
        {
            int id;
            using (var cmd = conn.CreateCommand())
            {
                cmd.Transaction = tx;
                cmd.CommandText = "SELECT Id FROM Eventos WHERE Nome = $n LIMIT 1;";
                cmd.Parameters.AddWithValue("$n", nome);
                var res = cmd.ExecuteScalar();
                if (res is null) { tx.Rollback(); return (false, "Evento não encontrado."); }
                id = Convert.ToInt32(res);
            }

            foreach (var tabela in new[] { "FilaEspera", "Inscricoes" })
            {
                using var cmd = conn.CreateCommand();
                cmd.Transaction = tx;
                cmd.CommandText = $"DELETE FROM {tabela} WHERE EventoId = $id;";
                cmd.Parameters.AddWithValue("$id", id);
                cmd.ExecuteNonQuery();
            }

            using (var cmd = conn.CreateCommand())
            {
                cmd.Transaction = tx;
                cmd.CommandText = "DELETE FROM Eventos WHERE Id = $id;";
                cmd.Parameters.AddWithValue("$id", id);
                cmd.ExecuteNonQuery();
            }

            tx.Commit();
            using var connHist = Db.Abrir();
            HistoricoService.Registrar(connHist, "REMOCAO_EVENTO", nome, "-");
            return (true, $"Evento '{nome}' removido com sucesso.");
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    public static Evento Cadastrar(string nome, string categoria, int maxVagas, DateTime dataRealizacao)
    {
        using var conn = Db.Abrir();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"INSERT INTO Eventos (Nome, Categoria, MaxVagas, VagasOcupadas, CriadoEm, DataRealizacao)
                            VALUES ($n, $c, $m, 0, $d, $dr);
                            SELECT last_insert_rowid();";
        cmd.Parameters.AddWithValue("$n", nome);
        cmd.Parameters.AddWithValue("$c", categoria);
        cmd.Parameters.AddWithValue("$m", maxVagas);
        cmd.Parameters.AddWithValue("$d", DateTime.Now.ToString("o"));
        cmd.Parameters.AddWithValue("$dr", dataRealizacao.ToString("o"));
        var id = Convert.ToInt32(cmd.ExecuteScalar());
        return new Evento { Id = id, Nome = nome, Categoria = categoria, MaxVagas = maxVagas, VagasOcupadas = 0, DataRealizacao = dataRealizacao };
    }
}
