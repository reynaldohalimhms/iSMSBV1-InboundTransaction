using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace isms_bv1.Helper
{
    public class CryptoHelper
    {
        public static string key = string.Empty;
        public CryptoHelper(string _key)
        {
            key = _key;
        }

        public string Encrypt(string plainText)
        {
            string EncryptResult = string.Empty;
            using (Aes aesAlgoritm = Aes.Create())
            {
                aesAlgoritm.Key = Encoding.UTF8.GetBytes(key);
                aesAlgoritm.IV = aesAlgoritm.Key;
                ICryptoTransform encriptor = aesAlgoritm.CreateEncryptor(aesAlgoritm.Key, aesAlgoritm.IV);
                using (MemoryStream msEncript = new MemoryStream())
                {
                    using (CryptoStream cs = new CryptoStream(msEncript, encriptor, CryptoStreamMode.Write))
                    {
                        using (StreamWriter sw = new StreamWriter(cs))
                        {
                            sw.Write(plainText);
                        }
                    }
                    EncryptResult = Convert.ToBase64String(msEncript.ToArray());
                }
            }
            return EncryptResult;
        }

        public string Decrypt(string chipherText)
        {
            string DecryptResult = string.Empty;
            using (Aes aesAlgoritm = Aes.Create())
            {
                aesAlgoritm.Key = Encoding.UTF8.GetBytes(key);
                aesAlgoritm.IV = aesAlgoritm.Key;
                ICryptoTransform decriptor = aesAlgoritm.CreateDecryptor(aesAlgoritm.Key, aesAlgoritm.IV);
                using (MemoryStream msDecrypt = new MemoryStream(Convert.FromBase64String(chipherText)))
                {
                    using (CryptoStream cs = new CryptoStream(msDecrypt, decriptor, CryptoStreamMode.Read))
                    {
                        using (StreamReader sr = new StreamReader(cs))
                        {
                            DecryptResult = sr.ReadToEnd();
                        }
                    }
                }
            }
            return DecryptResult;
        }

        public string SHA256Encrypt(string cipherText)
        {
            byte[] keyBytes = Encoding.UTF8.GetBytes(key);
            byte[] cipherTextBytes = Encoding.UTF8.GetBytes(cipherText);
            string result = string.Empty;
            using (var h = new HMACSHA256(keyBytes))
            {
                byte[] hashByte = h.ComputeHash(cipherTextBytes);
                result = BitConverter.ToString(hashByte).Replace("-", "").ToLowerInvariant();
            }
            return result;
        }
    }
}
