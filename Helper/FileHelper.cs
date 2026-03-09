using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;

namespace isms_bv1.Helper
{
    public sealed class FileHelper
    {
        public static List<string> ReadFile(string filePath)
        {
            List<string> fileReader = new List<string>();
            using (FileStream fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            using (StreamReader sr = new StreamReader(fs))
            {
                string line = sr.ReadToEnd();
                fileReader = line.Split(Environment.NewLine.ToCharArray(), StringSplitOptions.RemoveEmptyEntries).ToList();
            }
            return fileReader;
        }

        public static List<T> ReadFileToObject<T>(string filePath, char delimiter) where T : new()
        {
            List<T> list = new List<T>();

            using (FileStream fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            using (StreamReader sr = new StreamReader(fs))
            {
                string dt = sr.ReadToEnd();
                var datacsv = dt.Split(Environment.NewLine.ToCharArray(), StringSplitOptions.RemoveEmptyEntries).ToList();

                string[] headers = datacsv[0].Replace("\"", "").Split(delimiter);

                foreach (var line in datacsv.Skip(1).ToList())
                {
                    string[] fields = line.Split(delimiter);
                    T obj = new T();
                    for (int i = 0; i < headers.Length; i++)
                    {
                        PropertyInfo property = typeof(T).GetProperty(headers[i]);
                        if (property != null)
                        {
                            try
                            {
                                object value = Convert.ChangeType(fields[i], property.PropertyType);
                                property.SetValue(obj, value);
                            }
                            catch (Exception)
                            {
                                if (property.PropertyType.Name.ToLower() == "boolean")
                                {
                                    object value = Convert.ChangeType(fields[i].ToString() == "1" ? true : false, property.PropertyType);
                                    property.SetValue(obj, value);
                                }
                            }
                        }
                    }
                    list.Add(obj);
                }
            }

            return list;
        }

        public static string ExportDataTableToCsv(DataTable dt, string delimiter, string filePath, string fileName)
        {
            string pathCsv = string.Empty;
            StringBuilder sb = new StringBuilder();

            string[] columnNames = dt.Columns.Cast<DataColumn>().Select(column => column.ColumnName).ToArray();
            sb.AppendLine(string.Join(delimiter, columnNames));

            foreach (DataRow row in dt.Rows)
            {
                string[] fields = row.ItemArray.Select(field => string.Concat("\"", field.ToString().Trim().Replace("\n", "").Replace("\r", ""), "\"")).ToArray();
                sb.AppendLine(string.Join(delimiter, fields));
            }

            string newfilepath = Path.Combine(filePath, fileName);
            pathCsv = newfilepath;
            File.WriteAllText(newfilepath, sb.ToString());

            sb.Clear();
            return pathCsv;
        }
    }
}
