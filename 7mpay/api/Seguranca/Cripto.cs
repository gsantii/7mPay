using System.Security.Cryptography;
using System.Text;

namespace SevenMPay.Api.Seguranca;

// Funções de segurança usadas pela API.
public static class Cripto
{
    // Chaves de API: guardamos apenas o SHA-256 (se o banco vazar, as chaves não vazam).
    public static string HashChave(string chave)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(chave))).ToLowerInvariant();

    // Senhas: PBKDF2 com sal aleatório. Formato salvo: "sal:hash" em Base64.
    public static string CriarHashSenha(string senha)
    {
        var sal = RandomNumberGenerator.GetBytes(16);
        var hash = Rfc2898DeriveBytes.Pbkdf2(senha, sal, 100_000, HashAlgorithmName.SHA256, 32);
        return Convert.ToBase64String(sal) + ":" + Convert.ToBase64String(hash);
    }

    public static bool VerificarSenha(string senha, string armazenado)
    {
        var partes = armazenado.Split(':');
        if (partes.Length != 2) return false;
        var sal = Convert.FromBase64String(partes[0]);
        var esperado = Convert.FromBase64String(partes[1]);
        var hash = Rfc2898DeriveBytes.Pbkdf2(senha, sal, 100_000, HashAlgorithmName.SHA256, 32);
        return CryptographicOperations.FixedTimeEquals(hash, esperado);   // tempo constante
    }
}
