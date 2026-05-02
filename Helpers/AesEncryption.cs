using System;
using System.Security.Cryptography;
using System.Text;

namespace SmartDeployTool.Helpers
{
    public static class AesEncryption
    {
        private const int Iterations = 100000;
        private const int KeySize = 32;
        private const int SaltSize = 16;
        private const int NonceSize = 12;
        private const int TagSize = 16;

        private static byte[] DeriveKeyFromPassword(string password, byte[] salt)
        {
            return Rfc2898DeriveBytes.Pbkdf2(
                password,
                salt,
                Iterations,
                HashAlgorithmName.SHA256,
                KeySize);
        }

        public static string Encrypt(string plainText, string password)
        {
            if (string.IsNullOrEmpty(plainText))
                throw new ArgumentException("明文不能为空", nameof(plainText));
            if (string.IsNullOrEmpty(password))
                throw new ArgumentException("密码不能为空", nameof(password));

            var salt = RandomNumberGenerator.GetBytes(SaltSize);
            var nonce = RandomNumberGenerator.GetBytes(NonceSize);
            var key = DeriveKeyFromPassword(password, salt);

            var plainBytes = Encoding.UTF8.GetBytes(plainText);
            var cipherBytes = new byte[plainBytes.Length];
            var tag = new byte[TagSize];

            using var aesGcm = new AesGcm(key, TagSize);
            aesGcm.Encrypt(nonce, plainBytes, cipherBytes, tag);

            var result = new byte[SaltSize + NonceSize + TagSize + cipherBytes.Length];
            Buffer.BlockCopy(salt, 0, result, 0, SaltSize);
            Buffer.BlockCopy(nonce, 0, result, SaltSize, NonceSize);
            Buffer.BlockCopy(tag, 0, result, SaltSize + NonceSize, TagSize);
            Buffer.BlockCopy(cipherBytes, 0, result, SaltSize + NonceSize + TagSize, cipherBytes.Length);

            return Convert.ToBase64String(result);
        }

        public static string Decrypt(string cipherText, string password)
        {
            if (string.IsNullOrEmpty(cipherText))
                throw new ArgumentException("密文不能为空", nameof(cipherText));
            if (string.IsNullOrEmpty(password))
                throw new ArgumentException("密码不能为空", nameof(password));

            var data = Convert.FromBase64String(cipherText);
            if (data.Length < SaltSize + NonceSize + TagSize + 1)
                throw new ArgumentException("密文格式无效", nameof(cipherText));

            var salt = new byte[SaltSize];
            var nonce = new byte[NonceSize];
            var tag = new byte[TagSize];
            var cipherBytes = new byte[data.Length - SaltSize - NonceSize - TagSize];

            Buffer.BlockCopy(data, 0, salt, 0, SaltSize);
            Buffer.BlockCopy(data, SaltSize, nonce, 0, NonceSize);
            Buffer.BlockCopy(data, SaltSize + NonceSize, tag, 0, TagSize);
            Buffer.BlockCopy(data, SaltSize + NonceSize + TagSize, cipherBytes, 0, cipherBytes.Length);

            var key = DeriveKeyFromPassword(password, salt);
            var plainBytes = new byte[cipherBytes.Length];

            using var aesGcm = new AesGcm(key, TagSize);
            aesGcm.Decrypt(nonce, cipherBytes, tag, plainBytes);

            return Encoding.UTF8.GetString(plainBytes);
        }

        public static byte[] DecryptToBytes(string cipherText, string password)
        {
            if (string.IsNullOrEmpty(cipherText))
                throw new ArgumentException("密文不能为空", nameof(cipherText));
            if (string.IsNullOrEmpty(password))
                throw new ArgumentException("密码不能为空", nameof(password));

            var data = Convert.FromBase64String(cipherText);
            if (data.Length < SaltSize + NonceSize + TagSize + 1)
                throw new ArgumentException("密文格式无效", nameof(cipherText));

            var salt = new byte[SaltSize];
            var nonce = new byte[NonceSize];
            var tag = new byte[TagSize];
            var cipherBytes = new byte[data.Length - SaltSize - NonceSize - TagSize];

            Buffer.BlockCopy(data, 0, salt, 0, SaltSize);
            Buffer.BlockCopy(data, SaltSize, nonce, 0, NonceSize);
            Buffer.BlockCopy(data, SaltSize + NonceSize, tag, 0, TagSize);
            Buffer.BlockCopy(data, SaltSize + NonceSize + TagSize, cipherBytes, 0, cipherBytes.Length);

            var key = DeriveKeyFromPassword(password, salt);
            var plainBytes = new byte[cipherBytes.Length];

            using var aesGcm = new AesGcm(key, TagSize);
            aesGcm.Decrypt(nonce, cipherBytes, tag, plainBytes);

            CryptographicOperations.ZeroMemory(key);
            
            return plainBytes;
        }

    }
}
