namespace EAPlus.Shared.Dtos;

public class RelatorioDto
{
    public int TotalEventos { get; set; }
    public int TotalInscricoes { get; set; }
    public int TotalNaFila { get; set; }
    public int InscricoesNoPeriodo { get; set; }
    public DateTime? DataInicio { get; set; }
    public DateTime? DataFim { get; set; }
    public List<EventoOcupacao> Eventos { get; set; } = new();
}

public class EventoOcupacao
{
    public string Nome { get; set; } = string.Empty;
    public string Categoria { get; set; } = string.Empty;
    public int Ocupadas { get; set; }
    public int Max { get; set; }
    public DateTime? DataRealizacao { get; set; }
}
