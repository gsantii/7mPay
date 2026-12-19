using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using SevenMPay.Api.Dominio;

namespace SevenMPay.Api.Servicos;

// Envia um aviso (POST) para a URL cadastrada pelo lojista sempre que o status muda.
// O corpo é assinado com HMAC-SHA256 para o lojista conferir que o aviso é mesmo nosso.
public class WebhookServico
{
    private readonly IHttpClientFactory _http;
    private readonly IConfiguration _config;
    private readonly ILogger<WebhookServico> _log;

    public WebhookServico(IHttpClientFactory http, IConfiguration config, ILogger<WebhookServico> log)
    {
        _http = http;
        _config = config;
        _log = log;
    }

    public static string Assinar(string corpo, string segredo)
    {
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(segredo));
        return Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(corpo))).ToLowerInvariant();
    }

    public void Disparar(string evento, Cobranca c)
    {
        var url = _config["Webhook:Url"];
        if (string.IsNullOrWhiteSpace(url)) return;            // lojista sem webhook cadastrado

        var corpo = JsonSerializer.Serialize(new
        {
            evento,
            dados = new { c.Id, c.Valor, c.Liquido, c.Status }
        }, JsonOpcoes.Padrao);

        var segredo = _config["Webhook:Segredo"] ?? "";
        var cabecalho = $"t={DateTimeOffset.UtcNow.ToUnixTimeSeconds()},v1={Assinar(corpo, segredo)}";

        // Envia em segundo plano para não atrasar a resposta da API.
        _ = Task.Run(() => EnviarComTentativasAsync(url, corpo, cabecalho));
    }

    // Até 3 tentativas, com espera crescente (1 s, 2 s, 4 s), como descrito na documentação.
    private async Task EnviarComTentativasAsync(string url, string corpo, string assinatura)
    {
        var cliente = _http.CreateClient();
        cliente.Timeout = TimeSpan.FromSeconds(10);

        for (var tentativa = 0; tentativa < 3; tentativa++)
        {
            try
            {
                using var req = new HttpRequestMessage(HttpMethod.Post, url)
                {
                    Content = new StringContent(corpo, Encoding.UTF8, "application/json")
                };
                req.Headers.Add("7M-Assinatura", assinatura);
                var resp = await cliente.SendAsync(req);
                if (resp.IsSuccessStatusCode) return;
                _log.LogWarning("Webhook respondeu {Status}", (int)resp.StatusCode);
            }
            catch (Exception ex)
            {
                _log.LogWarning(ex, "Falha ao enviar webhook (tentativa {N})", tentativa + 1);
            }
            await Task.Delay(TimeSpan.FromSeconds(Math.Pow(2, tentativa)));
        }
    }
}
