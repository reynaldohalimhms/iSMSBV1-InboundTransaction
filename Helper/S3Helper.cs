using Amazon;
using Amazon.S3;
using Amazon.S3.Model;
using Amazon.S3.Transfer;
using isms_bv1.Model;
using NLog;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace isms_bv1.Helper
{
    public sealed class S3Helper
    {
        private static readonly Logger _log = LogManager.GetCurrentClassLogger();
        private static string KeyLocker = string.Empty;
        private static string Token = ConfigurationManager.AppSettings["AwsKey"];
        private static string AWS_Region = ConfigurationManager.AppSettings["AwsRegion"];

        public static async Task<KeyValuePair<bool, string>> Upload(BucketMapperModel bucket, string key_path, string filename_path)
        {
            KeyValuePair<bool, string> result = new KeyValuePair<bool, string>();

            try
            {
                using (StreamReader sr = new StreamReader(key_path))
                {
                    KeyLocker = sr.ReadToEnd().Trim();
                }

                CryptoHelper cHelper = new CryptoHelper(KeyLocker);

                string delimiter = "::";
                var decryptToken = cHelper.Decrypt(Token).ToString().Split(new string[] { delimiter }, StringSplitOptions.None);
                string key = decryptToken[0];
                string secret = decryptToken[1];
                string fileName = Path.GetFileName(filename_path);
                var config = new AmazonS3Config
                {
                    RegionEndpoint = RegionEndpoint.GetBySystemName(AWS_Region),
                };

                using (var client = new AmazonS3Client(key, secret, config))
                {
                    using (TransferUtility fileTransferUtility = new TransferUtility(client))
                    {
                        string S3KeyName = $"{bucket.prefix}/{fileName}";
                        try
                        {
                            await fileTransferUtility.UploadAsync(filename_path, bucket.bucket_name, S3KeyName);
                            result = new KeyValuePair<bool, string>(true, string.Empty);
                            _log.Info($"Upload to S3 {bucket.bucket_name} {fileName} Success.");
                        }
                        catch (AmazonS3Exception e)
                        {
                            string error = $"Error Upload to S3 {bucket.bucket_name} {fileName}: {e.Message}.";
                            result = new KeyValuePair<bool, string>(false, error);
                            _log.Error(error);
                        }
                        catch (Exception e)
                        {
                            string error = $"Error Upload to S3 {bucket.bucket_name} {fileName}: {e.Message}.";
                            result = new KeyValuePair<bool, string>(false, error);
                            _log.Error(error);
                        }
                    }
                }
            }
            catch (Exception e)
            {
                result = new KeyValuePair<bool, string>(false, $"Error S3 {e.Message}");
                _log.Error($"Error S3 {e.Message}");
            }

            return result;
        }

        public static async Task<List<S3DownloadResult>> Download(BucketMapperModel bucket, string key_path, string path_inbound)
        {
            List<S3DownloadResult> result = new List<S3DownloadResult>();
            try
            {

                using (FileStream fs = new FileStream(key_path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (StreamReader sr = new StreamReader(fs))
                {
                    KeyLocker = sr.ReadToEnd().Trim();
                }
                //KeyLocker = FileHelper.ReadFile(key_path);

                CryptoHelper cHelper = new CryptoHelper(KeyLocker);
                string delimiter = "::";
                var decryptToken = cHelper.Decrypt(Token).ToString().Split(new string[] { delimiter }, StringSplitOptions.None);
                string key = decryptToken[0];
                string secret = decryptToken[1];

                SemaphoreSlim se = new SemaphoreSlim(10);

                CancellationManager cm = new CancellationManager();
                var token = cm.Token;

                List<Task> tasks = new List<Task>();

                var config = new AmazonS3Config
                {
                    RegionEndpoint = RegionEndpoint.GetBySystemName(AWS_Region),
                };

                using (var client = new AmazonS3Client(key, secret, config))
                {
                    try
                    {
                        //bucket.bucket_name = "src-export-misi";
                        List<S3ObjectFile> s3Objects = new List<S3ObjectFile>();

                        TransferUtility trf = new TransferUtility(client);
                        ListObjectsV2Request reqObj = new ListObjectsV2Request() { BucketName = bucket.bucket_name, Prefix = $"{bucket.prefix}" };
                        //ListObjectsV2Request reqObj = new ListObjectsV2Request() { BucketName = bucket.bucket_name, Prefix = $"next_gen/ayo_hero_download/" };

                        ListObjectsV2Response response;
                        do
                        {
                            response = await client.ListObjectsV2Async(reqObj);

                            foreach (var entry in response.S3Objects)
                            {
                                string filename = Path.GetFileName(entry.Key);
                                if (!string.IsNullOrEmpty(filename))
                                {
                                    var t = Task.Run(async () =>
                                    {
                                        #region download

                                        try
                                        {
                                            token.ThrowIfCancellationRequested();
                                            await se.WaitAsync(token);
                                            string download_file = Path.Combine(path_inbound, filename);
                                            var req = new TransferUtilityDownloadRequest()
                                            {
                                                BucketName = entry.BucketName,
                                                FilePath = download_file,
                                                Key = entry.Key
                                            };

                                            await trf.DownloadAsync(req);

                                            s3Objects.Add(new S3ObjectFile()
                                            {
                                                bucket = entry.BucketName,
                                                filename = entry.Key
                                            });

                                            result.Add(new S3DownloadResult() { status = true, filename = Path.GetFileName(entry.Key) });
                                            _log.Info($"✅ Download file from S3:{filename}");
                                        }
                                        catch (Exception e)
                                        {
                                            result.Add(new S3DownloadResult() { status = false, filename = Path.GetFileName(entry.Key), message = $"Error Download S3:{e.Message}" });
                                            _log.Error($"⛔ Download from S3:{filename} => {e.Message}");
                                            cm.Cancel();
                                        }
                                        finally
                                        {
                                            se.Release();
                                        }

                                        #endregion download

                                    }, token);

                                    tasks.Add(t);
                                }
                            }

                            reqObj.ContinuationToken = response.NextContinuationToken;
                        } while (response.IsTruncated);

                        await Task.WhenAll(tasks);
                        cm.Dispose();
                    }
                    catch (Exception e)
                    {
                        string errMsg = $"⛔ Access object file S3: {e.Message}";
                        _log.Error(errMsg);
                    }
                }
            }
            catch (Exception e)
            {
                string errMsg = $"⛔ Access S3: {e.Message}";
                _log.Error(errMsg);
            }
            finally
            {
                result.RemoveAll(x => x == null);
            }

            return result;
        }

        public static async Task<List<S3DownloadResult>> DownloadDirectory(BucketMapperModel bucket, string key_path, string path_inbound)
        {
            List<S3DownloadResult> result = new List<S3DownloadResult>();
            try
            {
                using (FileStream fs = new FileStream(key_path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (StreamReader sr = new StreamReader(fs))
                {
                    KeyLocker = sr.ReadToEnd().Trim();
                }
                //KeyLocker = FileHelper.ReadFile(key_path);

                CryptoHelper cHelper = new CryptoHelper(KeyLocker);
                string delimiter = "::";
                var decryptToken = cHelper.Decrypt(Token).ToString().Split(new string[] { delimiter }, StringSplitOptions.None);
                string key = decryptToken[0];
                string secret = decryptToken[1];

                var config = new AmazonS3Config
                {
                    RegionEndpoint = RegionEndpoint.GetBySystemName(AWS_Region),
                };

                using (var client = new AmazonS3Client(key, secret, config))
                {
                    try
                    {
                        //bucket.bucket_name = "src-export-misi";
                        List<S3ObjectFile> s3Objects = new List<S3ObjectFile>();

                        TransferUtility trf = new TransferUtility(client);
                        ListObjectsV2Request reqObj = new ListObjectsV2Request() { BucketName = bucket.bucket_name, Prefix = $"{bucket.prefix}", MaxKeys = 1000 };
                        //ListObjectsV2Request reqObj = new ListObjectsV2Request() { BucketName = bucket.bucket_name, Prefix = $"next_gen/ayo_hero_download/" };

                        ListObjectsV2Response response;

                        response = await client.ListObjectsV2Async(reqObj);

                        #region download
                        try
                        {
                            trf.DownloadDirectory(bucket.bucket_name, bucket.prefix, path_inbound);
                            result.Add(new S3DownloadResult()
                            {
                                status = true,
                                filename = bucket.prefix
                            });
                            _log.Info($"Download file from S3:{bucket.prefix}");
                        }
                        catch (Exception e)
                        {
                            result.Add(new S3DownloadResult()
                            {
                                status = false,
                                filename = bucket.prefix,
                                area = e.Message
                            });
                            _log.Error($"Error download from S3 {e.Message}");
                        }
                        #endregion download
                    }
                    catch (Exception e)
                    {
                        string errMsg = $"Error Access object file S3: {e.Message}";
                        _log.Error(errMsg);
                    }
                }
            }
            catch (Exception e)
            {
                string errMsg = $"Error Access S3: {e.Message}";
                _log.Error(errMsg);
            }
            return result;
        }

        public static async Task<List<S3DownloadResult>> Delete(BucketMapperModel bucket, string key_path)
        {
            List<S3DownloadResult> result = new List<S3DownloadResult>();
            try
            {

                using (FileStream fs = new FileStream(key_path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (StreamReader sr = new StreamReader(fs))
                {
                    KeyLocker = sr.ReadToEnd().Trim();
                }
                //KeyLocker = FileHelper.ReadFile(key_path);

                CryptoHelper cHelper = new CryptoHelper(KeyLocker);
                string delimiter = "::";
                var decryptToken = cHelper.Decrypt(Token).ToString().Split(new string[] { delimiter }, StringSplitOptions.None);
                string key = decryptToken[0];
                string secret = decryptToken[1];

                var config = new AmazonS3Config
                {
                    RegionEndpoint = RegionEndpoint.GetBySystemName(AWS_Region),
                };

                using (var client = new AmazonS3Client(key, secret, config))
                {
                    try
                    {
                        //bucket.bucket_name = "src-export-misi";
                        List<S3ObjectFile> s3Objects = new List<S3ObjectFile>();

                        TransferUtility trf = new TransferUtility(client);
                        ListObjectsV2Request reqObj = new ListObjectsV2Request() { BucketName = bucket.bucket_name, Prefix = $"{bucket.prefix}" };
                        //ListObjectsV2Request reqObj = new ListObjectsV2Request() { BucketName = bucket.bucket_name, Prefix = $"next_gen/ayo_hero_download/" };

                        ListObjectsV2Response response;
                        do
                        {
                            response = await client.ListObjectsV2Async(reqObj);
                            foreach (var entry in response.S3Objects)
                            {
                                string filename = Path.GetFileName(entry.Key);
                                if (!string.IsNullOrEmpty(filename))
                                {

                                    try
                                    {
                                        var delObj = new DeleteObjectRequest()
                                        {
                                            BucketName = entry.BucketName,
                                            Key = entry.Key
                                        };

                                        await client.DeleteObjectAsync(delObj);
                                        _log.Info($"Delete file S3 {entry.Key}");
                                    }
                                    catch (Exception e)
                                    {
                                        _log.Error($"Delete file S3 {entry.BucketName} {e.Message}");
                                    }

                                }
                            }

                            reqObj.ContinuationToken = response.NextContinuationToken;
                        } while (response.IsTruncated);



                    }
                    catch (Exception e)
                    {
                        string errMsg = $"Error Access object file S3: {e.Message}";
                        _log.Error(errMsg);
                    }
                }
            }
            catch (Exception e)
            {
                string errMsg = $"Error Access S3: {e.Message}";
                _log.Error(errMsg);
            }
            return result;
        }
    }
}
