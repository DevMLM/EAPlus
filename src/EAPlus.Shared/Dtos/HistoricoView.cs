namespace EAPlus.Shared.Dtos;

public class HistoricoView
{
    public string Acao { get; set; } = string.Empty;
    public string EventoNome { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public DateTime Quando { get; set; }
}
