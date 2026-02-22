using Microsoft.AspNetCore.Cryptography.KeyDerivation;
using System.Security.Cryptography;

namespace TeleCity.Infrastructure.Services;

/// <summary>
/// PBKDF2-SHA256 password hashing.
/// Format: base64(salt):base64(hash)
/// 128-bit salt, 256-bit hash, 600,000 NIST-recommended iterations.
/// </summary>
public static class PasswordHasher
{
    private const int SaltSize      = 16;   // 128 bit
    private const int HashSize      = 32;   // 256 bit
    private const int Iterations    = 600_000;
    private const char Separator    = ':';
    private static readonly KeyDerivationPrf Prf = KeyDerivationPrf.HMACSHA256;

    public static string Hash(string password)
    {
        ArgumentNullException.ThrowIfNull(password);

        byte[] salt = RandomNumberGenerator.GetBytes(SaltSize);
        byte[] hash = Derive(password, salt);

        return Convert.ToBase64String(salt) + Separator + Convert.ToBase64String(hash);
    }

    public static bool Verify(string password, string storedHash)
    {
        if (string.IsNullOrEmpty(password) || string.IsNullOrEmpty(storedHash))
            return false;

        var parts = storedHash.Split(Separator);
        if (parts.Length != 2) return false;

        try
        {
            byte[] salt     = Convert.FromBase64String(parts[0]);
            byte[] expected = Convert.FromBase64String(parts[1]);
            byte[] actual   = Derive(password, salt);

            // Constant-time comparison to prevent timing attacks
            return CryptographicOperations.FixedTimeEquals(actual, expected);
        }
        catch
        {
            return false;
        }
    }

    private static byte[] Derive(string password, byte[] salt) =>
        KeyDerivation.Pbkdf2(password, salt, Prf, Iterations, HashSize);
}
