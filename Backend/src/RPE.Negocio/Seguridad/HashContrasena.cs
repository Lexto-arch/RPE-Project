using System.Security.Cryptography;

namespace RPE.Web.Seguridad;

/// <summary>
/// Hash de contraseñas con algoritmo PBKDF2 (Rfc2898) + salt aleatorio.
/// Nunca se almacenan contraseñas en texto plano.
/// </summary>
public static class HashContrasena
{
    private const int Iteraciones = 100_000;
    private const int TamanoSalt = 16;
    private const int TamanoHash = 32;
    private static readonly HashAlgorithmName Algoritmo = HashAlgorithmName.SHA256;

    public static string GenerarSalt() => Convert.ToBase64String(RandomNumberGenerator.GetBytes(TamanoSalt));

    public static string CalcularHash(string contrasena, string saltBase64)
    {
        byte[] salt = Convert.FromBase64String(saltBase64);
        byte[] hash = Rfc2898DeriveBytes.Pbkdf2(contrasena, salt, Iteraciones, Algoritmo, TamanoHash);
        return Convert.ToBase64String(hash);
    }

    /// <summary>Cifra una contraseña generando un salt nuevo.</summary>
    public static (string Hash, string Salt) Cifrar(string contrasena)
    {
        string salt = GenerarSalt();
        return (CalcularHash(contrasena, salt), salt);
    }

    public static bool Verificar(string contrasena, string hashAlmacenado, string saltBase64)
    {
        if (string.IsNullOrEmpty(hashAlmacenado) || string.IsNullOrEmpty(saltBase64))
        {
            return false;
        }

        string calculado = CalcularHash(contrasena, saltBase64);
        return CryptographicOperations.FixedTimeEquals(
            Convert.FromBase64String(calculado),
            Convert.FromBase64String(hashAlmacenado));
    }
}