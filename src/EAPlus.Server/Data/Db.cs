using Microsoft.Data.Sqlite;

namespace EAPlus.Server.Data;

// Ponto único de acesso ao banco: caminho, abertura de conexão e criação do schema.
public static class Db
{
    private static readonly string DbPath =
        Path.Combine(AppContext.BaseDirectory, "eaplus.db");

    public static string ConnectionString => $"Data Source={DbPath}";

    // Abre uma conexão nova por operação (o provider faz pooling por baixo).
    public static SqliteConnection Abrir()
    {
        var conn = new SqliteConnection(ConnectionString);
        conn.Open();
        return conn;
    }

    // Cria as tabelas (se não existirem), liga o WAL e popula dados iniciais.
    public static void Inicializar()
    {
        using var conn = Abrir();

        using (var pragma = conn.CreateCommand())
        {
            // WAL: leituras concorrem com escrita (importante no servidor multithread).
            pragma.CommandText = "PRAGMA journal_mode=WAL;";
            pragma.ExecuteNonQuery();
        }

        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            CREATE TABLE IF NOT EXISTS Participantes (
                Id    INTEGER PRIMARY KEY AUTOINCREMENT,
                Nome  TEXT NOT NULL,
                Email TEXT NOT NULL UNIQUE          -- substitui a tabela hash do projeto em C
            );
            CREATE TABLE IF NOT EXISTS Eventos (
                Id              INTEGER PRIMARY KEY AUTOINCREMENT,
                Nome            TEXT NOT NULL,
                Categoria       TEXT NOT NULL,
                MaxVagas        INTEGER NOT NULL,
                VagasOcupadas   INTEGER NOT NULL DEFAULT 0,
                CriadoEm        TEXT NOT NULL,
                DataRealizacao  TEXT
            );
            CREATE TABLE IF NOT EXISTS Inscricoes (
                Id             INTEGER PRIMARY KEY AUTOINCREMENT,
                EventoId       INTEGER NOT NULL,
                ParticipanteId INTEGER NOT NULL,
                CriadoEm       TEXT NOT NULL,
                UNIQUE(EventoId, ParticipanteId),  -- impede inscrição duplicada
                FOREIGN KEY(EventoId)       REFERENCES Eventos(Id),
                FOREIGN KEY(ParticipanteId) REFERENCES Participantes(Id)
            );
            CREATE TABLE IF NOT EXISTS FilaEspera (
                Id             INTEGER PRIMARY KEY AUTOINCREMENT,
                EventoId       INTEGER NOT NULL,
                ParticipanteId INTEGER NOT NULL,
                CriadoEm       TEXT NOT NULL,       -- ordena a fila (FIFO)
                FOREIGN KEY(EventoId)       REFERENCES Eventos(Id),
                FOREIGN KEY(ParticipanteId) REFERENCES Participantes(Id)
            );
            CREATE TABLE IF NOT EXISTS Historico (
                Id         INTEGER PRIMARY KEY AUTOINCREMENT,
                Acao       TEXT NOT NULL,
                EventoNome TEXT,
                Email      TEXT,
                Quando     TEXT NOT NULL            -- ORDER BY Id DESC = pilha (LIFO)
            );";
        cmd.ExecuteNonQuery();

        Migrar(conn);
        Seed(conn);
    }

    private static void Migrar(SqliteConnection conn)
    {
        using var chk = conn.CreateCommand();
        chk.CommandText = "SELECT COUNT(*) FROM pragma_table_info('Eventos') WHERE name='DataRealizacao';";
        if (Convert.ToInt32(chk.ExecuteScalar()) > 0) return;

        using var alter = conn.CreateCommand();
        alter.CommandText = "ALTER TABLE Eventos ADD COLUMN DataRealizacao TEXT;";
        alter.ExecuteNonQuery();
    }

    private static void Seed(SqliteConnection conn)
    {
        using var count = conn.CreateCommand();
        count.CommandText = "SELECT COUNT(*) FROM Eventos;";
        if (Convert.ToInt64(count.ExecuteScalar()) > 0) return; // já tem dados

        using var ins = conn.CreateCommand();
        ins.CommandText = @"
            INSERT INTO Eventos (Nome, Categoria, MaxVagas, VagasOcupadas, CriadoEm, DataRealizacao) VALUES
            ('Palestra de IA',             'Tecnologia', 3, 0, $d, '2026-07-10T00:00:00'),
            ('Workshop de Vue',            'Frontend',   2, 0, $d, '2026-07-15T00:00:00'),
            ('Roda de Conversa: Carreira', 'Carreira',   4, 0, $d, '2026-07-20T00:00:00');";
        ins.Parameters.AddWithValue("$d", DateTime.Now.ToString("o"));
        ins.ExecuteNonQuery();
    }
}
