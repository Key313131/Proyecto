using System.Security.Cryptography;

namespace Proyecto.Tools
{
    internal static class Contrasenas
    {
        private const int BytesSal = 16;
        private const int BytesHash = 32;
        private const int Iteraciones = 100_000;

        public static (byte[] hash, byte[] sal) Crear(string contrasena)
        {
            byte[] sal = RandomNumberGenerator.GetBytes(BytesSal);
            return (Calcular(contrasena, sal), sal);
        }

        public static bool Verificar(string contrasena, byte[] hashGuardado, byte[] sal)
        {
            byte[] hash = Calcular(contrasena, sal);

            return CryptographicOperations.FixedTimeEquals(hash, hashGuardado);
        }

        private static byte[] Calcular(string contrasena, byte[] sal)
        {
            return Rfc2898DeriveBytes.Pbkdf2(contrasena, sal, Iteraciones, HashAlgorithmName.SHA256, BytesHash);
        }
    }
}
