using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SevenMPay.Api.Dados;
using SevenMPay.Api.Servicos;

namespace SevenMPay.Api.Seguranca;

// 1) Transforma qualquer erro em JSON padronizado { "erro": { "codigo", "mensagem" } }.
public class ErroMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ErroMiddleware> _log;

    public ErroMiddleware(RequestDelegate next, ILogger<ErroMiddleware> log)
    {
        _next = next;
        _log = log;
    }

    public async Task Invoke(HttpContext ctx)
    {
        try
        {
            await _next(ctx);
        }
        catch (ErroApi e)
        {
            await Responder(ctx, e.Status, e.Codigo, e.Message);
        }
        catch (Exception e) when (e is BadHttpRequestException || e is JsonException)
        {
            await Responder(ctx, 400, "requisicao_malformada", "O corpo da requisição não é um JSON válido.");
        }
        catch (Exception e)
        {
            _log.LogError(e, "Erro inesperado");
            await Responder(ctx, 500, "erro_interno", "Erro interno. Pode repetir a chamada.");
        }
    }

    public static Task Responder(HttpContext ctx, int status, string codigo, string mensagem)
    {
        ctx.Response.StatusCode = status;
        ctx.Response.ContentType = "application/json";
        return ctx.Response.WriteAsync(JsonSerializer.Serialize(
            new { erro = new { codigo, mensagem } }, JsonOpcoes.Padrao));
    }
}

// 2) Exige "Authorization: Bearer ..." nas rotas /v1 (menos o login).
//    Aceita chave de API (sk_test_/sk_live_) ou token JWT do painel/app.
public class AutenticacaoMiddleware
{
    private readonly RequestDelegate _next;

    public AutenticacaoMiddleware(RequestDelegate next) => _next = next;

    public async Task Invoke(HttpContext ctx, AppDbContext db, TokenServico tokens)
    {
        var caminho = ctx.Request.Path.Value ?? "";
        var protegida = caminho.StartsWith("/v1") && !caminho.StartsWith("/v1/auth");
        if (!protegida)
        {
            await _next(ctx);
            return;
        }

        var cabecalho = ctx.Request.Headers.Authorization.ToString();
        if (!cabecalho.StartsWith("Bearer "))
            throw new ErroApi(401, "nao_autenticado", "Chave ausente ou inválida.");

        var token = cabecalho["Bearer ".Length..].Trim();
        string? ambiente;

        if (token.StartsWith("sk_test_") || token.StartsWith("sk_live_"))
        {
            var hash = Cripto.HashChave(token);
            var chave = await db.ChavesApi.AsNoTracking().FirstOrDefaultAsync(c => c.Hash == hash && c.Ativa);
            ambiente = chave?.Ambiente;
        }
        else
        {
            ambiente = tokens.Validar(token);
        }

        if (ambiente is null)
            throw new ErroApi(401, "nao_autenticado", "Chave ausente ou inválida.");

        ctx.Items["ambiente"] = ambiente;      // as rotas leem o ambiente daqui
        await _next(ctx);
    }
}
