using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using SevenMPay.Api.Dominio;

namespace SevenMPay.Api.Seguranca;

// Gera e valida o token JWT usado pelo painel web e pelo aplicativo móvel (login com e-mail e senha).
public class TokenServico
{
    private readonly SymmetricSecurityKey _chave;

    public TokenServico(IConfiguration config)
    {
        var segredo = config["Jwt:Chave"] ?? throw new InvalidOperationException("Jwt:Chave não configurada.");
        _chave = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(segredo));
    }

    public (string Token, DateTime ExpiraEm) Gerar(Usuario u)
    {
        var expira = DateTime.UtcNow.AddHours(1);
        var jwt = new JwtSecurityToken(
            claims: new[]
            {
                new Claim(JwtRegisteredClaimNames.Sub, u.Id.ToString()),
                new Claim("ambiente", u.Ambiente)
            },
            expires: expira,
            signingCredentials: new SigningCredentials(_chave, SecurityAlgorithms.HmacSha256));
        return (new JwtSecurityTokenHandler().WriteToken(jwt), expira);
    }

    // Devolve o ambiente ("test"/"live") se o token for válido; senão, null.
    public string? Validar(string token)
    {
        try
        {
            var principal = new JwtSecurityTokenHandler().ValidateToken(token, new TokenValidationParameters
            {
                IssuerSigningKey = _chave,
                ValidateIssuer = false,
                ValidateAudience = false,
                ValidateLifetime = true,
                ClockSkew = TimeSpan.FromMinutes(1)
            }, out _);
            return principal.FindFirst("ambiente")?.Value;
        }
        catch
        {
            return null;
        }
    }
}
