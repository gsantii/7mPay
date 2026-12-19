using Microsoft.EntityFrameworkCore;
using SevenMPay.Api.Dominio;
using SevenMPay.Api.Seguranca;

namespace SevenMPay.Api.Dados;

// Dados iniciais SOMENTE para desenvolvimento/demonstração.
public static class Semente
{
    public const string ChaveDeTeste = "sk_test_51HqExemplo";   // a mesma usada na documentação da API

    public static async Task AplicarAsync(AppDbContext db)
    {
        await db.Database.EnsureCreatedAsync();                  // cria as tabelas se o banco estiver vazio

        if (!await db.ChavesApi.AnyAsync())
            db.ChavesApi.Add(new ChaveApi { Ambiente = "test", Hash = Cripto.HashChave(ChaveDeTeste) });

        if (!await db.Usuarios.AnyAsync())
            db.Usuarios.Add(new Usuario
            {
                Nome = "Usuário Demonstração",
                Email = "demo@7mpay.com.br",
                SenhaHash = Cripto.CriarHashSenha("demo1234"),
                Ambiente = "test"
            });

        await db.SaveChangesAsync();
    }
}
