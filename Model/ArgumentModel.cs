namespace isms_bv1.Model
{
    public class ArgumentModel
    {
        public string DBConnectionMain { get; set; } = string.Empty;
        public string DBConnection { get; set; } = string.Empty;
        public string DBConnectionMail { get; set; } = string.Empty;
        public string FileQueryMain { get; set; } = string.Empty;
        public string FileQuery { get; set; } = string.Empty;
        public string FileQueryAyo { get; set; } = string.Empty;
        public string FileQuery_Log { get; set; } = string.Empty;
        public string FileQuery_Log2 { get; set; } = string.Empty;
        public string FileQueryDelta { get; set; } = string.Empty;
        public string FileKeyLocker { get; set; } = string.Empty;
        public string FileBatch { get; set; } = string.Empty;
        public string FileUpload { get; set; } = string.Empty;
        public string FileBackup { get; set; } = string.Empty;
        public string FileName { get; set; } = string.Empty;
        public string CsvOutput { get; set; } = string.Empty;
        public string CsvInbound { get; set; } = string.Empty;
        public string Delimiter { get; set; } = string.Empty;
        public string EmailBody { get; set; } = string.Empty;
        public string EmailExecute { get; set; } = string.Empty;
        public bool UploadS3 { get; set; }
        public string ParentJobName { get; set; } = string.Empty;
        public string JobName { get; set; } = string.Empty;
        public string JobTask { get; set; } = string.Empty;
        public string S3Bucket { get; set; } = string.Empty;
        public string Logger { get; set; } = string.Empty;
        public string LogData { get; set; } = string.Empty;
        public int IsHistorical { get; set; }
        public string TableName { get; set; } = string.Empty;
        public string JobList { get; set; } = string.Empty;
        public bool IsSingleFile { get; set; }
        public bool IsConvertCsv { get; set; }
        public bool IsSendEmail { get; set; }
        public string EmailTo { get; set; }
    }
}
