using Microsoft.EntityFrameworkCore;
using SevenMPay.Api.Dados;
using SevenMPay.Api.Dominio;

namespace SevenMPay.Api.Servicos;

// ---- Dados que entram e saem da API (DTOs) ----
public record CriarCobrancaRequest(decimal Valor, string Forma, int? Parcelas, string? ClienteId,
                                   string? Descricao, DateTime? Vencimento);

public record EstornoRequest(decimal? Valor, string? Motivo);

public record PixInfo(string CopiaECola, DateTime ExpiraEm);

public record CobrancaResposta(string Id, decimal Valor, string Forma, int? Parcelas, string Status,
                               decimal Taxa, string TaxaEfetiva, decimal Liquido, PixInfo? Pix,
                               string? Descricao, string? ClienteId, DateTime? Vencimento, DateTime CriadoEm)
{
    public static CobrancaResposta De(Cobranca c) => new(
        c.Id, c.Valor, c.Forma, c.Parcelas, c.Status, c.Taxa,
        Math.Round(c.Taxa / c.Valor * 100m, 2).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + "%",
        c.Liquido,
        c.PixCopiaECola is null ? null : new PixInfo(c.PixCopiaECola, c.CriadoEm.Date.AddDays(1).AddSeconds(-1)),
        c.Descricao, c.ClienteId, c.Vencimento, c.CriadoEm);
}

// ---- Regras do dia a dia da cobrança ----
public class CobrancaServico
{
    private readonly AppDbContext _db;
    private readonly WebhookServico _webhook;

    public CobrancaServico(AppDbContext db, WebhookServico webhook)
    {
        _db = db;
        _webhook = webhook;
    }

    public async Task<CobrancaResposta> CriarAsync(CriarCobrancaRequest req, string ambiente)
    {
        if (req.Valor <= 0)
            throw new ErroApi(422, "valor_invalido", "O valor deve ser maior que zero.");

        var forma = (req.Forma ?? "").Trim().ToLowerInvariant();
        if (!Formas.Todas.Contains(forma))
            throw new ErroApi(422, "forma_invalida", "Use pix, boleto, cartao_debito ou cartao_credito.");

        var calculo = CalculadoraTaxas.Calcular(forma, req.Parcelas, req.Valor);
        var id = "cob_" + Identificador.Novo(8);

        var cobranca = new Cobranca
        {
            Id = id,
            Valor = req.Valor,
            Forma = forma,
            Parcelas = forma == Formas.Credito ? (req.Parcelas ?? 1) : null,
            Taxa = calculo.Taxa,
            Liquido = calculo.Liquido,
            Descricao = req.Descricao,
            ClienteId = req.ClienteId,
            Vencimento = forma == Formas.Boleto ? (req.Vencimento ?? DateTime.UtcNow.Date.AddDays(3)) : null,
            PixCopiaECola = forma == Formas.Pix ? "00020126…" + id : null,
            Ambiente = ambiente
        };

        _db.Cobrancas.Add(cobranca);
        await _db.SaveChangesAsync();
        _webhook.Disparar("cobranca.criada", cobranca);
        return CobrancaResposta.De(cobranca);
    }

    public async Task<CobrancaResposta> ObterAsync(string id, string ambiente)
        => CobrancaResposta.De(await BuscarAsync(id, ambiente, rastrear: false));

    public async Task<List<CobrancaResposta>> ListarAsync(string ambiente, string? status, int? limite)
    {
        var take = Math.Clamp(limite ?? 20, 1, 100);          // paginação simples: no máximo 100
        var consulta = _db.Cobrancas.AsNoTracking().Where(c => c.Ambiente == ambiente);
        if (!string.IsNullOrWhiteSpace(status))
            consulta = consulta.Where(c => c.Status == status);

        var lista = await consulta.OrderByDescending(c => c.CriadoEm).Take(take).ToListAsync();
        return lista.Select(CobrancaResposta.De).ToList();
    }

    // Só no ambiente de testes: simula o cliente pagando. O resultado depende dos centavos.
    public async Task<CobrancaResposta> SimularPagamentoAsync(string id, string ambiente)
    {
        if (ambiente != "test")
            throw new ErroApi(400, "somente_teste", "Esta chamada só existe no ambiente de testes (sk_test_).");

        var c = await BuscarAsync(id, ambiente, rastrear: true);
        if (c.Status != StatusCobranca.Aguardando)
            throw new ErroApi(422, "status_invalido", "Só é possível pagar cobranças com status aguardando.");

        var centavos = (int)Math.Round((c.Valor - Math.Floor(c.Valor)) * 100m);
        switch (centavos)
        {
            case 51:
                throw new ErroApi(422, "saldo_insuficiente", "Cartão recusado por saldo insuficiente.");
            case 99:
                c.Status = StatusCobranca.Vencido;
                await _db.SaveChangesAsync();
                _webhook.Disparar("cobranca.vencida", c);
                break;
            default:                                          // ,00 e demais valores: aprovado
                c.Status = StatusCobranca.Pago;
                await _db.SaveChangesAsync();
                _webhook.Disparar("cobranca.paga", c);
                break;
        }
        return CobrancaResposta.De(c);
    }

    public async Task<CobrancaResposta> EstornarAsync(string id, EstornoRequest req, string ambiente)
    {
        var c = await BuscarAsync(id, ambiente, rastrear: true);
        if (c.Status != StatusCobranca.Pago)
            throw new ErroApi(422, "cobranca_nao_paga", "Só é possível estornar cobranças pagas.");

        var valor = req.Valor ?? c.Valor;
        if (valor <= 0 || valor > c.Valor)
            throw new ErroApi(422, "valor_invalido", "O valor do estorno deve estar entre 0,01 e o valor da cobrança.");

        _db.Estornos.Add(new Estorno { CobrancaId = c.Id, Valor = valor, Motivo = req.Motivo });
        c.Status = StatusCobranca.Estornado;
        await _db.SaveChangesAsync();
        _webhook.Disparar("cobranca.estornada", c);
        return CobrancaResposta.De(c);
    }

    private async Task<Cobranca> BuscarAsync(string id, string ambiente, bool rastrear)
    {
        var consulta = rastrear ? _db.Cobrancas : _db.Cobrancas.AsNoTracking();
        return await consulta.FirstOrDefaultAsync(c => c.Id == id && c.Ambiente == ambiente)
               ?? throw new ErroApi(404, "cobranca_nao_encontrada", "Cobrança não encontrada.");
    }
}
