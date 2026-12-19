using System.Text.Json;
using System.Text.Json.Serialization;

namespace SevenMPay.Api.Servicos;

// Padrão de JSON da API: nomes em snake_case (cliente_id, taxa_efetiva, criado_em).
public static class JsonOpcoes
{
    public static readonly JsonSerializerOptions Padrao = Criar();

    public static void Configurar(JsonSerializerOptions o)
    {
        o.PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower;
        o.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
    }

    private static JsonSerializerOptions Criar()
    {
        var o = new JsonSerializerOptions();
        Configurar(o);
        return o;
    }
}
