namespace EAPlus.Shared.Dtos;

// Inscrição "achatada" para exibição: já traz os nomes (vindos de JOIN),
// em vez de só os IDs como a entidade Inscricao.
public class InscricaoView
{
    public string EventoNome { get; set; } = string.Empty;
    public string Categoria { get; set; } = string.Empty;
    public string ParticipanteNome { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
}
