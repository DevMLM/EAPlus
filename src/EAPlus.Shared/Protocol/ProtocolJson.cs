using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace EAPlus.Shared.Protocol;

public static class ProtocolJson
{
    public static readonly JsonSerializerOptions Options = new()
    {
        // Enum como nome ("Inscrever") em vez de número.
        Converters = { new JsonStringEnumConverter() },
        // Não escapar acentos/aspas além do necessário (texto PT-BR limpo no fio).
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };
}
