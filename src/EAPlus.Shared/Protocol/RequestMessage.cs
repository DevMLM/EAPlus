namespace EAPlus.Shared.Protocol;

public class RequestMessage
{
    public Command Command { get; set; }
    public string Payload { get; set; } = string.Empty;
}
