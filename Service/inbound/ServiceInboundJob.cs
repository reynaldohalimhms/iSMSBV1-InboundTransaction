using Amazon.Runtime.Internal.Endpoints.StandardLibrary;
using isms_bv1.Helper;
using isms_bv1.Model;
using NLog;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace isms_bv1.Service.inbound
{
    public class ServiceInboundJob : IServiceInboundJob
    {
        private static readonly Logger _log = LogManager.GetCurrentClassLogger();
        private static string key_locker = string.Empty;
        private List<LoggerModel> job_logs = new List<LoggerModel>();
        private List<S3DownloadResult> execQueryStatus = new List<S3DownloadResult>();
        private string serverName = AppHelper.GetComputerName();
        private string dbcon_user = string.Empty;
        private List<ErrorInboundModel> ErrorJob = new List<ErrorInboundModel>();

        public async Task ExecJob(ArgumentModel cfg, string sessionId)
        {
            NLog.LogManager.Configuration = new NLog.Config.XmlLoggingConfiguration(cfg.Logger);

            if (File.Exists(cfg.FileKeyLocker))
            {
                var get_key = FileHelper.ReadFile(cfg.FileKeyLocker);
                key_locker = string.Join(" ", get_key);
            }

            if (File.Exists(cfg.DBConnectionMail))
            {
                using (StreamReader sr = new StreamReader(cfg.DBConnectionMail))
                {
                    var get_db = sr.ReadToEnd().Split(Environment.NewLine.ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
                    dbcon_user = get_db[0];
                }
            }

            _log.Info("------Start Job------");

            #region download file from s3

            //if (!Directory.Exists(cfg.CsvInbound.Trim())) Directory.CreateDirectory(cfg.CsvInbound);

            List<S3DownloadResult> s3DownloadResults = new List<S3DownloadResult>();

            List<string> fileUpload = FileHelper.ReadFile(cfg.FileUpload);
            if (fileUpload.Count() > 0)
            {
                var fInbound = fileUpload.FirstOrDefault();
                if (!Directory.Exists(fInbound)) Directory.CreateDirectory(fInbound);
                BucketMapperModel fetch_bucket = FileHelper.ReadFileToObject<BucketMapperModel>(cfg.S3Bucket, ';').Find(x => x.job_type == "inbound" && x.job_name == cfg.JobName);
                if (fetch_bucket != null)
                {
                    _log.Info("Download file from S3 started");
                    s3DownloadResults = await S3Helper.Download(fetch_bucket, cfg.FileKeyLocker, fInbound);

                    _log.Info($"✅ file download from s3 : {s3DownloadResults.Count(x => x.status == true)}");

                    _log.Info($"⛔ file detected from s3 : {s3DownloadResults.Count(x => x.status == false)}");

                    foreach (var d in s3DownloadResults.Where(x => x.status == true))
                    {
                        LoggerModel jobLog = new LoggerModel();
                        jobLog.session_id = sessionId;
                        jobLog.servername = serverName;
                        jobLog.startjob_date = DateTime.Now;
                        jobLog.job_type = "inbound";
                        jobLog.jobname = cfg.JobName;
                        jobLog.filename = d.filename;
                        job_logs.Add(jobLog);
                    }
                    _log.Info("Download file from S3 completed");
                }

                var shareFileUpload = fileUpload.Skip(1).ToList();

                var getDirctoryFile = new DirectoryInfo(fInbound);
                var getFileSource = getDirctoryFile.GetFileSystemInfos("*.zip").ToList();
                foreach (var file in getFileSource)
                {
                    foreach (var destFile in shareFileUpload)
                    {
                        if (!Directory.Exists(destFile)) Directory.CreateDirectory(destFile);
                        string fileShareUpload = Path.Combine(destFile, file.Name);
                        if (!File.Exists(fileShareUpload))
                        {
                            File.Copy(file.FullName, fileShareUpload);
                        }
                    }
                }

                foreach (var r in getFileSource)
                {
                    BucketMapperModel fetch_bucketDel = FileHelper.ReadFileToObject<BucketMapperModel>(cfg.S3Bucket, ';').Find(x => x.job_type == "inbound" && x.job_name == cfg.JobName);
                    fetch_bucketDel.prefix = $"{fetch_bucketDel.prefix}/{r.Name}";
                    _ = await S3Helper.Delete(fetch_bucketDel, cfg.FileKeyLocker);
                }
            }

            #endregion download file from s3

            var readInboundPath = Directory.GetFiles(cfg.CsvInbound).ToList();

            #region extract file zip

            foreach (var ect in readInboundPath)
            {
                string filename = Path.GetFileNameWithoutExtension(ect);
                string filename_timespan = filename.Split('_').LastOrDefault();

                string output_dir = Path.Combine(cfg.CsvInbound, $"{filename}_tempfile");

                string bv1_master_key = ConfigurationManager.AppSettings["BV1Key"].Trim();
                CryptoHelper cp = new CryptoHelper(key_locker);
                string bv1_key = cp.Decrypt(bv1_master_key);

                CryptoHelper cp_bv1 = new CryptoHelper(bv1_key);
                string hashResult = cp_bv1.SHA256Encrypt(filename_timespan);


                bool errrUnzip = false;
                try
                {
                    if (Directory.Exists(output_dir)) Directory.Delete(output_dir, true);
                    ZipHelper.ExtractFile(ect, output_dir, hashResult);
                    _log.Info($"extract file:{Path.GetFileName(ect)}");
                }
                catch (Exception e)
                {
                    errrUnzip = true;
                    if (e.Message == "bad password")
                    {
                        _log.Error($"Failed extract file:{filename} :{e.Message} password={hashResult}");
                    }
                    else
                    {
                        _log.Error($"Failed extract file:{filename} :{e.Message}");
                    }
                }

                if (File.Exists(ect) && errrUnzip)
                {
                    File.Delete(ect);
                    _log.Info($"file {filename} deleted.");
                }

            }

            #endregion extract file zip

            if (cfg.JobName == "bv1-inbound_transaction")
            {
                await ProcessTransaction(cfg, sessionId);
            }
            else if (cfg.JobName == "bv1-inbound_new_pricelist")
            {
                await ProcessPriceList(cfg, sessionId);
            }

            job_logs.RemoveAll(x => x.endjob_date <= new DateTime(1753, 1, 1));

            if (job_logs.Count() > 0)
            {
                DataTable dataLog = DBHelper.ConvertToDataTable<LoggerModel>(job_logs);
                await DBHelper.BulkInsert(dbcon_user, dataLog, "iSMSBV1_Logger");
            }

            if (fileUpload.Count() == 0)
            {
                _log.Info($"file not found");
            }
            _log.Info("------End Job------");

            bool activeEmail = AppHelper.ActiveEmail();
            if (ErrorJob.Count() > 0 && activeEmail)
            {
                string devMode = ConfigurationManager.AppSettings["Environment"];
                string subject = $"iSMS BV1 {devMode}: Error Interface Notification";
                await AppHelper.SendMail<ErrorInboundModel>(ErrorJob, subject, cfg);
            }
        }

        public async Task ProcessPriceList(ArgumentModel cfg, string sessionId)
        {
            try
            {
                string dbconn_main = string.Empty;
                string filename_job = string.Empty;
                long number_job = 0;

                if (File.Exists(cfg.DBConnectionMain))
                {
                    using (StreamReader sr = new StreamReader(cfg.DBConnectionMain))
                    {
                        var get_db = sr.ReadToEnd().Split(Environment.NewLine.ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
                        dbconn_main = get_db[0];
                    }
                }

                List<string> dbconn = new List<string>();
                if (File.Exists(cfg.DBConnection))
                {
                    using (StreamReader sr = new StreamReader(cfg.DBConnection))
                    {
                        dbconn = sr.ReadToEnd().Split(Environment.NewLine.ToCharArray(), StringSplitOptions.RemoveEmptyEntries).ToList();
                    }
                }

                var readDirExtractCsv = Directory.GetDirectories(cfg.CsvInbound).ToList();
                if (readDirExtractCsv.Count() > 0)
                {
                    foreach (var dirIn in readDirExtractCsv)
                    {
                        filename_job = Path.GetFileName(dirIn).Replace("_tempfile", ".zip");
                        var c_file = filename_job.Split('_');
                        long numb = 0;
                        string pattern_pricelist = @"^new_price_list_(\d+)_(\d{14})$";

                        try
                        {
                            Convert.ToInt64(c_file[c_file.Length - 2]);
                            number_job = numb;
                        }
                        catch (Exception)
                        {
                            pattern_pricelist = @"^new_price_list_(\d{14})$";
                        }

                        DataTable pricelistRawData = new DataTable();
                        var readInboundFile = Directory.GetFiles(dirIn, "*.csv").OrderBy(x => x).ToList();
                        Regex regex_pricelist = new Regex(pattern_pricelist);

                        _log.Info($"----------------------READ FILE ZIP {filename_job}---------------------");

                        #region read each file csv

                        foreach (var sfile in readInboundFile)
                        {
                            string fileName = Path.GetFileName(sfile);
                            string fname = Path.GetFileNameWithoutExtension(sfile);

                            try
                            {
                                #region pricelist

                                Match match_pricelist = regex_pricelist.Match(fname);
                                if (match_pricelist.Success)
                                {
                                    List<string> dataPricelist = FileHelper.ReadFile(sfile);
                                    //var TmppricelistRawData = DBHelper.ConvertListToDataTable<PricelistCsv>(dataPricelist, true, number_job, filename_job);
                                    var TemPriceListRawData = DBHelper.ConvertListToDataTableDynamic(dataPricelist);
                                    pricelistRawData.Merge(TemPriceListRawData);
                                }

                                #endregion pricelist
                            }
                            catch (Exception e)
                            {
                                _log.Error($"Error read csv.{fileName}-{e.Message}");
                            }
                        }

                        #endregion read each file csv

                        _log.Info("insert csv pricelist");
                        string truncate_PricelistRaw = "TRUNCATE TABLE iSMSBV1_PriceListRaw";
                        await DBHelper.ExecuteQuery(dbconn_main, truncate_PricelistRaw);

                        //string tmpTblPricelist = "iSMSBV1_PriceListRaw";
                        //await DBHelper.BulkInsert(dbconn_main, pricelistRawData, tmpTblPricelist);
                        _log.Info($"insert csv pricelist done. total data {pricelistRawData.Rows.Count.ToString("N0")}");

                        if (pricelistRawData.Rows.Count == 0)
                        {
                            _log.Info("No data found in each file");
                            if (Directory.Exists(dirIn)) Directory.Delete(dirIn, true);
                        }
                        else
                        {

                            DateTime effectiveDate = pricelistRawData.AsEnumerable().Min(row => row.Field<DateTime>("start_active_date"));
                            string body_email = string.Empty;

                            string devMode = ConfigurationManager.AppSettings["Environment"];
                            string dev = (devMode.ToLower() != "dev") ? devMode = string.Empty : $"{devMode}:";
                            //string subject = $"{dev}Price request {effectiveDate.ToString("yyyy-MM-dd")}";
                            string subject = $"{dev}Price request {effectiveDate.ToString("dd-MMMM-yyyy")}";

                            string table = "<table class=\"blueTable\">" +
                            "<thead><tr>";
                            for (int c = 0; c < pricelistRawData.Columns.Count; c++)
                            {
                                table += $"<th>{(pricelistRawData.Columns[c].ColumnName).ToUpper()}</th>";
                            }
                            table += "</tr></thead>" +
                           "<tbody>";
                            List<string> dataType = new List<string>() { "datetime", "date", "int64", "int32", "decimal" };
                            for (int i = 0; i < pricelistRawData.Rows.Count; i++)
                            {
                                table += "<tr>";
                                for (int col = 0; col < pricelistRawData.Columns.Count; col++)
                                {
                                    string valueNumber = string.Empty;
                                    try
                                    {
                                        if (pricelistRawData.Rows[i][pricelistRawData.Columns[col].ColumnName].GetType().Name.ToLower() == "datetime")
                                        {
                                            DateTime dt = (DateTime)pricelistRawData.Rows[i][pricelistRawData.Columns[col].ColumnName];
                                            //valueNumber = dt.ToString("yyyy-MM-dd");

                                            valueNumber = dt.ToString("dd-MMMM-yyyy");
                                            //example date output: 29-July-2024

                                            table += $"<td class='tengah'>{valueNumber}</td>";
                                        }
                                        else if (pricelistRawData.Columns[col].ColumnName.ToLower() != "start_active_date" && pricelistRawData.Columns[col].ColumnName.ToLower() != "product_code")
                                        {
                                            valueNumber = Convert.ToDouble(pricelistRawData.Rows[i][pricelistRawData.Columns[col].ColumnName]).ToString("N0");
                                            table += $"<td class='kanan'>{valueNumber}</td>";
                                        }
                                        else
                                        {
                                            valueNumber = pricelistRawData.Rows[i][pricelistRawData.Columns[col].ColumnName].ToString();
                                            table += $"<td>{valueNumber}</td>";
                                        }
                                    }
                                    catch (Exception e)
                                    {
                                        _log.Error($"Error: {e.Message}");
                                    }
                                }

                                table += "</tr>";
                            }
                            table += "</tbody></table>";

                            body_email += "Hi All,";
                            body_email += "<br>";
                            body_email += $"Please be informed that we will introducing new pricing plan effective per <b>{effectiveDate.ToString("dd-MMMM-yyyy")}</b> for the following product: ";
                            body_email += "<br><br>";
                            body_email += table;
                            body_email += "<br><br>";
                            body_email += "Regards";
                            body_email += "<br><br>";
                            body_email += "SCL Team";
                            string template = $"<html><head><style>" +
                                "table.blueTable {  border: 1px solid #1C6EA4;  background-color: #EEEEEE;  width: 100%;  text-align: left;  border-collapse: collapse;}" +
                                "table.blueTable td, table.blueTable th {  border: 1px solid #AAAAAA;  padding: 3px 2px;}" +
                                "table.blueTable tbody td {font - size: 13px;}" +
                                "table.blueTable tr:nth-child(even) { background: #D0E4F5;}" +
                                "table.blueTable thead {  background: #1C6EA4;  background: -moz-linear-gradient(top, #5592bb 0%, #327cad 66%, #1C6EA4 100%);  background: -webkit-linear-gradient(top, #5592bb 0%, #327cad 66%, #1C6EA4 100%);  background: linear-gradient(to bottom, #5592bb 0%, #327cad 66%, #1C6EA4 100%);  border-bottom: 2px solid #444444;}" +
                                "table.blueTable thead th {  font-size: 15px;  font-weight: bold;  color: #FFFFFF;  border-left: 2px solid #D0E4F5;}" +
                                "table.blueTable thead th:first-child { border - left: none;}" +
                                ".kanan { text-align:right;}" +
                                ".tengah { text-align:center;}" +
                           "</style></head>" +
                           $"<body>{body_email}</body>" +
                           "</html>";
                            if (File.Exists(cfg.EmailBody))
                            {
                                try
                                {
                                    File.WriteAllText(cfg.EmailBody, string.Empty);
                                    File.WriteAllText(cfg.EmailBody, template);

                                    string readExecMail = string.Empty;
                                    using (StreamReader readExec = new StreamReader(cfg.EmailExecute))
                                    {
                                        readExecMail = readExec.ReadToEnd();
                                    }

                                    readExecMail = readExecMail.Replace("$$EMAILSUBJECT$$", subject);
                                    readExecMail = readExecMail.Replace("$$ATTACHMENT$$", string.Empty);

                                    string emailConfigSender = Path.GetDirectoryName(cfg.EmailBody);
                                    string emailBodyName = $"{Path.GetFileNameWithoutExtension(cfg.EmailBody)}-recipient.sql";
                                    string emailSender = Path.Combine(emailConfigSender, emailBodyName);
                                    if (!File.Exists(emailSender)) File.Create(emailSender);
                                    string readSender = string.Empty;
                                    using (StreamReader readExec = new StreamReader(cfg.EmailTo))
                                    {
                                        readSender = readExec.ReadToEnd();
                                    }
                                    File.WriteAllText(emailSender, readSender);
                                    var exec = await DBHelper.ExecuteQuery(dbconn_main, readExecMail);
                                    if (exec.Key)
                                    {
                                        foreach (var x in readDirExtractCsv)
                                        {
                                            if (Directory.Exists(x)) Directory.Delete(x, true);
                                        }

                                        var readZip = Directory.GetFiles(cfg.CsvInbound).ToList();
                                        foreach (var f in readZip)
                                        {
                                            if (File.Exists(f)) File.Delete(f);
                                        }
                                    }

                                    _log.Info($"Send Mail:{subject}");
                                }
                                catch (Exception e)
                                {
                                    _log.Error($"Error Send Mail : {e.Message}");
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception e)
            {
                _log.Error(e.Message);
            }
        }

        public async Task ProcessTransaction(ArgumentModel cfg, string sessionId)
        {
            try
            {
                List<ConnectionArea> dbconn_main = new List<ConnectionArea>();
                string filename_job = string.Empty;
                long number_job = 0;

                if (File.Exists(cfg.DBConnectionMain))
                {
                    dbconn_main = FileHelper.ReadFileToObject<ConnectionArea>(cfg.DBConnectionMain, ',');
                }

                List<string> dbconn = new List<string>();
                if (File.Exists(cfg.DBConnection))
                {
                    using (FileStream fs = new FileStream(cfg.DBConnection, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                    using (StreamReader sr = new StreamReader(fs))
                    {
                        dbconn = sr.ReadToEnd().Split(Environment.NewLine.ToCharArray(), StringSplitOptions.RemoveEmptyEntries).ToList();
                    }
                }

                DataTable tblErrors = new DataTable();
                tblErrors.Columns.Add("area_code", typeof(string));
                tblErrors.Columns.Add("file_name", typeof(string));
                tblErrors.Columns.Add("exec_start", typeof(DateTime));
                tblErrors.Columns.Add("exec_end", typeof(DateTime));
                tblErrors.Columns.Add("msg", typeof(string));

                var readDirExtractCsv = Directory.GetDirectories(cfg.CsvInbound).ToList();
                if (readDirExtractCsv.Count() > 0)
                {
                    foreach (var dirIn in readDirExtractCsv)
                    {
                        bool isJobError = false;
                        filename_job = Path.GetFileName(dirIn).Replace("_tempfile", ".zip");
                        var c_file = filename_job.Split('_');
                        long numb = Convert.ToInt64(c_file[c_file.Length - 2]);
                        number_job = numb;

                        string fName = Path.GetFileName(dirIn);

                        DataTable soRawData = new DataTable();
                        DataTable soProductRawData = new DataTable();
                        DataTable soMovementRawData = new DataTable();
                        DataTable soMovementProductRawData = new DataTable();
                        DataTable soInvoiceRawData = new DataTable();
                        DataTable soInvoiceProductRawData = new DataTable();
                        DataTable paymentRawData = new DataTable();
                        DataTable invoicePaymentRawData = new DataTable();
                        DataTable invoiceCreditNoteRawData = new DataTable();

                        DataTable poRawData = new DataTable();
                        DataTable poProductRawData = new DataTable();
                        DataTable poMovementRawData = new DataTable();
                        DataTable poCreditNoteRawData = new DataTable();
                        DataTable poCreditNoteProductRawData = new DataTable();

                        List<string> dataSOList = new List<string>();

                        var readInboundFile = Directory.GetFiles(dirIn, "*.csv").OrderBy(x => x).ToList();

                        string pattern_salesorder = @"^so_(\d+)_(\d{14})$";
                        Regex regex_salesorder = new Regex(pattern_salesorder);

                        string pattern_salesorderproduct = @"^so_product_(\d+)_(\d{14})$";
                        Regex regex_salesorderproduct = new Regex(pattern_salesorderproduct);

                        string pattern_salesordermovement = @"^so_movement_(\d+)_(\d{14})$";
                        Regex regex_salesordermovement = new Regex(pattern_salesordermovement);

                        string pattern_salesordermovementproduct = @"^so_movement_product_(\d+)_(\d{14})$";
                        Regex regex_salesordermovementproduct = new Regex(pattern_salesordermovementproduct);

                        string pattern_salesorderinvoice = @"^so_invoice_(\d+)_(\d{14})$";
                        Regex regex_salesorderinvoice = new Regex(pattern_salesorderinvoice);

                        string pattern_salesorderinvoiceproduct = @"^so_invoice_product_(\d+)_(\d{14})$";
                        Regex regex_salesorderinvoiceproduct = new Regex(pattern_salesorderinvoiceproduct);

                        string pattern_payment = @"^payment_(\d+)_(\d{14})$";
                        Regex regex_payment = new Regex(pattern_payment);

                        string pattern_invoicepayment = @"^invoice_payment_(\d+)_(\d{14})$";
                        Regex regex_invoicepayment = new Regex(pattern_invoicepayment);

                        string pattern_invoicecreditnote = @"^invoice_credit_note_(\d+)_(\d{14})$";
                        Regex regex_invoicecreditnote = new Regex(pattern_invoicecreditnote);

                        string pattern_poProduct = @"^po_product_(\d+)_(\d{14})$";
                        Regex regex_poProduct = new Regex(pattern_poProduct);

                        string pattern_po = @"^po_(\d+)_(\d{14})$";
                        Regex regex_po = new Regex(pattern_po);

                        string pattern_poMovement = @"^po_movement_(\d+)_(\d{14})$";
                        Regex regex_poMovement = new Regex(pattern_poMovement);

                        string pattern_poCreditNote = @"^po_credit_note_(\d+)_(\d{14})$";
                        Regex regex_poCreditNote = new Regex(pattern_poCreditNote);

                        string pattern_poCreditNoteProduct = @"^po_credit_note_product_(\d+)_(\d{14})$";
                        Regex regex_poCreditNoteProduct = new Regex(pattern_poCreditNoteProduct);

                        _log.Info($"----------------------READ FILE ZIP {filename_job}---------------------");

                        #region read each file csv

                        foreach (var sfile in readInboundFile)
                        {
                            string fileName = Path.GetFileName(sfile);
                            string fname = Path.GetFileNameWithoutExtension(sfile);

                            try
                            {
                                #region salesorder

                                Match match_salesorder = regex_salesorder.Match(fname);
                                if (match_salesorder.Success)
                                {
                                    List<string> dataSO = FileHelper.ReadFile(sfile);
                                    soRawData = DBHelper.ConvertListToDataTable<SalesOrderCsv>(dataSO, true, number_job, filename_job);
                                    continue;
                                }

                                #endregion salesorder

                                #region salesorder product

                                Match match_salesorderproduct = regex_salesorderproduct.Match(fname);
                                if (match_salesorderproduct.Success)
                                {
                                    List<string> dataSOProduct = FileHelper.ReadFile(sfile);
                                    soProductRawData = DBHelper.ConvertListToDataTable<SalesOrderProductCsv>(dataSOProduct, false, number_job, filename_job);
                                    continue;
                                }

                                #endregion salesorder product

                                #region salesorder movement

                                Match match_salesordermovement = regex_salesordermovement.Match(fname);
                                if (match_salesordermovement.Success)
                                {
                                    List<string> dataSOMovement = FileHelper.ReadFile(sfile);
                                    soMovementRawData = DBHelper.ConvertListToDataTable<SalesOrderMovementCsv>(dataSOMovement, false, number_job, filename_job);
                                    continue;
                                }

                                #endregion salesorder movement

                                #region salesorder movement product

                                Match match_salesordermovementproduct = regex_salesordermovementproduct.Match(fname);
                                if (match_salesordermovementproduct.Success)
                                {
                                    List<string> dataSOMovementProduct = FileHelper.ReadFile(sfile);
                                    soMovementProductRawData = DBHelper.ConvertListToDataTable<SalesOrderMovementProductCsv>(dataSOMovementProduct, false, number_job, filename_job);
                                    continue;
                                }

                                #endregion salesorder movement product

                                #region salesorder invoice

                                Match match_salesorderinvoice = regex_salesorderinvoice.Match(fname);
                                if (match_salesorderinvoice.Success)
                                {
                                    List<string> dataSOInvoice = FileHelper.ReadFile(sfile);
                                    soInvoiceRawData = DBHelper.ConvertListToDataTable<SalesOrderInvoiceCsv>(dataSOInvoice, false, number_job, filename_job);
                                    continue;
                                }

                                #endregion salesorder invoice

                                #region salesorder invoice product

                                Match match_salesorderinvoiceproduct = regex_salesorderinvoiceproduct.Match(fname);
                                if (match_salesorderinvoiceproduct.Success)
                                {
                                    List<string> dataSOInvoiceProduct = FileHelper.ReadFile(sfile);
                                    soInvoiceProductRawData = DBHelper.ConvertListToDataTable<SalesOrderInvoiceProductCsv>(dataSOInvoiceProduct, false, number_job, filename_job);
                                    continue;
                                }

                                #endregion salesorder invoice product

                                #region payment

                                Match match_payment = regex_payment.Match(fname);
                                if (match_payment.Success)
                                {
                                    List<string> dataPayment = FileHelper.ReadFile(sfile);
                                    paymentRawData = DBHelper.ConvertListToDataTable<PaymentCsv>(dataPayment, false, number_job, filename_job);
                                    continue;
                                }

                                #endregion payment

                                #region invoice payment

                                Match match_invoicepayment = regex_invoicepayment.Match(fname);
                                if (match_invoicepayment.Success)
                                {
                                    List<string> dataInvoicePayment = FileHelper.ReadFile(sfile);
                                    invoicePaymentRawData = DBHelper.ConvertListToDataTable<InvoicePaymentCsv>(dataInvoicePayment, false, number_job, filename_job);
                                    continue;
                                }

                                #endregion invoice payment

                                #region invoice credit note

                                Match match_invoicecreditnote = regex_invoicecreditnote.Match(fname);
                                if (match_invoicecreditnote.Success)
                                {
                                    List<string> dataInvoiceCreditNote = FileHelper.ReadFile(sfile);
                                    invoiceCreditNoteRawData = DBHelper.ConvertListToDataTable<InvoiceCreditNoteCsv>(dataInvoiceCreditNote, false, number_job, filename_job);
                                    continue;
                                }

                                #endregion invoice credit note

                                #region purchase order

                                Match match_po = regex_po.Match(fname);
                                if (match_po.Success)
                                {
                                    List<string> dataPO = FileHelper.ReadFile(sfile);
                                    poRawData = DBHelper.ConvertListToDataTable<PurchaseOrderCsv>(dataPO, false, number_job, filename_job);
                                    continue;
                                }

                                #endregion purchase order

                                #region purchase order product

                                Match match_poProduct = regex_poProduct.Match(fname);
                                if (match_poProduct.Success)
                                {
                                    List<string> dataPOProduct = FileHelper.ReadFile(sfile);
                                    poProductRawData = DBHelper.ConvertListToDataTable<PurchaseOrderProductCsv>(dataPOProduct, false, number_job, filename_job);
                                    continue;
                                }

                                #endregion purchase order product

                                #region purchase movement

                                Match match_poMovement = regex_poMovement.Match(fname);
                                if (match_poMovement.Success)
                                {
                                    List<string> dataPOMovement = FileHelper.ReadFile(sfile);
                                    poMovementRawData = DBHelper.ConvertListToDataTable<PurchaseOrderMovementCsv>(dataPOMovement, false, number_job, filename_job);
                                    continue;
                                }

                                #endregion purchase movement

                                #region purchase order credit note

                                Match match_poCreditNote = regex_poCreditNote.Match(fname);
                                if (match_poCreditNote.Success)
                                {
                                    List<string> dataCreditNote = FileHelper.ReadFile(sfile);
                                    poCreditNoteRawData = DBHelper.ConvertListToDataTable<PurchaseOrderCreditNoteCsv>(dataCreditNote, false, number_job, filename_job);
                                    continue;
                                }

                                #endregion purchase order credit note

                                #region purchase order credit note product

                                Match match_poCreditNoteProduct = regex_poCreditNoteProduct.Match(fname);
                                if (match_poCreditNoteProduct.Success)
                                {
                                    List<string> dataCreditNoteProduct = FileHelper.ReadFile(sfile);
                                    poCreditNoteProductRawData = DBHelper.ConvertListToDataTable<PurchaseOrderCreditNoteProductioCsv>(dataCreditNoteProduct, false, number_job, filename_job);
                                    continue;
                                }

                                #endregion purchase order credit note product
                            }
                            catch (Exception e)
                            {
                                _log.Error($"Error read csv.{fileName}-{e.Message}");
                            }
                        }

                        #endregion read each file csv

                        #region truncate temporary table
                        foreach (var d in dbconn_main.GroupBy(x => x.server_name))
                        {
                            string dbmain = d.FirstOrDefault().db_connection;

                            string truncate_SalesOrderRaw = "TRUNCATE TABLE ISMSINTDB_ID.dbo.iSMSBV1_SalesOrderRaw";
                            await DBHelper.ExecuteQuery(dbmain, truncate_SalesOrderRaw);

                            string truncate_SalesOrderProductRaw = "TRUNCATE TABLE ISMSINTDB_ID.dbo.iSMSBV1_SalesOrderProductRaw";
                            await DBHelper.ExecuteQuery(dbmain, truncate_SalesOrderProductRaw);

                            string truncate_SalesOrderMovementRaw = "TRUNCATE TABLE ISMSINTDB_ID.dbo.iSMSBV1_SalesOrderMovementRaw";
                            await DBHelper.ExecuteQuery(dbmain, truncate_SalesOrderMovementRaw);

                            string truncate_SalesOrderMovementProductRaw = "TRUNCATE TABLE ISMSINTDB_ID.dbo.iSMSBV1_SalesOrderMovementProductRaw";
                            await DBHelper.ExecuteQuery(dbmain, truncate_SalesOrderMovementProductRaw);

                            string truncate_SalesOrderInvoiceRaw = "TRUNCATE TABLE ISMSINTDB_ID.dbo.iSMSBV1_SalesOrderInvoiceRaw";
                            await DBHelper.ExecuteQuery(dbmain, truncate_SalesOrderInvoiceRaw);

                            string truncate_SalesOrderInvoiceProductRaw = "TRUNCATE TABLE ISMSINTDB_ID.dbo.iSMSBV1_SalesOrderInvoiceProductRaw";
                            await DBHelper.ExecuteQuery(dbmain, truncate_SalesOrderInvoiceProductRaw);

                            string truncate_PaymentRaw = "TRUNCATE TABLE ISMSINTDB_ID.dbo.iSMSBV1_PaymentRaw";
                            await DBHelper.ExecuteQuery(dbmain, truncate_PaymentRaw);

                            string truncate_invoicePaymentRaw = "TRUNCATE TABLE ISMSINTDB_ID.dbo.iSMSBV1_InvoicePaymentRaw";
                            await DBHelper.ExecuteQuery(dbmain, truncate_invoicePaymentRaw);

                            string truncate_invoiceCNRaw = "TRUNCATE TABLE ISMSINTDB_ID.dbo.iSMSBV1_InvoiceCreditNoteRaw";
                            await DBHelper.ExecuteQuery(dbmain, truncate_invoiceCNRaw);

                            string truncate_poRaw = "TRUNCATE TABLE ISMSINTDB_ID.dbo.iSMSBV1_PurchaseOrderRaw";
                            await DBHelper.ExecuteQuery(dbmain, truncate_poRaw);

                            string truncate_poProductRaw = "TRUNCATE TABLE ISMSINTDB_ID.dbo.iSMSBV1_PurchaseOrderProductRaw";
                            await DBHelper.ExecuteQuery(dbmain, truncate_poProductRaw);

                            string truncate_poMovementRaw = "TRUNCATE TABLE ISMSINTDB_ID.dbo.iSMSBV1_PurchaseOrderMovementRaw";
                            await DBHelper.ExecuteQuery(dbmain, truncate_poMovementRaw);

                            string truncate_poCreditRaw = "TRUNCATE TABLE ISMSINTDB_ID.dbo.iSMSBV1_PurchaseOrderCreditNoteRaw";
                            await DBHelper.ExecuteQuery(dbmain, truncate_poCreditRaw);

                            string truncate_poCreditNoteProductRaw = "TRUNCATE TABLE ISMSINTDB_ID.dbo.iSMSBV1_PurchaseOrderCreditNoteProductRaw";
                            await DBHelper.ExecuteQuery(dbmain, truncate_poCreditNoteProductRaw);
                        }
                        #endregion

                        #region process each file zip

                        foreach (var db_main in dbconn_main.ToList())
                        {
                            string dbmain = db_main.db_connection;
                            #region truncate table temporary & insert csv


                            #region 1. insert csv sales order
                            string tmpTblSO = "ISMSINTDB_ID.dbo.iSMSBV1_SalesOrderRaw";
                            DataTable soRawData_area = soRawData.Copy();
                            for (int i = soRawData_area.Rows.Count - 1; i >= 0; i--)
                            {
                                string area = soRawData_area.Rows[i]["area_code"].ToString();
                                if (area.Substring(area.Length - 3).ToLower() != db_main.area_code.ToLower())
                                {
                                    soRawData_area.Rows.RemoveAt(i);
                                }
                            }
                            if (soRawData_area.Rows.Count > 0)
                            {
                                await DBHelper.BulkInsert(dbmain, soRawData_area, tmpTblSO);
                                _log.Info($"1. insert csv sales order :{db_main.area_code}. total data {soRawData_area.Rows.Count.ToString("N0")}");
                            }

                            #endregion

                            #region 2. insert csv sales order product
                            string tmpTblSOProduct = "ISMSINTDB_ID.dbo.iSMSBV1_SalesOrderProductRaw";
                            DataTable soProductRawData_area = soProductRawData.Copy();
                            for (int i = soProductRawData_area.Rows.Count - 1; i >= 0; i--)
                            {
                                string area = soProductRawData_area.Rows[i]["ayo_so_code"].ToString();
                                string area2 = soProductRawData_area.Rows[i]["sales_order_code"].ToString();
                                if (!string.IsNullOrEmpty(area))
                                {
                                    if (area.ToLower().Substring(1, 3) != db_main.area_code.ToLower())
                                    {
                                        soProductRawData_area.Rows.RemoveAt(i);
                                    }
                                }
                                else if (!string.IsNullOrEmpty(area2))
                                {
                                    if (area2.ToLower().Substring(0, 3) != db_main.area_code.ToLower())
                                    {
                                        soProductRawData_area.Rows.RemoveAt(i);
                                    }
                                }
                            }
                            if (soProductRawData_area.Rows.Count > 0)
                            {
                                await DBHelper.BulkInsert(dbmain, soProductRawData_area, tmpTblSOProduct);
                                _log.Info($"2. insert csv sales order product {db_main.area_code}. total data {soProductRawData_area.Rows.Count.ToString("N0")}");
                            }

                            #endregion

                            #region 3. insert csv sales order movement
                            string number_ofjob = number_job.ToString();
                            int rowCount = soMovementRawData.Rows.Count;
                            for (int i = 0; i < rowCount; i++)
                            {
                                soMovementRawData.Rows[i]["csv_filename"] = filename_job;
                                soMovementRawData.Rows[i]["file_sequence"] = number_ofjob;
                            }

                            DataTable soMovementRawData_area = soMovementRawData.Copy();
                            for (int i = soMovementRawData_area.Rows.Count - 1; i >= 0; i--)
                            {
                                string area = soMovementRawData_area.Rows[i]["ayo_so_code"].ToString();
                                string area2 = soMovementRawData_area.Rows[i]["sales_order_code"].ToString();
                                if (!string.IsNullOrEmpty(area))
                                {
                                    if (area.ToLower().Substring(1, 3) != db_main.area_code.ToLower())
                                    {
                                        soMovementRawData_area.Rows.RemoveAt(i);
                                    }
                                }
                                else if (!string.IsNullOrEmpty(area2))
                                {
                                    if (area2.ToLower().Substring(0, 3) != db_main.area_code.ToLower())
                                    {
                                        soMovementRawData_area.Rows.RemoveAt(i);
                                    }
                                }
                            }

                            string tmpTblSOMovement = "ISMSINTDB_ID.dbo.iSMSBV1_SalesOrderMovementRaw";
                            if (soMovementRawData_area.Rows.Count > 0)
                            {
                                await DBHelper.BulkInsert(dbmain, soMovementRawData_area, tmpTblSOMovement);
                                _log.Info($"3. insert csv sales order movement :{db_main.area_code}. total data {soMovementRawData_area.Rows.Count.ToString("N0")}");
                            }

                            #endregion

                            #region 4. insert csv sales order movement product
                            DataTable soMovementProductRawData_area = soMovementProductRawData.Copy();
                            for (int i = soMovementProductRawData_area.Rows.Count - 1; i >= 0; i--)
                            {
                                string area = soMovementProductRawData_area.Rows[i]["ayo_so_code"].ToString();
                                string area2 = soMovementProductRawData_area.Rows[i]["sales_order_code"].ToString();
                                if (!string.IsNullOrEmpty(area))
                                {
                                    if (area.ToLower().Substring(1, 3) != db_main.area_code.ToLower())
                                    {
                                        soMovementProductRawData_area.Rows.RemoveAt(i);
                                    }
                                }
                                else if (!string.IsNullOrEmpty(area2))
                                {
                                    if (area2.ToLower().Substring(0, 3) != db_main.area_code.ToLower())
                                    {
                                        soMovementProductRawData_area.Rows.RemoveAt(i);
                                    }
                                }
                            }
                            string tmpTblSOMovementProduct = "ISMSINTDB_ID.dbo.iSMSBV1_SalesOrderMovementProductRaw";
                            if (soMovementProductRawData_area.Rows.Count > 0)
                            {
                                await DBHelper.BulkInsert(dbmain, soMovementProductRawData_area, tmpTblSOMovementProduct);
                                _log.Info($"4. insert csv sales order movement product :{db_main.area_code}. total data {soMovementProductRawData_area.Rows.Count.ToString("N0")}");
                            }

                            #endregion

                            #region 5. insert csv sales order invoice
                            int rowCountInv = soInvoiceRawData.Rows.Count;
                            for (int i = 0; i < rowCountInv; i++)
                            {
                                soInvoiceRawData.Rows[i]["csv_filename"] = filename_job;
                                soInvoiceRawData.Rows[i]["file_sequence"] = number_ofjob;
                            }

                            DataTable soInvoiceRawData_area = soInvoiceRawData.Copy();
                            for (int i = soInvoiceRawData_area.Rows.Count - 1; i >= 0; i--)
                            {
                                string area = soInvoiceRawData_area.Rows[i]["ayo_so_code"].ToString();
                                string area2 = soInvoiceRawData_area.Rows[i]["sales_order_code"].ToString();
                                if (!string.IsNullOrEmpty(area))
                                {
                                    if (area.ToLower().Substring(1, 3) != db_main.area_code.ToLower())
                                    {
                                        soInvoiceRawData_area.Rows.RemoveAt(i);
                                    }
                                }
                                else if (!string.IsNullOrEmpty(area2))
                                {
                                    if (area2.ToLower().Substring(0, 3) != db_main.area_code.ToLower())
                                    {
                                        soInvoiceRawData_area.Rows.RemoveAt(i);
                                    }
                                }
                            }
                            string tmpTblSOInvoice = "ISMSINTDB_ID.dbo.iSMSBV1_SalesOrderInvoiceRaw";
                            if (soInvoiceRawData_area.Rows.Count > 0)
                            {
                                await DBHelper.BulkInsert(dbmain, soInvoiceRawData_area, tmpTblSOInvoice);
                                _log.Info($"5. insert csv sales order invoice :{db_main.area_code}. total data {soInvoiceRawData_area.Rows.Count.ToString("N0")}");
                            }

                            #endregion

                            #region 6. insert csv sales order invoice product
                            DataTable soInvoiceProductRawData_area = soInvoiceProductRawData.Copy();
                            for (int i = soInvoiceProductRawData_area.Rows.Count - 1; i >= 0; i--)
                            {
                                string area = soInvoiceProductRawData_area.Rows[i]["ayo_so_code"].ToString();
                                string area2 = soInvoiceProductRawData_area.Rows[i]["sales_order_code"].ToString();
                                if (!string.IsNullOrEmpty(area))
                                {
                                    if (area.ToLower().Substring(1, 3) != db_main.area_code.ToLower())
                                    {
                                        soInvoiceProductRawData_area.Rows.RemoveAt(i);
                                    }
                                }
                                else if (!string.IsNullOrEmpty(area2))
                                {
                                    if (area2.ToLower().Substring(0, 3) != db_main.area_code.ToLower())
                                    {
                                        soInvoiceProductRawData_area.Rows.RemoveAt(i);
                                    }
                                }
                            }
                            string tmpTblSOInvoiceProduct = "ISMSINTDB_ID.dbo.iSMSBV1_SalesOrderInvoiceProductRaw";
                            if (soInvoiceProductRawData_area.Rows.Count > 0)
                            {
                                await DBHelper.BulkInsert(dbmain, soInvoiceProductRawData_area, tmpTblSOInvoiceProduct);
                                _log.Info($"6. insert csv sales order invoice product :{db_main.area_code}. total data {soInvoiceProductRawData_area.Rows.Count.ToString("N0")}");
                            }

                            #endregion

                            #region 7. insert csv payment
                            int rowCountPayment = paymentRawData.Rows.Count;
                            for (int i = 0; i < rowCountPayment; i++)
                            {
                                paymentRawData.Rows[i]["csv_filename"] = filename_job;
                                paymentRawData.Rows[i]["file_sequence"] = number_ofjob;
                            }

                            DataTable paymentRawData_area = paymentRawData.Copy();
                            for (int i = paymentRawData_area.Rows.Count - 1; i >= 0; i--)
                            {
                                string area = paymentRawData_area.Rows[i]["area_code"].ToString();
                                if (!string.IsNullOrEmpty(area))
                                {
                                    if (area.ToLower().Substring(area.Length - 3) != db_main.area_code.ToLower())
                                    {
                                        paymentRawData_area.Rows.RemoveAt(i);
                                    }
                                }
                            }
                            string tmpTblSOPayment = "ISMSINTDB_ID.dbo.iSMSBV1_PaymentRaw";
                            if (paymentRawData_area.Rows.Count > 0)
                            {
                                await DBHelper.BulkInsert(dbmain, paymentRawData_area, tmpTblSOPayment);
                                _log.Info($"7. insert csv payment :{db_main.area_code}. total data {paymentRawData_area.Rows.Count.ToString("N0")}");
                            }

                            #endregion

                            #region 8. insert csv invoice payment
                            int rowCountInvPayment = invoicePaymentRawData.Rows.Count;
                            for (int i = 0; i < rowCountInvPayment; i++)
                            {
                                invoicePaymentRawData.Rows[i]["csv_filename"] = filename_job;
                                invoicePaymentRawData.Rows[i]["file_sequence"] = number_ofjob;
                            }
                            DataTable invoicePaymentRawData_area = invoicePaymentRawData.Copy();
                            for (int i = invoicePaymentRawData_area.Rows.Count - 1; i >= 0; i--)
                            {
                                string area = invoicePaymentRawData_area.Rows[i]["ayo_invoice_code"].ToString();
                                string area2 = invoicePaymentRawData_area.Rows[i]["invoice_code"].ToString();
                                if (!string.IsNullOrEmpty(area))
                                {
                                    if (area.ToLower().Substring(1, 3) != db_main.area_code.ToLower())
                                    {
                                        invoicePaymentRawData_area.Rows.RemoveAt(i);
                                    }
                                }
                                else if (!string.IsNullOrEmpty(area2))
                                {
                                    if (area2.ToLower().Substring(0, 3) != db_main.area_code.ToLower())
                                    {
                                        invoicePaymentRawData_area.Rows.RemoveAt(i);
                                    }
                                }
                            }
                            string tmpTblSOInvoicePayment = "ISMSINTDB_ID.dbo.iSMSBV1_InvoicePaymentRaw";
                            if (invoicePaymentRawData_area.Rows.Count > 0)
                            {
                                await DBHelper.BulkInsert(dbmain, invoicePaymentRawData_area, tmpTblSOInvoicePayment);
                                _log.Info($"8. insert csv invoice payment :{db_main.area_code}. total data {invoicePaymentRawData_area.Rows.Count.ToString("N0")}");
                            }

                            #endregion

                            #region 9. insert csv invoice credit note
                            int rowCountInvCN = invoiceCreditNoteRawData.Rows.Count;
                            for (int i = 0; i < rowCountInvCN; i++)
                            {
                                invoiceCreditNoteRawData.Rows[i]["csv_filename"] = filename_job;
                                invoiceCreditNoteRawData.Rows[i]["file_sequence"] = number_ofjob;
                            }

                            DataTable invoiceCreditNoteRawData_area = invoiceCreditNoteRawData.Copy();
                            for (int i = invoiceCreditNoteRawData_area.Rows.Count - 1; i >= 0; i--)
                            {
                                string area = invoiceCreditNoteRawData_area.Rows[i]["ayo_invoice_code"].ToString();
                                string area2 = invoiceCreditNoteRawData_area.Rows[i]["invoice_code"].ToString();
                                if (!string.IsNullOrEmpty(area))
                                {
                                    if (area.ToLower().Substring(1, 3) != db_main.area_code.ToLower())
                                    {
                                        invoiceCreditNoteRawData_area.Rows.RemoveAt(i);
                                    }
                                }
                                else if (!string.IsNullOrEmpty(area2))
                                {
                                    if (area2.ToLower().Substring(0, 3) != db_main.area_code.ToLower())
                                    {
                                        invoiceCreditNoteRawData_area.Rows.RemoveAt(i);
                                    }
                                }
                            }

                            string tmpTblSOInvoiceCN = "ISMSINTDB_ID.dbo.iSMSBV1_InvoiceCreditNoteRaw";
                            if (invoiceCreditNoteRawData_area.Rows.Count > 0)
                            {
                                await DBHelper.BulkInsert(dbmain, invoiceCreditNoteRawData_area, tmpTblSOInvoiceCN);
                                _log.Info($"9. insert csv invoice credit note {db_main.area_code}. total data {invoiceCreditNoteRawData_area.Rows.Count.ToString("N0")}");
                            }

                            #endregion

                            #region 10. insert csv purchase order
                            int rowCountPO = poRawData.Rows.Count;
                            for (int i = 0; i < rowCountPO; i++)
                            {
                                poRawData.Rows[i]["csv_filename"] = filename_job;
                                poRawData.Rows[i]["file_sequence"] = number_ofjob;
                            }

                            DataTable poRawData_area = poRawData.Copy();
                            for (int i = poRawData_area.Rows.Count - 1; i >= 0; i--)
                            {
                                string area = poRawData_area.Rows[i]["area_code"].ToString();
                                if (!string.IsNullOrEmpty(area))
                                {
                                    if (area.ToLower().Substring(area.Length - 3) != db_main.area_code.ToLower())
                                    {
                                        poRawData_area.Rows.RemoveAt(i);
                                    }
                                }
                            }

                            string tmpTblPO = "ISMSINTDB_ID.dbo.iSMSBV1_PurchaseOrderRaw";
                            if (poRawData_area.Rows.Count > 0)
                            {
                                await DBHelper.BulkInsert(dbmain, poRawData_area, tmpTblPO);
                                _log.Info($"10. insert csv purchase order {db_main.area_code}. total data {poRawData_area.Rows.Count.ToString("N0")}");
                            }

                            #endregion

                            #region 11. insert csv purchase order product
                            DataTable poProductRawData_area = poProductRawData.Copy();
                            for (int i = poProductRawData_area.Rows.Count - 1; i >= 0; i--)
                            {
                                string area = poProductRawData_area.Rows[i]["ayo_po_code"].ToString();
                                string area2 = poProductRawData_area.Rows[i]["purchase_order_code"].ToString();
                                if (!string.IsNullOrEmpty(area))
                                {
                                    if (area.ToLower().Substring(1, 3) != db_main.area_code.ToLower())
                                    {
                                        poProductRawData_area.Rows.RemoveAt(i);
                                    }
                                }
                                else if (!string.IsNullOrEmpty(area2))
                                {
                                    if (area2.ToLower().Substring(0, 3) != db_main.area_code.ToLower())
                                    {
                                        poProductRawData_area.Rows.RemoveAt(i);
                                    }
                                }
                            }

                            string tmpTblPOProduct = "ISMSINTDB_ID.dbo.iSMSBV1_PurchaseOrderProductRaw";
                            if (poProductRawData_area.Rows.Count > 0)
                            {
                                await DBHelper.BulkInsert(dbmain, poProductRawData_area, tmpTblPOProduct);
                                _log.Info($"11. insert csv purchase order product {db_main.area_code}. total data {poProductRawData_area.Rows.Count.ToString("N0")}");
                            }

                            #endregion

                            #region 12. insert csv purchase order movement
                            int rowCountPOMovement = poMovementRawData.Rows.Count;
                            for (int i = 0; i < rowCountPOMovement; i++)
                            {
                                poMovementRawData.Rows[i]["csv_filename"] = filename_job;
                                poMovementRawData.Rows[i]["file_sequence"] = number_ofjob;
                            }

                            DataTable poMovementRawData_area = poMovementRawData.Copy();
                            for (int i = poMovementRawData_area.Rows.Count - 1; i >= 0; i--)
                            {
                                string area = poMovementRawData_area.Rows[i]["ayo_po_code"].ToString();
                                string area2 = poMovementRawData_area.Rows[i]["purchase_order_code"].ToString();
                                if (!string.IsNullOrEmpty(area))
                                {
                                    if (area.ToLower().Substring(1, 3) != db_main.area_code.ToLower())
                                    {
                                        poMovementRawData_area.Rows.RemoveAt(i);
                                    }
                                }
                                else if (!string.IsNullOrEmpty(area2))
                                {
                                    if (area2.ToLower().Substring(0, 3) != db_main.area_code.ToLower())
                                    {
                                        poMovementRawData_area.Rows.RemoveAt(i);
                                    }
                                }
                            }

                            string tmpTblPOMovement = "ISMSINTDB_ID.dbo.iSMSBV1_PurchaseOrderMovementRaw";
                            if (poMovementRawData_area.Rows.Count > 0)
                            {
                                await DBHelper.BulkInsert(dbmain, poMovementRawData_area, tmpTblPOMovement);
                                _log.Info($"12. insert csv purchase order movement {db_main.area_code}. total data {poMovementRawData_area.Rows.Count.ToString("N0")}");
                            }

                            #endregion

                            #region 13. insert csv purchase order credit note
                            int rowCountPOCreditNote = poCreditNoteRawData.Rows.Count;
                            for (int i = 0; i < rowCountPOCreditNote; i++)
                            {
                                poCreditNoteRawData.Rows[i]["csv_filename"] = filename_job;
                                poCreditNoteRawData.Rows[i]["file_sequence"] = number_ofjob;
                            }

                            DataTable poCreditNoteRawData_area = poCreditNoteRawData.Copy();
                            for (int i = poCreditNoteRawData_area.Rows.Count - 1; i >= 0; i--)
                            {
                                string area = poCreditNoteRawData_area.Rows[i]["ayo_po_code"].ToString();
                                string area2 = poCreditNoteRawData_area.Rows[i]["purchase_order_code"].ToString();
                                if (!string.IsNullOrEmpty(area))
                                {
                                    if (area.ToLower().Substring(1, 3) != db_main.area_code.ToLower())
                                    {
                                        poCreditNoteRawData_area.Rows.RemoveAt(i);
                                    }
                                }
                                else if (!string.IsNullOrEmpty(area2))
                                {
                                    if (area2.ToLower().Substring(0, 3) != db_main.area_code.ToLower())
                                    {
                                        poCreditNoteRawData_area.Rows.RemoveAt(i);
                                    }
                                }
                            }

                            string tmpTblPOCrditNoteRaw = "ISMSINTDB_ID.dbo.iSMSBV1_PurchaseOrderCreditNoteRaw";
                            if (poCreditNoteRawData_area.Rows.Count > 0)
                            {
                                await DBHelper.BulkInsert(dbmain, poCreditNoteRawData_area, tmpTblPOCrditNoteRaw);
                                _log.Info($"13. insert csv purchase order credit note {db_main.area_code}. total data {poCreditNoteRawData_area.Rows.Count.ToString("N0")}");
                            }

                            #endregion

                            #region 14. insert csv purchase order credit note product
                            DataTable poCreditNoteProductRawData_area = poCreditNoteProductRawData.Copy();
                            for (int i = poCreditNoteProductRawData_area.Rows.Count - 1; i >= 0; i--)
                            {
                                string area = poCreditNoteProductRawData_area.Rows[i]["ayo_po_code"].ToString();
                                string area2 = poCreditNoteProductRawData_area.Rows[i]["purchase_order_code"].ToString();
                                if (!string.IsNullOrEmpty(area))
                                {
                                    if (area.ToLower().Substring(1, 3) != db_main.area_code.ToLower())
                                    {
                                        poCreditNoteProductRawData_area.Rows.RemoveAt(i);
                                    }
                                }
                                else if (!string.IsNullOrEmpty(area2))
                                {
                                    if (area2.ToLower().Substring(0, 3) != db_main.area_code.ToLower())
                                    {
                                        poCreditNoteProductRawData_area.Rows.RemoveAt(i);
                                    }
                                }
                            }
                            string tmpTblPOCrditNoteProductRaw = "ISMSINTDB_ID.dbo.iSMSBV1_PurchaseOrderCreditNoteProductRaw";
                            if (poCreditNoteProductRawData_area.Rows.Count > 0)
                            {
                                await DBHelper.BulkInsert(dbmain, poCreditNoteProductRawData_area, tmpTblPOCrditNoteProductRaw);
                                _log.Info($"14. insert csv purchase order credit note product {db_main.area_code}. total data {poCreditNoteProductRawData_area.Rows.Count.ToString("N0")}");
                            }

                            #endregion

                            #endregion truncate table temporary & insert csv
                        }

                        #region process exec

                        if (soRawData.Rows.Count == 0 && soProductRawData.Rows.Count == 0 &&
                            soMovementRawData.Rows.Count == 0 && soMovementProductRawData.Rows.Count == 0 &&
                            soInvoiceRawData.Rows.Count == 0 && soInvoiceProductRawData.Rows.Count == 0 &&
                            paymentRawData.Rows.Count == 0 && poRawData.Rows.Count == 0 &&
                            poProductRawData.Rows.Count == 0 && poMovementRawData.Rows.Count == 0 && invoicePaymentRawData.Rows.Count == 0 &&
                            invoiceCreditNoteRawData.Rows.Count == 0)
                        {
                            _log.Info("No data found in each file");
                            //if (Directory.Exists(dirIn)) Directory.Delete(dirIn, true);
                        }
                        else
                        {
                            #region object mapper

                            var soObj = DBHelper.ConvertToListObject<SalesOrderCsv>(soRawData);
                            var soMovementObj = DBHelper.ConvertToListObject<SalesOrderMovementCsv>(soMovementRawData);
                            var soInvoiceObj = DBHelper.ConvertToListObject<SalesOrderInvoiceCsv>(soInvoiceRawData);
                            var paymentObj = DBHelper.ConvertToListObject<PaymentCsv>(paymentRawData);
                            var poObj = DBHelper.ConvertToListObject<PurchaseOrderCsv>(poRawData);
                            var poMovementObj = DBHelper.ConvertToListObject<PurchaseOrderMovementCsv>(poMovementRawData);
                            var creditnote = DBHelper.ConvertToListObject<PurchaseOrderCreditNoteCsv>(poCreditNoteRawData);

                            #endregion object mapper

                            string env = ConfigurationManager.AppSettings["Environment"].ToString();
                            string queryInbound = string.Empty;

                            foreach (var ctrans in dbconn)
                            {
                                try
                                {
                                    using (FileStream fs = new FileStream(cfg.FileQuery, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                                    using (StreamReader sr = new StreamReader(fs))
                                    {
                                        var get_query = sr.ReadToEnd().Split(Environment.NewLine.ToCharArray(), StringSplitOptions.RemoveEmptyEntries).ToList();
                                        var query_trans = string.Join("\n", get_query);

                                        string dbname = string.Empty;
                                        string areacode = string.Empty;

                                        Match match = Regex.Match(ctrans, @"Initial Catalog=([^;]+)");
                                        if (match.Success)
                                        {
                                            dbname = match.Groups[1].Value.ToLower();
                                            areacode = dbname.Replace("smsindonesia", "");
                                            areacode = areacode.Replace("prd", "");
                                            areacode = areacode.Replace("dev", "");
                                            areacode = areacode.Replace("bv1", "");
                                            areacode = areacode.Replace("qas", "");
                                            areacode = areacode.Replace("_", "");
                                            query_trans = query_trans.Replace("$$ENVIRONMENT$$", env);
                                            query_trans = query_trans.Replace("$$AREA_CODE$$", areacode);
                                            query_trans = query_trans.Replace("$$DB_NAME$$", dbname);
                                            query_trans = query_trans.Replace("$$FILE_NAME$$", filename_job);


                                            var checkSO = soObj.Find(x => x.area_code.Substring(x.area_code.Length - 3, 3).ToLower() == areacode);
                                            var checkSOMovement = soMovementObj.Find(x => x.sales_order_code.Substring(0, 3).ToLower() == areacode);
                                            var checkSOInvoice = soInvoiceObj.Find(x => x.invoice_legal_number.Substring(1, 3).ToLower() == areacode);
                                            var checkPayment = paymentObj.Find(x => x.receipt_legal_number.Substring(1, 3).ToLower() == areacode);
                                            var checkPO = poObj.Find(x => x.area_code.Substring(x.area_code.Length - 3, 3).ToLower() == areacode);
                                            var chckPOMOvement = poMovementObj.Find(x => x.purchase_order_code.Substring(0, 3).ToLower() == areacode);
                                            var checkPOCreditNote = creditnote.Find(x => x.credit_note_legal_number.Substring(1, 3).ToLower() == areacode);

                                            if (checkSO == null && checkSOMovement == null && checkSOInvoice == null && checkPayment == null
                                                && chckPOMOvement == null && checkPOCreditNote == null && checkPO == null)
                                            //if (checkSO == null && checkPO == null)
                                            {
                                                //_log.Info($"data not complete in file csv area : {areacode}. at least data on transaction: SO,SOMovement,SOInvoice,POMOvement,POCreditNote,PO");
                                            }
                                            else
                                            {
                                                #region exec to db
                                                var update_counter = string.Empty;
                                                using (FileStream fsqMain = new FileStream(cfg.FileQueryMain, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                                                using (StreamReader sr_c = new StreamReader(fsqMain))
                                                {
                                                    var get_c = sr_c.ReadToEnd().Split(Environment.NewLine.ToCharArray(), StringSplitOptions.RemoveEmptyEntries).ToList();
                                                    update_counter = string.Join("\n", get_c);
                                                }

                                                if (!string.IsNullOrEmpty(update_counter))
                                                {
                                                    await DBHelper.Execute(ctrans, update_counter);
                                                }

                                                var exec = await DBHelper.Execute(ctrans, query_trans);
                                                if (!exec.exec_success)
                                                {
                                                    isJobError = true;
                                                    execQueryStatus.Add(new S3DownloadResult() { status = false, filename = filename_job, message = exec.exec_msg, area = areacode });
                                                    ErrorJob.Add(new ErrorInboundModel()
                                                    {
                                                        ServerName = AppHelper.GetComputerName(),
                                                        AreaCode = areacode,
                                                        FileName = filename_job,
                                                        ErrorDate = DateTime.Now,
                                                        Message = exec.exec_msg
                                                    });
                                                    _log.Error($"Execute job inbound: {areacode}-{filename_job}-{exec.exec_msg}");
                                                }
                                                else if (exec.data.Rows.Count > 0)
                                                {
                                                    isJobError = true;
                                                    execQueryStatus.Add(new S3DownloadResult() { status = false, filename = filename_job, message = exec.data.Rows[0]["msg"].ToString(), area = areacode });
                                                    //tblErrors.Merge(exec.data);
                                                    ErrorJob.Add(new ErrorInboundModel()
                                                    {
                                                        ServerName = AppHelper.GetComputerName(),
                                                        AreaCode = areacode,
                                                        FileName = filename_job,
                                                        ErrorDate = DateTime.Now,
                                                        Message = exec.data.Rows[0]["msg"].ToString()
                                                    });
                                                    _log.Error($"Execute job inbound: {areacode}-{filename_job}-{exec.data.Rows[0]["msg"].ToString()}");
                                                }
                                                else
                                                {
                                                    _log.Info($"✅ {areacode}:Execute job success!");
                                                    execQueryStatus.Add(new S3DownloadResult() { status = true, filename = filename_job, area = areacode });

                                                    if (!string.IsNullOrEmpty(update_counter))
                                                    {
                                                        await DBHelper.Execute(ctrans, update_counter);
                                                    }
                                                }
                                                query_trans = string.Join("\n", get_query);
                                                #endregion
                                            }
                                        }
                                    }
                                }
                                catch (Exception e)
                                {
                                    _log.Error(e.Message);
                                }
                            }
                        }


                        #region delete temp download 

                        #endregion
                        if (!isJobError)
                        {
                            try
                            {
                                if (Directory.Exists(dirIn)) Directory.Delete(dirIn, true);
                                string path_filezip = Path.Combine(cfg.CsvInbound, filename_job);
                                if (File.Exists(path_filezip)) File.Delete(path_filezip);
                                _log.Info($"Delete Temp Csv {filename_job}");
                            }
                            catch (Exception e)
                            {
                                _log.Error($"Delete Temp Csv {dirIn} {e.Message}");
                            }
                        }

                        var updateLog = job_logs.Find(x => x.filename == filename_job);
                        if (updateLog != null)
                        {
                            StringBuilder err = new StringBuilder();
                            var findexecQueryStatus = execQueryStatus.Where(x => x.filename == filename_job && x.status == false);
                            if (findexecQueryStatus != null)
                            {
                                foreach (var f in findexecQueryStatus)
                                {
                                    err.Append($"{f.area}:{f.message};");
                                }
                            }

                            string errMsg = err.ToString();

                            int totalRecord = (soRawData.Rows.Count + soProductRawData.Rows.Count + soMovementRawData.Rows.Count + soMovementProductRawData.Rows.Count +
                                    soInvoiceRawData.Rows.Count + soInvoiceProductRawData.Rows.Count + paymentRawData.Rows.Count + invoicePaymentRawData.Rows.Count +
                                    invoiceCreditNoteRawData.Rows.Count + poRawData.Rows.Count + poProductRawData.Rows.Count + poMovementRawData.Rows.Count + poCreditNoteRawData.Rows.Count +
                                    poCreditNoteProductRawData.Rows.Count
                                );

                            string totalRecordNote = $"so:{soRawData.Rows.Count}, so product:{soProductRawData.Rows.Count}, so movement:{soMovementRawData.Rows.Count}" +
                                $", so movement product:{soMovementProductRawData.Rows.Count}, so invoice:{soInvoiceRawData.Rows.Count}, so invoice product:{soInvoiceProductRawData.Rows.Count}" +
                                $", payment:{paymentRawData.Rows.Count}, invoice payment:{invoicePaymentRawData.Rows.Count}, invoice credit note:{invoiceCreditNoteRawData.Rows.Count}" +
                                $", po:{poRawData.Rows.Count}, po product:{poProductRawData.Rows.Count}, po movement:{poMovementRawData.Rows.Count}, po credit note:{poCreditNoteRawData.Rows.Count}, po credit note product:{poCreditNoteProductRawData.Rows.Count}";

                            updateLog.total_record = totalRecord;
                            updateLog.activity_msg = totalRecordNote;
                            updateLog.sequence_number = number_job;
                            updateLog.error_msg = errMsg;
                            updateLog.endjob_date = DateTime.Now;
                        }

                        soRawData.Dispose();
                        soRawData.Clear();
                        soProductRawData.Dispose();
                        soProductRawData.Clear();
                        soMovementRawData.Dispose();
                        soMovementRawData.Clear();
                        soMovementProductRawData.Dispose();
                        soMovementProductRawData.Clear();
                        soInvoiceRawData.Dispose();
                        soInvoiceRawData.Clear();
                        soInvoiceProductRawData.Dispose();
                        soInvoiceProductRawData.Clear();
                        paymentRawData.Dispose();
                        paymentRawData.Clear();
                        invoicePaymentRawData.Dispose();
                        invoicePaymentRawData.Clear();
                        invoiceCreditNoteRawData.Dispose();
                        invoiceCreditNoteRawData.Clear();
                        poRawData.Dispose();
                        poRawData.Clear();
                        poMovementRawData.Dispose();
                        poMovementRawData.Clear();

                        #endregion process exec

                        #endregion process each file zip

                        _log.Info($"----------------------END READ FILE ZIP {filename_job}---------------------");
                    }
                }
            }
            catch (Exception e)
            {
                _log.Error(e.Message);
            }
        }

        #region private

        private List<SalesOrderCsv> ReadSalesOrder(string filePath, string filename)
        {
            List<SalesOrderCsv> salesOrders = new List<SalesOrderCsv>();

            try
            {
                long numb = Convert.ToInt64(filename.Split('_')[1]);
                salesOrders = FileHelper.ReadFileToObject<SalesOrderCsv>(filePath, ',');
                salesOrders.ForEach(x =>
                {
                    x.csv_filename = filename;
                    x.file_sequence = numb;
                });
            }
            catch (Exception e)
            {
                _log.Error($"Error Read CSV Sales Order: {e.Message}");
            }

            return salesOrders;
        }

        #endregion private
    }
}
