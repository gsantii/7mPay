using SevenMPay.Api.Dados;
using SevenMPay.Api.Dominio;
using SevenMPay.Api.Servicos;

namespace SevenMPay.Api.Endpoints;

public record CriarLinkRequest(decimal Valor, string? Descricao, string[]? Formas);

public static class CobrancasEndpoints
{
    // O ambiente (test/live) foi colocado em HttpContext.Items pelo AutenticacaoMiddleware.
    private static string Ambiente(HttpContext http) => (string)http.Items["ambiente"]!;

    public static void MapearCobrancas(this WebApplication app)
    {
        var g = app.MapGroup("/v1/cobrancas").WithTags("Cobranças");

        // POST /v1/cobrancas  -> cria uma cobrança
        g.MapPost("/", async (CriarCobrancaRequest req, HttpContext http, CobrancaServico servico) =>
        {
            var r = await servico.CriarAsync(req, Ambiente(http));
            return Results.Created($"/v1/cobrancas/{r.Id}", r);
        });

        // GET /v1/cobrancas?status=pago&limite=20  -> lista
        g.MapGet("/", async (string? status, int? limite, HttpContext http, CobrancaServico servico) =>
            Results.Ok(await servico.ListarAsync(Ambiente(http), status, limite)));

        // GET /v1/cobrancas/{id}  -> consulta uma cobrança
        g.MapGet("/{id}", async (string id, HttpContext http, CobrancaServico servico) =>
            Results.Ok(await servico.ObterAsync(id, Ambiente(http))));

        // POST /v1/cobrancas/{id}/estorno  -> devolve o valor ao cliente
        g.MapPost("/{id}/estorno", async (string id, EstornoRequest req, HttpContext http, CobrancaServico servico) =>
            Results.Ok(await servico.EstornarAsync(id, req, Ambiente(http))));

        // POST /v1/cobrancas/{id}/pagar  -> (só testes) simula o pagamento do cliente
        g.MapPost("/{id}/pagar", async (string id, HttpContext http, CobrancaServico servico) =>
            Results.Ok(await servico.SimularPagamentoAsync(id, Ambiente(http))));

        // POST /v1/links  -> cria um link de pagamento
        app.MapPost("/v1/links", async (CriarLinkRequest req, HttpContext http, AppDbContext db) =>
        {
            if (req.Valor <= 0)
                throw new ErroApi(422, "valor_invalido", "O valor deve ser maior que zero.");

            var formas = req.Formas is { Length: > 0 } ? req.Formas : Formas.Todas;
            if (formas.Any(f => !Formas.Todas.Contains(f)))
                throw new ErroApi(422, "forma_invalida", "Use pix, boleto, cartao_debito ou cartao_credito.");

            var id = "lnk_" + Identificador.Novo(5);
            var link = new LinkPagamento
            {
                Id = id,
                Valor = req.Valor,
                Descricao = req.Descricao,
                Formas = string.Join(",", formas),
                Url = $"https://pay.7mpay.com.br/{id}",
                Ambiente = Ambiente(http)
            };
            db.Links.Add(link);
            await db.SaveChangesAsync();
            return Results.Created($"/v1/links/{id}", new { id = link.Id, url = link.Url });
        }).WithTags("Links de pagamento");
    }
}
