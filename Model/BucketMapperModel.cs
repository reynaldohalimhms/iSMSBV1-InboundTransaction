namespace isms_bv1.Model
{
    public class BucketMapperModel
    {
        public string job_name { get; set; }
        public string bucket_name { get; set; }
        public string prefix { get; set; }
        public bool update_only { get; set; }
        public string job_type { get; set; }
        public static BucketMapperModel FromCsv(string csvLine)
        {
            string[] values = csvLine.Split(';');
            return new BucketMapperModel
            {
                job_name = values[0].ToString().Trim(),
                bucket_name = values[1].ToString().Trim(),
                prefix = values[2].ToString().Trim(),
                update_only = values[3].ToString().Trim() == "1" ? true : false,
                job_type = values[4].ToString().Trim()
            };
        }
    }

    public class BucketUploadMapperModel
    {
        public string job_name { get; set; }
        public string file_upload { get; set; }
        public string file_backup { get; set; }
        public string bucket_name { get; set; }
        public string prefix { get; set; }
        public bool delete_s3file { get; set; }
        public static BucketUploadMapperModel FromCsv(string csvLine)
        {
            string[] values = csvLine.Split(';');
            return new BucketUploadMapperModel
            {
                job_name = values[0].ToString().Trim(),
                file_upload = values[1].ToString().Trim(),
                file_backup = values[2].ToString().Trim(),
                bucket_name = values[3].ToString().Trim(),
                prefix = values[4].ToString().Trim(),
                delete_s3file = values[5].ToString().Trim() == "1" ? true : false,
            };
        }
    }

    public class UploadPOAMapperModel
    {
        public string area_code { get; set; }
        public string upload_path { get; set; }
    }
}
