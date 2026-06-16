namespace EAPlus.Shared.Protocol.Payloads;

public enum TipoRelatorio
{
    DataCriacaoEvento,
    DataRealizacaoEvento,
    QuantidadePorEvento
}

public class RelatorioPayload
{
    public TipoRelatorio Tipo { get; set; } = TipoRelatorio.DataRealizacaoEvento;
    public DateTime? DataInicio { get; set; }
    public DateTime? DataFim { get; set; }
}
