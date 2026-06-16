using EAPlus.Server.Data;
using EAPlus.Shared.Dtos;
using Microsoft.Data.Sqlite;

namespace EAPlus.Server.Services;

public static class InscricaoService
{
    // Serializa as operações que mexem em vagas/fila, evitando corrida entre threads.
    private static readonly object _gate = new();

    public static (bool ok, string msg) Inscrever(string email, string nomeEvento)
    {
        lock (_gate)
        {
            using var conn = Db.Abrir();

            var (eventoId, max, ocup) = BuscarEvento(conn, nomeEvento);
            if (eventoId == 0) return (false, "Evento nao encontrado.");

            int partId = ObterOuCriarParticipante(conn, email);

            if (Conta(conn, "Inscricoes", eventoId, partId) > 0)
                return (false, "Voce ja esta inscrito neste evento.");
            if (Conta(conn, "FilaEspera", eventoId, partId) > 0)
                return (false, "Voce ja esta na fila de espera deste evento.");

            if (ocup < max)
            {
                Inserir(conn, "Inscricoes", eventoId, partId);
                AtualizarVagas(conn, eventoId, +1);
                HistoricoService.Registrar(conn, "INSCRICAO", nomeEvento, email);
                return (true, "Inscricao confirmada!");
            }

            // Evento lotado -> fila de espera (FIFO)
            Inserir(conn, "FilaEspera", eventoId, partId);
            HistoricoService.Registrar(conn, "FILA", nomeEvento, email);
            int posicao = Conta(conn, "FilaEspera", eventoId, null);
            return (true, $"Evento lotado. Voce entrou na fila de espera (posicao {posicao}).");
        }
    }

    public static (bool ok, string msg) Remover(string email, string nomeEvento)
    {
        lock (_gate)
        {
            using var conn = Db.Abrir();

            var (eventoId, _, _) = BuscarEvento(conn, nomeEvento);
            if (eventoId == 0) return (false, "Evento nao encontrado.");

            int partId = BuscarParticipante(conn, email);
            if (partId == 0) return (false, "Participante nao encontrado.");

            if (Conta(conn, "Inscricoes", eventoId, partId) > 0)
            {
                Remover(conn, "Inscricoes", eventoId, partId);
                AtualizarVagas(conn, eventoId, -1);
                HistoricoService.Registrar(conn, "REMOCAO", nomeEvento, email);

                string? promovido = PromoverDaFila(conn, eventoId, nomeEvento);
                return promovido != null
                    ? (true, $"Inscricao removida. {promovido} foi promovido da fila de espera.")
                    : (true, "Inscricao removida. Vaga liberada.");
            }

            if (Conta(conn, "FilaEspera", eventoId, partId) > 0)
            {
                Remover(conn, "FilaEspera", eventoId, partId);
                return (true, "Voce saiu da fila de espera.");
            }

            return (false, "Voce nao esta inscrito nem na fila deste evento.");
        }
    }

    public static List<InscricaoView> ListarTodas() => ListarInscricoes(null);
    public static List<InscricaoView> ListarPorEmail(string email) => ListarInscricoes(email);

