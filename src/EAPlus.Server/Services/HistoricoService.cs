using EAPlus.Server.Data;
using EAPlus.Shared.Dtos;
using Microsoft.Data.Sqlite;

namespace EAPlus.Server.Services;

public static class HistoricoService
{
    // Grava usando a conexão já aberta da operação em andamento.
    public static void Registrar(SqliteConnection conn, string acao, string eventoNome, string email)
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "INSERT INTO Historico (Acao, EventoNome, Email, Quando) VALUES ($a, $ev, $em, $q);";
        cmd.Parameters.AddWithValue("$a", acao);
        cmd.Parameters.AddWithValue("$ev", eventoNome);
        cmd.Parameters.AddWithValue("$em", email);
        cmd.Parameters.AddWithValue("$q", DateTime.Now.ToString("o"));
        cmd.ExecuteNonQuery();
    }

    // ORDER BY Id DESC = pilha (último a entrar, primeiro a sair).
    public static List<HistoricoView> Listar()
    {
        var lista = new List<HistoricoView>();
        using var conn = Db.Abrir();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT Acao, EventoNome, Email, Quando FROM Historico ORDER BY Id DESC;";
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            lista.Add(new HistoricoView
            {
                Acao = r.GetString(0),
                EventoNome = r.IsDBNull(1) ? "" : r.GetString(1),
                Email = r.IsDBNull(2) ? "" : r.GetString(2),
                Quando = DateTime.Parse(r.GetString(3))
            });
        }
        return lista;
    }
}
