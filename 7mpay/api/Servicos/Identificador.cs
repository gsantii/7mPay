using System.Security.Cryptography;

namespace SevenMPay.Api.Servicos;

// Gera identificadores curtos e aleatórios (ex.: 71c9ax2k) para cobranças e links.
public static class Identificador
{
    private const string Alfabeto = "abcdefghijklmnopqrstuvwxyz0123456789";

    public static string Novo(int tamanho)
    {
        var chars = new char[tamanho];
        for (var i = 0; i < tamanho; i++)
            chars[i] = Alfabeto[RandomNumberGenerator.GetInt32(Alfabeto.Length)];
        return new string(chars);
    }
}
