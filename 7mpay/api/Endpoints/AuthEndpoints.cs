using Microsoft.EntityFrameworkCore;
using SevenMPay.Api.Dados;
using SevenMPay.Api.Seguranca;
using SevenMPay.Api.Servicos;

namespace SevenMPay.Api.Endpoints;

public record LoginRequest(string Email, string Senha);

public static class AuthEndpoints
{
    public static void MapearAuth(this WebApplication app)
    {
        // POST /v1/auth/entrar -> login do painel e do aplicativo móvel (devolve um token JWT)
        app.MapPost("/v1/auth/entrar", async (LoginRequest req, AppDbContext db, TokenServico tokens) =>
        {
            var email = (req.Email ?? "").Trim().ToLowerInvariant();
            var usuario = await db.Usuarios.AsNoTracking().FirstOrDefaultAsync(u => u.Email == email);

            // Mesma mensagem para "usuário não existe" e "senha errada": não revela qual e-mail existe.
            if (usuario is null || !Cripto.VerificarSenha(req.Senha ?? "", usuario.SenhaHash))
                throw new ErroApi(401, "credenciais_invalidas", "E-mail ou senha inválidos.");

            var (token, expiraEm) = tokens.Gerar(usuario);
            return Results.Ok(new { token, expira_em = expiraEm });
        }).WithTags("Autenticação");

        // GET /saude -> usado pelo monitoramento da nuvem (health check)
        app.MapGet("/saude", () => Results.Ok(new { status = "ok" })).WithTags("Monitoramento");
    }
}
