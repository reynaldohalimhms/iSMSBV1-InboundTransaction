using isms_bv1.Model;
using System;
using System.Linq;
using System.Text;

namespace isms_bv1.Helper
{
    public class ArgumentHelper
    {

        public static ArgumentModel Get(string[] args)
        {
            ArgumentModel cfg = new ArgumentModel();
            StringBuilder sb = new StringBuilder();

            int l = 0;
            foreach (string arg in args)
            {
                if (l > 0)
                {
                    sb.Append($"{arg} ");
                }
                l++;
            }

            string parameters = sb.ToString();
            string[] param = parameters.Split(new string[] { "--" }, StringSplitOptions.None);

            if (args[0].ToLower() == "exportcsv")
            {
                foreach (string arg in param)
                {
                    string[] paramQuery = arg.Split('=');
                    if (paramQuery.Count() > 0)
                    {
                        if (paramQuery[0].ToLower() == "dbconnection_main")
                        {
                            cfg.DBConnectionMain = paramQuery[1].Trim();
                        }
                        if (paramQuery[0].ToLower() == "dbconnection")
                        {
                            cfg.DBConnection = paramQuery[1].Trim();
                        }
                        if (paramQuery[0].ToLower() == "dbconnection_mail")
                        {
                            cfg.DBConnectionMail = paramQuery[1].Trim();
                        }
                        else if (paramQuery[0].ToLower() == "filequerymain")
                        {
                            cfg.FileQueryMain = paramQuery[1].Trim();
                        }
                        else if (paramQuery[0].ToLower() == "filequery")
                        {
                            cfg.FileQuery = paramQuery[1].Trim();
                        }
                        else if (paramQuery[0].ToLower() == "filequeryayo")
                        {
                            cfg.FileQueryAyo = paramQuery[1].Trim();
                        }
                        else if (paramQuery[0].ToLower() == "filequery_log")
                        {
                            cfg.FileQuery_Log = paramQuery[1].Trim();
                        }
                        else if (paramQuery[0].ToLower() == "filequery_log2")
                        {
                            cfg.FileQuery_Log2 = paramQuery[1].Trim();
                        }
                        else if (paramQuery[0].ToLower() == "filequerydelta")
                        {
                            cfg.FileQueryDelta = paramQuery[1].Trim();
                        }
                        else if (paramQuery[0].ToLower() == "filekey")
                        {
                            cfg.FileKeyLocker = paramQuery[1].Trim();
                        }
                        else if (paramQuery[0].ToLower() == "csvoutput")
                        {
                            cfg.CsvOutput = paramQuery[1].Trim();
                        }
                        else if (paramQuery[0].ToLower() == "delimiter")
                        {
                            cfg.Delimiter = paramQuery[1].Trim();
                        }
                        else if (paramQuery[0].ToLower() == "uploads3")
                        {
                            cfg.UploadS3 = paramQuery[1].Trim() == "1" ? true : false;
                        }
                        else if (paramQuery[0].ToLower() == "emailbody")
                        {
                            cfg.EmailBody = paramQuery[1].Trim();
                        }
                        else if (paramQuery[0].ToLower() == "emailexecute")
                        {
                            cfg.EmailExecute = paramQuery[1].Trim();
                        }
                        else if (paramQuery[0].ToLower() == "emailto")
                        {
                            cfg.EmailTo = paramQuery[1].Trim();
                        }
                        else if (paramQuery[0].ToLower() == "jobname")
                        {
                            cfg.JobName = paramQuery[1].Trim();
                        }
                        else if (paramQuery[0].ToLower() == "jobtask")
                        {
                            cfg.JobTask = paramQuery[1].Trim();
                        }
                        else if (paramQuery[0].ToLower() == "parentjobname")
                        {
                            cfg.ParentJobName = paramQuery[1].Trim();
                        }
                        else if (paramQuery[0].ToLower() == "s3bucket")
                        {
                            cfg.S3Bucket = paramQuery[1].Trim();
                        }
                        else if (paramQuery[0].ToLower() == "logger")
                        {
                            cfg.Logger = paramQuery[1].Trim();
                        }
                        else if (paramQuery[0].ToLower() == "ishistorical")
                        {
                            cfg.IsHistorical = Convert.ToInt32(paramQuery[1].Trim());
                        }
                        else if (paramQuery[0].ToLower() == "tablename")
                        {
                            cfg.TableName = paramQuery[1].Trim();
                        }
                        else if (paramQuery[0].ToLower() == "issinglefile")
                        {
                            cfg.IsSingleFile = paramQuery[1].Trim() == "1" ? true : false;
                        }
                        else if (paramQuery[0].ToLower() == "isconvertcsv")
                        {
                            cfg.IsConvertCsv = paramQuery[1].Trim() == "1" ? true : false;
                        }
                        else if (paramQuery[0].ToLower() == "filebackup")
                        {
                            cfg.FileBackup = paramQuery[1].Trim();
                        }
                        else if (paramQuery[0].ToLower() == "fileupload")
                        {
                            cfg.FileUpload = paramQuery[1].Trim();
                        }
                        else if (paramQuery[0].ToLower() == "logdata")
                        {
                            cfg.LogData = paramQuery[1].Trim();
                        }
                    }
                }
            }
            else if (args[0].ToLower() == "execjob")
            {
                foreach (string arg in param)
                {
                    string[] paramQuery = arg.Split('=');
                    if (paramQuery.Count() > 0)
                    {
                        if (paramQuery[0].ToLower() == "dbconnection")
                        {
                            cfg.DBConnection = paramQuery[1].Trim();
                        }
                        else if (paramQuery[0].ToLower() == "dbconnection_main")
                        {
                            cfg.DBConnectionMain = paramQuery[1].Trim();
                        }
                        else if (paramQuery[0].ToLower() == "dbconnection_mail")
                        {
                            cfg.DBConnectionMail = paramQuery[1].Trim();
                        }
                        else if (paramQuery[0].ToLower() == "jobname")
                        {
                            cfg.JobName = paramQuery[1].Trim();
                        }
                        else if (paramQuery[0].ToLower() == "filequery")
                        {
                            cfg.FileQuery = paramQuery[1].Trim();
                        }
                        else if (paramQuery[0].ToLower() == "filequerymain")
                        {
                            cfg.FileQueryMain = paramQuery[1].Trim();
                        }
                        else if (paramQuery[0].ToLower() == "filekey")
                        {
                            cfg.FileKeyLocker = paramQuery[1].Trim();
                        }
                        else if (paramQuery[0].ToLower() == "s3bucket")
                        {
                            cfg.S3Bucket = paramQuery[1].Trim();
                        }
                        else if (paramQuery[0].ToLower() == "fileupload")
                        {
                            cfg.FileUpload = paramQuery[1].Trim();
                        }
                        else if (paramQuery[0].ToLower() == "csvoutput")
                        {
                            cfg.CsvOutput = paramQuery[1].Trim();
                        }
                        else if (paramQuery[0].ToLower() == "uploads3")
                        {
                            cfg.UploadS3 = paramQuery[1].Trim() == "1" ? true : false;
                        }
                        else if (paramQuery[0].ToLower() == "delimiter")
                        {
                            cfg.Delimiter = paramQuery[1].Trim();
                        }
                        else if (paramQuery[0].ToLower() == "joblist")
                        {
                            cfg.JobList = paramQuery[1].Trim();
                        }
                        else if (paramQuery[0].ToLower() == "logger")
                        {
                            cfg.Logger = paramQuery[1].Trim();
                        }
                        else if (paramQuery[0].ToLower() == "filebackup")
                        {
                            cfg.FileBackup = paramQuery[1].Trim();
                        }
                        else if (paramQuery[0].ToLower() == "emailbody")
                        {
                            cfg.EmailBody = paramQuery[1].Trim();
                        }
                        else if (paramQuery[0].ToLower() == "emailexecute")
                        {
                            cfg.EmailExecute = paramQuery[1].Trim();
                        }
                        else if (paramQuery[0].ToLower() == "emailto")
                        {
                            cfg.EmailTo = paramQuery[1].Trim();
                        }
                        else if (paramQuery[0].ToLower() == "jobtask")
                        {
                            cfg.JobTask = paramQuery[1].Trim();
                        }
                        else if (paramQuery[0].ToLower() == "filequery_log")
                        {
                            cfg.FileQuery_Log = paramQuery[1].Trim();
                        }
                        else if (paramQuery[0].ToLower() == "filequery_log2")
                        {
                            cfg.FileQuery_Log2 = paramQuery[1].Trim();
                        }
                        else if (paramQuery[0].ToLower() == "issinglefile")
                        {
                            cfg.IsSingleFile = paramQuery[1].Trim() == "1" ? true : false;
                        }
                        else if (paramQuery[0].ToLower() == "filename")
                        {
                            cfg.FileName = paramQuery[1].Trim();
                        }
                        else if (paramQuery[0].ToLower() == "logdata")
                        {
                            cfg.LogData = paramQuery[1].Trim();
                        }
                    }
                }
            }
            else if (args[0].ToLower() == "importcsv")
            {
                foreach (string arg in param)
                {
                    string[] paramQuery = arg.Split('=');
                    if (paramQuery.Count() > 0)
                    {
                        if (paramQuery[0].ToLower() == "dbconnection_main")
                        {
                            cfg.DBConnectionMain = paramQuery[1].Trim();
                        }
                        else if (paramQuery[0].ToLower() == "dbconnection_mail")
                        {
                            cfg.DBConnectionMail = paramQuery[1].Trim();
                        }
                        else if (paramQuery[0].ToLower() == "dbconnection")
                        {
                            cfg.DBConnection = paramQuery[1].Trim();
                        }
                        else if (paramQuery[0].ToLower() == "jobname")
                        {
                            cfg.JobName = paramQuery[1].Trim();
                        }
                        else if (paramQuery[0].ToLower() == "csvinbound")
                        {
                            cfg.CsvInbound = paramQuery[1].Trim();
                        }
                        else if (paramQuery[0].ToLower() == "filekey")
                        {
                            cfg.FileKeyLocker = paramQuery[1].Trim();
                        }
                        else if (paramQuery[0].ToLower() == "s3bucket")
                        {
                            cfg.S3Bucket = paramQuery[1].Trim();
                        }
                        else if (paramQuery[0].ToLower() == "logger")
                        {
                            cfg.Logger = paramQuery[1].Trim();
                        }
                        else if (paramQuery[0].ToLower() == "filequery_main")
                        {
                            cfg.FileQueryMain = paramQuery[1].Trim();
                        }
                        else if (paramQuery[0].ToLower() == "filequery")
                        {
                            cfg.FileQuery = paramQuery[1].Trim();
                        }
                        else if (paramQuery[0].ToLower() == "fileupload")
                        {
                            cfg.FileUpload = paramQuery[1].Trim();
                        }
                        else if (paramQuery[0].ToLower() == "emailbody")
                        {
                            cfg.EmailBody = paramQuery[1].Trim();
                        }
                        else if (paramQuery[0].ToLower() == "emailexecute")
                        {
                            cfg.EmailExecute = paramQuery[1].Trim();
                        }
                        else if (paramQuery[0].ToLower() == "issendemail")
                        {
                            cfg.IsSendEmail = paramQuery[1].Trim() == "1" ? true : false;
                        }
                        else if (paramQuery[0].ToLower() == "emailto")
                        {
                            cfg.EmailTo = paramQuery[1];
                        }
                    }
                }
            }
            else if (args[0].ToLower() == "updatemoddate")
            {

                foreach (string arg in param)
                {
                    string[] paramQuery = arg.Split('=');
                    if (paramQuery.Count() > 0)
                    {
                        if (paramQuery[0].ToLower() == "dbconnection")
                        {
                            cfg.DBConnection = paramQuery[1].Trim();
                        }
                        else if (paramQuery[0].ToLower() == "fileupload")
                        {
                            cfg.FileUpload = paramQuery[1].Trim();
                        }
                        else if (paramQuery[0].ToLower() == "logger")
                        {
                            cfg.Logger = paramQuery[1].Trim();
                        }
                    }
                }
            }
            else if (args[0].ToLower() == "movementlog")
            {
                foreach (string arg in param)
                {
                    string[] paramQuery = arg.Split('=');
                    if (paramQuery.Count() > 0)
                    {
                        if (paramQuery[0].ToLower() == "dbconnection")
                        {
                            cfg.DBConnection = paramQuery[1].Trim();
                        }
                        else if (paramQuery[0].ToLower() == "filequery")
                        {
                            cfg.FileQuery = paramQuery[1].Trim();
                        }
                        else if (paramQuery[0].ToLower() == "logger")
                        {
                            cfg.Logger = paramQuery[1].Trim();
                        }
                    }
                }
            }
            else if (args[0].ToLower() == "maintenance")
            {
                foreach (string arg in param)
                {
                    string[] paramQuery = arg.Split('=');
                    if (paramQuery.Count() > 1)
                    {
                        if (paramQuery[0].ToLower() == "jobname")
                        {
                            cfg.JobName = paramQuery[1].Trim();
                        }
                        else if (paramQuery[0].ToLower() == "joblist")
                        {
                            cfg.JobList = paramQuery[1].Trim();
                        }
                        if (paramQuery[0].ToLower() == "jobtask")
                        {
                            cfg.JobTask = paramQuery[1].Trim();
                        }
                        if (paramQuery[0].ToLower() == "dbconnection")
                        {
                            cfg.DBConnection = paramQuery[1].Trim();
                        }
                        if (paramQuery[0].ToLower() == "filequery")
                        {
                            cfg.FileQuery = paramQuery[1].Trim();
                        }
                        if (paramQuery[0].ToLower() == "filekey")
                        {
                            cfg.FileKeyLocker = paramQuery[1].Trim();
                        }
                        if (paramQuery[0].ToLower() == "csvoutput")
                        {
                            cfg.CsvOutput = paramQuery[1].Trim();
                        }
                        if (paramQuery[0].ToLower() == "isconvertcsv")
                        {
                            cfg.IsConvertCsv = (paramQuery[1].Trim() == "1" ? true : false);
                        }
                        else if (paramQuery[0].ToLower() == "logger")
                        {
                            cfg.Logger = paramQuery[1].Trim();
                        }
                        else if (paramQuery[0].ToLower() == "delimiter")
                        {
                            cfg.Delimiter = paramQuery[1].Trim();
                        }
                    }
                }
            }
            else if (args[0].ToLower() == "upload")
            {
                foreach (string arg in param)
                {
                    string[] paramQuery = arg.Split('=');
                    if (paramQuery.Count() > 0)
                    {
                        if (paramQuery[0].ToLower() == "dbconnection_mail")
                        {
                            cfg.DBConnectionMail = paramQuery[1].Trim();
                        }
                        else if (paramQuery[0].ToLower() == "filekey")
                        {
                            cfg.FileKeyLocker = paramQuery[1].Trim();
                        }
                        else if (paramQuery[0].ToLower() == "jobname")
                        {
                            cfg.JobName = paramQuery[1].Trim();
                        }
                        else if (paramQuery[0].ToLower() == "s3bucket")
                        {
                            cfg.S3Bucket = paramQuery[1].Trim();
                        }
                        else if (paramQuery[0].ToLower() == "logger")
                        {
                            cfg.Logger = paramQuery[1].Trim();
                        }
                        else if (paramQuery[0].ToLower() == "emailbody")
                        {
                            cfg.EmailBody = paramQuery[1].Trim();
                        }
                        else if (paramQuery[0].ToLower() == "emailexecute")
                        {
                            cfg.EmailExecute = paramQuery[1].Trim();
                        }
                        else if (paramQuery[0].ToLower() == "issendemail")
                        {
                            cfg.IsSendEmail = paramQuery[1].Trim() == "1" ? true : false;
                        }
                        else if (paramQuery[0].ToLower() == "emailto")
                        {
                            cfg.EmailTo = paramQuery[1];
                        }
                    }
                }
            }
            return cfg;
        }
    }
}
