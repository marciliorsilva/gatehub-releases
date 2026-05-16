using System.Security.Cryptography;
using System.Text;

namespace comandasXml.Services
{
    /// <summary>
    /// Versões de algoritmo de hash de senha.
    /// v1 = SHA256 simples (legado).
    /// v2 = PBKDF2-SHA256 com salt único por usuário.
    /// </summary>
    public enum PasswordHashVersion
    {
        Sha256 = 1,
        Pbkdf2Sha256 = 2
    }

    public static class PasswordHashingService
    {
        private const int Pbkdf2Iterations = 100_000;
        private const int SaltBytes = 32;
        private const int HashBytes = 32;

        // ---- Hash legado (v1) ----

        public static string ComputeSha256(string password)
        {
            using var sha256 = SHA256.Create();
            byte[] bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
            return Convert.ToBase64String(bytes);
        }

        // ---- Hash forte (v2) ----

        public static string GenerateSalt()
        {
            byte[] salt = RandomNumberGenerator.GetBytes(SaltBytes);
            return Convert.ToBase64String(salt);
        }

        public static string ComputePbkdf2(string password, string saltBase64)
        {
            byte[] salt = Convert.FromBase64String(saltBase64);
            byte[] hash = Rfc2898DeriveBytes.Pbkdf2(
                Encoding.UTF8.GetBytes(password),
                salt,
                Pbkdf2Iterations,
                HashAlgorithmName.SHA256,
                HashBytes);
            return Convert.ToBase64String(hash);
        }

        // ---- Verificação unificada ----

        public static bool Verify(string password, string storedHash, string? storedSalt, int version)
        {
            return version switch
            {
                (int)PasswordHashVersion.Sha256 => ComputeSha256(password) == storedHash,
                (int)PasswordHashVersion.Pbkdf2Sha256 when storedSalt != null =>
                    CryptographicOperations.FixedTimeEquals(
                        Convert.FromBase64String(ComputePbkdf2(password, storedSalt)),
                        Convert.FromBase64String(storedHash)),
                _ => false
            };
        }
    }
}
