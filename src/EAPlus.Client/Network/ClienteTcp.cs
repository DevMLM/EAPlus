using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using EAPlus.Shared.Protocol;

namespace EAPlus.Client.Network;

// Fala com o servidor: abre conexão, envia 1 requisição, lê 1 resposta, fecha.
public static class ClienteTcp
{
    public const string Host = "127.0.0.1"; // IP explícito evita atraso do ::1 (IPv6)
    public const int Porta = 5000;

    public static ResponseMessage Enviar(Command comando, object? payload = null)
    {
        try
        {
            using var cliente = new TcpClient();
            cliente.Connect(Host, Porta);
            using var stream = cliente.GetStream();
            using var writer = new StreamWriter(stream, Encoding.UTF8) { AutoFlush = true };
            using var reader = new StreamReader(stream, Encoding.UTF8);

            var req = new RequestMessage
            {
                Command = comando,
                Payload = payload is null ? "" : JsonSerializer.Serialize(payload, ProtocolJson.Options)
            };
            writer.WriteLine(JsonSerializer.Serialize(req, ProtocolJson.Options));

            string? linha = reader.ReadLine();
            if (linha is null)
                return new ResponseMessage { Status = ResponseStatus.Erro, Message = "Sem resposta do servidor." };

            return JsonSerializer.Deserialize<ResponseMessage>(linha, ProtocolJson.Options)!;
        }
        catch (SocketException)
        {
            return new ResponseMessage
            {
                Status = ResponseStatus.Erro,
                Message = "Nao foi possivel conectar ao servidor. Ele esta rodando na porta 5000?"
            };
        }
    }

    // Desserializa o campo Data (JSON em string) no tipo desejado.
    public static T? LerDados<T>(ResponseMessage resp) =>
        string.IsNullOrEmpty(resp.Data) ? default : JsonSerializer.Deserialize<T>(resp.Data, ProtocolJson.Options);
}
