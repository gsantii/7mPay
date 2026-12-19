using System.Threading.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using SevenMPay.Api.Dados;
using SevenMPay.Api.Endpoints;
using SevenMPay.Api.Seguranca;
using SevenMPay.Api.Servicos;

var builder = WebApplication.CreateBuilder(args);

// ---------- Serviços (injeção de dependência) ----------
builder.Services.AddDbContext<AppDbContext>(o =>
    o.UseSqlServer(builder.Configuration.GetConnectionString("Padrao")));

builder.Services.AddScoped<CobrancaServico>();
builder.Services.AddScoped<WebhookServico>();
builder.Services.AddSingleton<TokenServico>();
builder.Services.AddHttpClient();

// JSON em snake_case, igual à documentação da API.
builder.Services.ConfigureHttpJsonOptions(o => JsonOpcoes.Configurar(o.SerializerOptions));

// CORS: permite que o site (HTML) chame a API pelo navegador.
// Na demonstração liberamos qualquer origem; em produção, troque por o endereço do seu site.
builder.Services.AddCors(o => o.AddDefaultPolicy(p => p.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()));

// Limite de requisições: 100 por minuto por IP. Acima disso, responde 429.
builder.Services.AddRateLimiter(o =>
{
    o.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(ctx =>
        RateLimitPartition.GetFixedWindowLimiter(
            ctx.Connection.RemoteIpAddress?.ToString() ?? "desconhecido",
            _ => new FixedWindowRateLimiterOptions { PermitLimit = 100, Window = TimeSpan.FromMinutes(1) }));
    o.OnRejected = (contexto, _) =>
    {
        contexto.HttpContext.Response.StatusCode = 429;
        return new ValueTask(contexto.HttpContext.Response.WriteAsJsonAsync(
            new { erro = new { codigo = "muitas_requisicoes", mensagem = "Muitas requisições. Espere e tente de novo." } }));
    };
});

// Swagger: página para testar a API no navegador (/swagger).
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(o =>
{
    o.SwaggerDoc("v1", new OpenApiInfo { Title = "API da 7M Pay", Version = "v1" });
    o.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        Description = "Use sk_test_51HqExemplo (chave de testes) ou o token do login."
    });
    o.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme { Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" } },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

// ---------- Banco de dados de demonstração ----------
if (app.Environment.IsDevelopment())
{
    using var escopo = app.Services.CreateScope();
    await Semente.AplicarAsync(escopo.ServiceProvider.GetRequiredService<AppDbContext>());
    app.UseSwagger();
    app.UseSwaggerUI();
}

// ---------- Pipeline: a ordem importa ----------
app.UseMiddleware<ErroMiddleware>();          // 1º: captura erros e padroniza o JSON
app.UseCors();                                // 2º: libera o site (e responde às checagens do navegador)
app.UseRateLimiter();                         // 3º: limite de requisições
app.UseMiddleware<AutenticacaoMiddleware>();  // 4º: confere chave de API ou token

app.MapearAuth();
app.MapearCobrancas();

app.Run();
