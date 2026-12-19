using SevenMPay.Api.Dominio;

namespace SevenMPay.Api.Servicos;

public record ResultadoTaxa(decimal Taxa, decimal TaxaEfetiva, decimal Liquido);

// Regra de negócio central: quanto a 7M Pay cobra em cada forma de pagamento.
// É uma classe estática e sem banco de dados, por isso é fácil de testar.
public static class CalculadoraTaxas
{
    private const decimal FixoCartao = 0.60m;

    public static ResultadoTaxa Calcular(string forma, int? parcelas, decimal valor)
    {
        decimal taxa = forma switch
        {
            Formas.Pix => 1.00m,                                   // R$ 1,00 por Pix
            Formas.Boleto => 2.80m,                                // R$ 2,80 por boleto
            Formas.Debito => Cartao(valor, 2.50m),                 // 2,50% + R$ 0,60
            Formas.Credito => Cartao(valor, PercentualCredito(parcelas ?? 1)),
            _ => throw new ErroApi(422, "forma_invalida",
                    "Use pix, boleto, cartao_debito ou cartao_credito.")
        };

        taxa = Math.Round(taxa, 2, MidpointRounding.AwayFromZero);

        if (valor <= taxa)
            throw new ErroApi(422, "valor_menor_que_taxa", "O valor deve ser maior que a taxa da transação.");

        var efetiva = Math.Round(taxa / valor * 100m, 2, MidpointRounding.AwayFromZero);
        return new ResultadoTaxa(taxa, efetiva, valor - taxa);
    }

    private static decimal Cartao(decimal valor, decimal percentual) => valor * percentual / 100m + FixoCartao;

    private static decimal PercentualCredito(int parcelas) => parcelas switch
    {
        1 => 5.42m,
        6 => 10.90m,
        12 => 17.37m,
        _ => throw new ErroApi(422, "parcelas_invalidas", "Use 1, 6 ou 12 parcelas.")
    };
}
