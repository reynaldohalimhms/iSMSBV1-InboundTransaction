using Ionic.Zip;
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

namespace isms_bv1.Helper
{
    public sealed class ZipHelper
    {
        public static async Task<KeyValuePair<bool, string>> CreateZipFromFile(string source, string destination, string password = "")
        {
            KeyValuePair<bool, string> result = new KeyValuePair<bool, string>();
            await Task.Run(() =>
            {
                try
                {
                    if (File.Exists(source))
                    {
                        using (var zip = new ZipFile())
                        {
                            zip.Password = password;
                            zip.Encryption = EncryptionAlgorithm.WinZipAes256;
                            zip.AddFile(source, "");
                            zip.Save(destination);
                        }
                    }
                    result = new KeyValuePair<bool, string>(true, string.Empty);
                }
                catch (Exception e)
                {
                    result = new KeyValuePair<bool, string>(false, e.Message);
                    Console.WriteLine($"Error Compress:{e.Message}");
                }
            });
            return result;
        }

        public static async Task<KeyValuePair<bool, string>> CreateZipFromDirectory(string source, string destination, string password = "")
        {
            KeyValuePair<bool, string> result = new KeyValuePair<bool, string>();
            await Task.Run(() =>
            {
                try
                {
                    if (Directory.Exists(source))
                    {
                        using (var zip = new ZipFile())
                        {
                            zip.Password = password;
                            zip.Encryption = EncryptionAlgorithm.WinZipAes256;
                            zip.AddDirectory(source, "");
                            zip.Save(destination);
                        }
                    }
                    result = new KeyValuePair<bool, string>(true, destination);
                }
                catch (Exception e)
                {
                    result = new KeyValuePair<bool, string>(false, e.Message);
                    Console.WriteLine($"Error Compress:{e.Message}");
                }
            });
            return result;
        }

        public static KeyValuePair<bool, string> ExtractFile(string source, string destination, string password = "")
        {
            KeyValuePair<bool, string> result = new KeyValuePair<bool, string>();
            if (File.Exists(source))
            {
                using (var zip = new ZipFile(source))
                {
                    zip.Password = password;
                    zip.ExtractAll(destination);
                }
            }

            return result;
        }
    }
}
