namespace SevenMPay.Api.Dominio;

// Formas de pagamento aceitas pela 7M Pay (mesmos nomes usados na documentação da API).
public static class Formas
{
    public const string Pix = "pix";
    public const string Boleto = "boleto";
    public const string Debito = "cartao_debito";
    public const string Credito = "cartao_credito";
    public static readonly string[] Todas = { Pix, Boleto, Debito, Credito };
}

// Status possíveis de uma cobrança.
public static class StatusCobranca
{
    public const string Aguardando = "aguardando";
    public const string Pago = "pago";
    public const string Vencido = "vencido";
    public const string Cancelado = "cancelado";
    public const string Estornado = "estornado";
}

// Uma cobrança criada por uma loja (lojista).
public class Cobranca
{
    public string Id { get; set; } = "";
    public decimal Valor { get; set; }
    public string Forma { get; set; } = "";
    public int? Parcelas { get; set; }
    public string Status { get; set; } = StatusCobranca.Aguardando;
    public decimal Taxa { get; set; }
    public decimal Liquido { get; set; }
    public string? Descricao { get; set; }
    public string? ClienteId { get; set; }
    public DateTime? Vencimento { get; set; }
    public string? PixCopiaECola { get; set; }
    public string Ambiente { get; set; } = "test";   // "test" ou "live"
    public DateTime CriadoEm { get; set; } = DateTime.UtcNow;
}

public class Estorno
{
    public int Id { get; set; }
    public string CobrancaId { get; set; } = "";
    public decimal Valor { get; set; }
    public string? Motivo { get; set; }
    public DateTime CriadoEm { get; set; } = DateTime.UtcNow;
}

public class LinkPagamento
{
    public string Id { get; set; } = "";
    public decimal Valor { get; set; }
    public string? Descricao { get; set; }
    public string Formas { get; set; } = "";          // ex.: "pix,cartao_credito"
    public string Url { get; set; } = "";
    public string Ambiente { get; set; } = "test";
    public DateTime CriadoEm { get; set; } = DateTime.UtcNow;
}

// Chave de API do lojista. Guardamos só o HASH (nunca a chave em texto puro).
public class ChaveApi
{
    public int Id { get; set; }
    public string Ambiente { get; set; } = "test";
    public string Hash { get; set; } = "";
    public bool Ativa { get; set; } = true;
    public DateTime CriadoEm { get; set; } = DateTime.UtcNow;
}

// Usuário do painel e do aplicativo móvel. A senha é guardada com hash + sal (PBKDF2).
public class Usuario
{
    public int Id { get; set; }
    public string Nome { get; set; } = "";
    public string Email { get; set; } = "";
    public string SenhaHash { get; set; } = "";
    public string Ambiente { get; set; } = "test";
}
