using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using EAPlus.Server.Data;
using EAPlus.Server.Network;
using EAPlus.Shared.Protocol;

const int porta = 5000;

Db.Inicializar();
Console.WriteLine("[Servidor] Banco SQLite pronto.");

var listener = new TcpListener(IPAddress.Loopback, porta);
listener.Start();
Console.WriteLine($"[Servidor] Escutando em 127.0.0.1:{porta} ...");

while (true)
{
    TcpClient cliente = listener.AcceptTcpClient();
    // Cada cliente é atendido em sua própria thread -> múltiplas conexões simultâneas.
    new Thread(() => AtenderCliente(cliente)).Start();
}

void AtenderCliente(TcpClient cliente)
{
    var endpoint = cliente.Client.RemoteEndPoint;
    try
    {
        using NetworkStream stream = cliente.GetStream();
        using var reader = new StreamReader(stream, Encoding.UTF8);
        using var writer = new StreamWriter(stream, Encoding.UTF8) { AutoFlush = true };

        // 1 linha = 1 mensagem (JSON terminado em \n)
        string? linha = reader.ReadLine();
        if (linha is null) return;

        RequestMessage? req = JsonSerializer.Deserialize<RequestMessage>(linha, ProtocolJson.Options);
        if (req is null) return;

        Console.WriteLine($"[Thread {Environment.CurrentManagedThreadId}] {endpoint} -> {req.Command}");

        ResponseMessage resp = RequestRouter.Route(req);
        writer.WriteLine(JsonSerializer.Serialize(resp, ProtocolJson.Options));
    }
    catch (Exception ex)
    {
        Console.WriteLine($"[Erro] {endpoint}: {ex.Message}");
    }
    finally
    {
        cliente.Close();
    }
}
