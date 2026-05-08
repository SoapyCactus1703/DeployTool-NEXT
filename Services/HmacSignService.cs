using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace SmartDeployTool.Services
{
    public static class HmacSignService
    {
        private static readonly byte[] SigningKey = "SmartDeployTool-ConfigSignature-2026"u8.ToArray();

        public static string ComputeSignature(string content)
        {
            using var hmac = new HMACSHA256(SigningKey);
            var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(content));
            return Convert.ToHexString(hash);
        }

        public static void WriteSignature(string filePath)
        {
            var content = File.ReadAllText(filePath, Encoding.UTF8);
            var signature = ComputeSignature(content);
            File.WriteAllText(filePath + ".sig", signature, Encoding.UTF8);
        }

        public static bool VerifySignature(string filePath)
        {
            var sigPath = filePath + ".sig";
            if (!File.Exists(sigPath)) return true;

            try
            {
                var content = File.ReadAllText(filePath, Encoding.UTF8);
                var expected = File.ReadAllText(sigPath, Encoding.UTF8).Trim();
                var actual = ComputeSignature(content);
                return string.Equals(expected, actual, StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                return false;
            }
        }
    }
}
