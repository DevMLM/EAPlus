namespace EAPlus.Shared.Protocol;

public class ResponseMessage
{
    public ResponseStatus Status { get; set; }
    public string Message { get; set; } = string.Empty;
    public string Data { get; set; } = string.Empty;
}
