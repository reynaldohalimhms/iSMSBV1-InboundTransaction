using isms_bv1.Model;
using NLog;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace isms_bv1.Helper
{
    public sealed class AppHelper
    {
        private static readonly Logger _log = LogManager.GetCurrentClassLogger();
        public static string AutoSpaceWording(string input)
        {
            return Regex.Replace(input.Replace("_", " "), "(\\B[A-Z])", " $1");
        }

        public static string GetComputerName()
        {
            return System.Environment.MachineName;
        }

        public static bool ActiveLogArea()
        {
            return Convert.ToBoolean(ConfigurationManager.AppSettings["ActiveLogArea"]);
        }

        public static string DBLinkINTDBID()
        {
            return ConfigurationManager.AppSettings["DBLink_INTDBID"].ToString();
        }

        public static bool ActiveEmail()
        {
            return Convert.ToBoolean(ConfigurationManager.AppSettings["ActiveEmail"].ToString());
        }

        public static int BackupRetentionDays()
        {
            return Convert.ToInt32(ConfigurationManager.AppSettings["BackupRetentionDays"].ToString());
        }

        public static bool DebugMode()
        {
            return Convert.ToBoolean(ConfigurationManager.AppSettings["DebugMode"].ToString());
        }

        public static async Task SendMail<T>(List<T> errorjobs, string subject, ArgumentModel cfg)
        {
            if (File.Exists(cfg.Logger))
            {
                NLog.LogManager.Configuration = new NLog.Config.XmlLoggingConfiguration(cfg.Logger);
            }
            string dbconns_mail = string.Empty;
            if (File.Exists(cfg.DBConnectionMail))
            {
                using (StreamReader sr = new StreamReader(cfg.DBConnectionMail))
                {
                    var get_db = sr.ReadToEnd().Split(Environment.NewLine.ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
                    dbconns_mail = get_db[0];
                }
            }

            DataTable tblErrors = DBHelper.ConvertToDataTable<T>(errorjobs);
            string body_email = "";
            string table = "<table class=\"blueTable\">" +
            "<thead><tr>";
            for (int c = 0; c < tblErrors.Columns.Count; c++)
            {
                table += $"<th>{AppHelper.AutoSpaceWording(tblErrors.Columns[c].ColumnName)}</th>";
            }
            table += "</tr></thead>" +
           "<tbody>";
            List<string> dataType = new List<string>() { "datetime", "date", "int64", "int32" };
            for (int i = 0; i < tblErrors.Rows.Count; i++)
            {
                table += "<tr>";
                for (int col = 0; col < tblErrors.Columns.Count; col++)
                {
                    string valueNumber = string.Empty;
                    try
                    {
                        if (tblErrors.Rows[i][tblErrors.Columns[col].ColumnName].GetType().Name.ToLower() == "datetime")
                        {
                            DateTime dt = (DateTime)tblErrors.Rows[i][tblErrors.Columns[col].ColumnName];
                            valueNumber = dt.ToString("dd-MM-yyyy HH:mm:ss");
                            table += $"<td class='kanan'>{valueNumber}</td>";
                        }
                        else if (dataType.Contains(tblErrors.Rows[i][tblErrors.Columns[col].ColumnName].GetType().Name.ToLower()))
                        {
                            valueNumber = Convert.ToDouble(tblErrors.Rows[i][tblErrors.Columns[col].ColumnName]).ToString("N0");
                            table += $"<td class='kanan'>{valueNumber}</td>";
                        }
                        else
                        {
                            valueNumber = tblErrors.Rows[i][tblErrors.Columns[col].ColumnName].ToString();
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
            string devMode = ConfigurationManager.AppSettings["Environment"];
            //string subject = $"iSMS BV1 {devMode}: Error Interface Notification";
            body_email += "Hi Team,";
            body_email += "<br><br>";
            body_email += "I hope this message finds you well.";
            body_email += "<br>";
            body_email += "We have encountered an error in inteface job iSMSBV1 that requires your attention. Below are the details of the error:";
            body_email += "<br><br><br>";
            body_email += table;
            body_email += "<br><br>";
            if (devMode.ToLower() == "dev")
            {
                body_email += "<b><i>Please ignore this email, it is for testing purposes only.</i></b>";
                body_email += "<br><br>";
            }
            body_email += "<br><br>";
            body_email += "Thanks";
            string template = $"<html><head><style>" +
                "table.blueTable {  border: 1px solid #1C6EA4;  background-color: #EEEEEE;  width: 100%;  text-align: left;  border-collapse: collapse;}" +
                "table.blueTable td, table.blueTable th {  border: 1px solid #AAAAAA;  padding: 3px 2px;}" +
                "table.blueTable tbody td {font - size: 13px;}" +
                "table.blueTable tr:nth-child(even) { background: #D0E4F5;}" +
                "table.blueTable thead {  background: #1C6EA4;  background: -moz-linear-gradient(top, #5592bb 0%, #327cad 66%, #1C6EA4 100%);  background: -webkit-linear-gradient(top, #5592bb 0%, #327cad 66%, #1C6EA4 100%);  background: linear-gradient(to bottom, #5592bb 0%, #327cad 66%, #1C6EA4 100%);  border-bottom: 2px solid #444444;}" +
                "table.blueTable thead th {  font-size: 15px;  font-weight: bold;  color: #FFFFFF;  border-left: 2px solid #D0E4F5;}" +
                "table.blueTable thead th:first-child { border - left: none;}" +
                ".kanan { text-align:right;}" +
           "</style></head>" +
           $"<body>{body_email}</body>" +
           "</html>";


            if (File.Exists(cfg.EmailTo) && File.Exists(cfg.EmailBody))
            {
                var MailTo = Path.Combine(Path.GetDirectoryName(cfg.EmailBody), Path.GetFileName(cfg.EmailTo));
                var emailtotxt = FileHelper.ReadFile(cfg.EmailTo);
                File.WriteAllText(MailTo, string.Empty);
                File.WriteAllText(MailTo, string.Join("\n", emailtotxt));
            }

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
                    await DBHelper.Execute(dbconns_mail, readExecMail);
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
