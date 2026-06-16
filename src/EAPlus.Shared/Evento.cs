namespace EAPlus.Shared;

public class Evento
{
    public int Id { get; set; }
    public string Nome { get; set; } = string.Empty;
    public string Categoria { get; set; } = string.Empty;
    public int MaxVagas { get; set; }
    public int VagasOcupadas { get; set; }
    public DateTime? DataRealizacao { get; set; }

    public int VagasDisponiveis => MaxVagas - VagasOcupadas;
}
