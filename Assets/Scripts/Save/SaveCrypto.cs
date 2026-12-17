using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace PocketMatch.Save
{
    /// <summary>
    /// AES obfuscation for the local save file; the key ships with the app, so this deters casual editing only.
    /// The key must be 16, 24, or 32 bytes of UTF-8. Output is a format marker followed by the random IV and the
    /// cipher text; text without the marker is read as the fixed-IV format of older saves.
    /// </summary>
    public static class SaveCrypto
    {
        private const string FormatMarker = "PM2:";
        private const int IvLength = 16;

        public static string Encrypt(string plainText, string key)
        {
            using var aes = CreateAes(key);
            aes.GenerateIV();

            using var encryptor = aes.CreateEncryptor();
            using var ms = new MemoryStream();
            ms.Write(aes.IV, 0, IvLength);
            using (var cs = new CryptoStream(ms, encryptor, CryptoStreamMode.Write))
            using (var sw = new StreamWriter(cs))
            {
                sw.Write(plainText);
            }

            return FormatMarker + Convert.ToBase64String(ms.ToArray());
        }

        public static string Decrypt(string cipherText, string key)
        {
            bool hasIv = cipherText.StartsWith(FormatMarker, StringComparison.Ordinal);
            byte[] buffer = Convert.FromBase64String(hasIv ? cipherText.Substring(FormatMarker.Length) : cipherText);

            var iv = new byte[IvLength];
            int offset = 0;
            if (hasIv)
            {
                if (buffer.Length < IvLength)
                    throw new CryptographicException("Save data is too short to hold an IV.");

                Array.Copy(buffer, iv, IvLength);
                offset = IvLength;
            }

            using var aes = CreateAes(key);
            aes.IV = iv;
            using var decryptor = aes.CreateDecryptor();
            using var ms = new MemoryStream(buffer, offset, buffer.Length - offset);
            using var cs = new CryptoStream(ms, decryptor, CryptoStreamMode.Read);
            using var sr = new StreamReader(cs);

            return sr.ReadToEnd();
        }

        private static Aes CreateAes(string key)
        {
            var aes = Aes.Create();
            aes.Key = Encoding.UTF8.GetBytes(key);
            return aes;
        }
    }
}
