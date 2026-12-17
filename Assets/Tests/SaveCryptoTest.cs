using System;
using System.Security.Cryptography;
using System.Text;
using NUnit.Framework;
using PocketMatch.Save;

namespace PocketMatch.Tests
{
    /// <summary>
    /// Edit Mode coverage for the local save encryption round trip.
    /// </summary>
    public class SaveCryptoTest
    {
        private const string Key = "0123456789abcdef0123456789abcdef";
        private const string OtherKey = "fedcba9876543210fedcba9876543210";

        [Test]
        public void EncryptThenDecrypt_ReturnsOriginalText()
        {
            const string plain = "{\"coins\": 120, \"nextLevelIndex\": 3}";

            string cipher = SaveCrypto.Encrypt(plain, Key);

            Assert.AreNotEqual(plain, cipher);
            Assert.AreEqual(plain, SaveCrypto.Decrypt(cipher, Key));
        }

        [Test]
        public void Decrypt_WithDifferentKey_DoesNotReturnOriginalText()
        {
            const string plain = "{\"coins\": 120}";
            string cipher = SaveCrypto.Encrypt(plain, Key);

            string result = null;
            try
            {
                result = SaveCrypto.Decrypt(cipher, OtherKey);
            }
            catch (CryptographicException)
            {
            }

            Assert.AreNotEqual(plain, result);
        }

        [Test]
        public void Encrypt_SameTextTwice_UsesADifferentIv()
        {
            const string plain = "{\"coins\": 120}";

            Assert.AreNotEqual(SaveCrypto.Encrypt(plain, Key), SaveCrypto.Encrypt(plain, Key));
        }

        [Test]
        public void Decrypt_FixedIvSaveWithoutMarker_ReturnsOriginalText()
        {
            const string plain = "{\"coins\": 120}";
            using var aes = Aes.Create();
            aes.Key = Encoding.UTF8.GetBytes(Key);
            aes.IV = new byte[16];
            using var encryptor = aes.CreateEncryptor();
            byte[] bytes = Encoding.UTF8.GetBytes(plain);
            string olderSave = Convert.ToBase64String(encryptor.TransformFinalBlock(bytes, 0, bytes.Length));

            Assert.AreEqual(plain, SaveCrypto.Decrypt(olderSave, Key));
        }

        [Test]
        public void Decrypt_NonBase64Text_Throws()
        {
            Assert.Throws<FormatException>(() => SaveCrypto.Decrypt("!!!", Key));
        }

        [Test]
        public void Decrypt_TextThatIsNotACipherBlock_Throws()
        {
            Assert.Catch<Exception>(() => SaveCrypto.Decrypt("bm90IGEgc2F2ZQ==", Key));
        }
    }
}
