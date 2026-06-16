namespace EAPlus.Shared.Protocol.Payloads;

// Usado por comandos que só precisam identificar o usuário pelo e-mail
// (ex.: MinhasInscricoes).
public class EmailPayload
{
    public string Email { get; set; } = string.Empty;
}
