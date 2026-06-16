namespace EAPlus.Shared.Protocol.Payloads;

public class CadastrarEventoPayload
{
    public string Nome { get; set; } = string.Empty;
    public string Categoria { get; set; } = string.Empty;
    public int MaxVagas { get; set; }
    public DateTime DataRealizacao { get; set; }
}
