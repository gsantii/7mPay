namespace SevenMPay.Api.Servicos;

// Erro "esperado" da API. Vira uma resposta JSON padronizada:
// { "erro": { "codigo": "...", "mensagem": "..." } }
public class ErroApi : Exception
{
    public int Status { get; }
    public string Codigo { get; }

    public ErroApi(int status, string codigo, string mensagem) : base(mensagem)
    {
        Status = status;
        Codigo = codigo;
    }
}