    private static List<InscricaoView> ListarInscricoes(string? email)
    {
        var lista = new List<InscricaoView>();
        using var conn = Db.Abrir();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"SELECT e.Nome, e.Categoria, p.Nome, p.Email
                            FROM Inscricoes i
                            JOIN Eventos e       ON e.Id = i.EventoId
                            JOIN Participantes p ON p.Id = i.ParticipanteId"
                          + (email != null ? " WHERE p.Email = $e" : "")
                          + " ORDER BY e.Nome;";
        if (email != null) cmd.Parameters.AddWithValue("$e", email);
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            lista.Add(new InscricaoView
            {
                EventoNome = r.GetString(0),
                Categoria = r.GetString(1),
                ParticipanteNome = r.GetString(2),
                Email = r.GetString(3)
            });
        }
        return lista;
    }

    public static List<FilaView> ListarFilaPorEmail(string email)
    {
        var lista = new List<FilaView>();
        using var conn = Db.Abrir();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"SELECT e.Nome, p.Nome, p.Email, f.CriadoEm
                            FROM FilaEspera f
                            JOIN Eventos e       ON e.Id = f.EventoId
                            JOIN Participantes p ON p.Id = f.ParticipanteId
                            WHERE p.Email = $e
                            ORDER BY e.Nome, f.CriadoEm;";
        cmd.Parameters.AddWithValue("$e", email);
        using var r = cmd.ExecuteReader();
        int pos = 1;
        while (r.Read())
        {
            lista.Add(new FilaView
            {
                Posicao = pos++,
                EventoNome = r.GetString(0),
                ParticipanteNome = r.GetString(1),
                Email = r.GetString(2)
            });
        }
        return lista;
    }

    public static List<FilaView> ListarFila()
    {
        var lista = new List<FilaView>();
        using var conn = Db.Abrir();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"SELECT e.Nome, p.Nome, p.Email
                            FROM FilaEspera f
                            JOIN Eventos e       ON e.Id = f.EventoId
                            JOIN Participantes p ON p.Id = f.ParticipanteId
                            ORDER BY e.Nome, f.CriadoEm;";
        using var r = cmd.ExecuteReader();
        var posPorEvento = new Dictionary<string, int>();
        while (r.Read())
        {
            var ev = r.GetString(0);
            posPorEvento[ev] = posPorEvento.GetValueOrDefault(ev) + 1;
            lista.Add(new FilaView
            {
                Posicao = posPorEvento[ev],
                EventoNome = ev,
                ParticipanteNome = r.GetString(1),
                Email = r.GetString(2)
            });
        }
        return lista;
    }

    // ---------------- helpers de baixo nível ----------------

    // Promove o 1º da fila para inscrito; retorna o e-mail promovido ou null.
    private static string? PromoverDaFila(SqliteConnection conn, int eventoId, string nomeEvento)
    {
        int partId;
        string email;
        using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = @"SELECT f.ParticipanteId, p.Email
                                FROM FilaEspera f JOIN Participantes p ON p.Id = f.ParticipanteId
                                WHERE f.EventoId = $e ORDER BY f.CriadoEm ASC LIMIT 1;";
            cmd.Parameters.AddWithValue("$e", eventoId);
            using var r = cmd.ExecuteReader();
            if (!r.Read()) return null;
            partId = r.GetInt32(0);
            email = r.GetString(1);
        }
        Remover(conn, "FilaEspera", eventoId, partId);
        Inserir(conn, "Inscricoes", eventoId, partId);
        AtualizarVagas(conn, eventoId, +1);
        HistoricoService.Registrar(conn, "PROMOCAO", nomeEvento, email);
        return email;
    }

    private static (int id, int max, int ocup) BuscarEvento(SqliteConnection conn, string nome)
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT Id, MaxVagas, VagasOcupadas FROM Eventos WHERE Nome = $n LIMIT 1;";
        cmd.Parameters.AddWithValue("$n", nome);
        using var r = cmd.ExecuteReader();
        if (r.Read()) return (r.GetInt32(0), r.GetInt32(1), r.GetInt32(2));
        return (0, 0, 0);
    }

    private static int BuscarParticipante(SqliteConnection conn, string email)
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT Id FROM Participantes WHERE Email = $e LIMIT 1;";
        cmd.Parameters.AddWithValue("$e", email);
        var res = cmd.ExecuteScalar();
        return res is null ? 0 : Convert.ToInt32(res);
    }

    private static int ObterOuCriarParticipante(SqliteConnection conn, string email)
    {
        int id = BuscarParticipante(conn, email);
        if (id != 0) return id;

        var nome = email.Contains('@') ? email[..email.IndexOf('@')] : email;
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "INSERT INTO Participantes (Nome, Email) VALUES ($n, $e); SELECT last_insert_rowid();";
        cmd.Parameters.AddWithValue("$n", nome);
        cmd.Parameters.AddWithValue("$e", email);
        return Convert.ToInt32(cmd.ExecuteScalar());
    }

    private static int Conta(SqliteConnection conn, string tabela, int eventoId, int? partId)
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = $"SELECT COUNT(*) FROM {tabela} WHERE EventoId = $e"
                          + (partId.HasValue ? " AND ParticipanteId = $p" : "") + ";";
        cmd.Parameters.AddWithValue("$e", eventoId);
        if (partId.HasValue) cmd.Parameters.AddWithValue("$p", partId.Value);
        return Convert.ToInt32(cmd.ExecuteScalar());
    }

    private static void Inserir(SqliteConnection conn, string tabela, int eventoId, int partId)
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = $"INSERT INTO {tabela} (EventoId, ParticipanteId, CriadoEm) VALUES ($e, $p, $d);";
        cmd.Parameters.AddWithValue("$e", eventoId);
        cmd.Parameters.AddWithValue("$p", partId);
        cmd.Parameters.AddWithValue("$d", DateTime.Now.ToString("o"));
        cmd.ExecuteNonQuery();
    }

    private static void Remover(SqliteConnection conn, string tabela, int eventoId, int partId)
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = $"DELETE FROM {tabela} WHERE EventoId = $e AND ParticipanteId = $p;";
        cmd.Parameters.AddWithValue("$e", eventoId);
        cmd.Parameters.AddWithValue("$p", partId);
        cmd.ExecuteNonQuery();
    }

    private static void AtualizarVagas(SqliteConnection conn, int eventoId, int delta)
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "UPDATE Eventos SET VagasOcupadas = VagasOcupadas + $d WHERE Id = $e;";
        cmd.Parameters.AddWithValue("$d", delta);
        cmd.Parameters.AddWithValue("$e", eventoId);
        cmd.ExecuteNonQuery();
    }
}
