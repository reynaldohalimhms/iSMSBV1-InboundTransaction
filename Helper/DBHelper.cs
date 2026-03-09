using isms_bv1.Model;
using NLog;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace isms_bv1.Helper
{
    public sealed class DBHelper
    {
        private static readonly Logger _log = LogManager.GetCurrentClassLogger();

        public static async Task<ExecuteOutput> Execute(string conn, string query, string area = null, string jobname = null)
        {
            ExecuteOutput dataResult = new ExecuteOutput();
            DataTable dataTable = new DataTable();
            dataResult.exec_success = true;
            dataResult.area = area;
            dataResult.jobname = jobname;

            using (SqlConnection connection = new SqlConnection(conn))
            {
                try
                {
                    await connection.OpenAsync();
                    using (SqlCommand command = new SqlCommand(query, connection))
                    {
                        command.CommandTimeout = 1800;
                        using (SqlDataReader reader = await command.ExecuteReaderAsync(CommandBehavior.SequentialAccess))
                        {
                            if (reader.HasRows)
                            {
                                dataTable.Load(reader);
                            }
                            else
                            {
                                for (int i = 0; i < reader.FieldCount; i++)
                                {
                                    dataTable.Columns.Add(reader.GetName(i), reader.GetFieldType(i));
                                }
                            }
                        }
                        dataResult.data = dataTable;
                    }
                }
                catch (SqlException e)
                {
                    _log.Error($"Exec from {conn}::{area}::{jobname}::{e.Message}");
                    dataResult.exec_success = false;
                    dataResult.exec_msg = $"Error Exec from {conn}::{area}::{jobname}::{e.Message}";
                }
                catch (Exception e)
                {
                    _log.Error($"Exec from {conn}::{area}::{jobname}::{e.Message}");
                    dataResult.exec_success = false;
                    dataResult.exec_msg = $"Error Exec from {conn}::{area}::{jobname}::{e.Message}";
                }
                finally
                {
                    if (connection.State == ConnectionState.Open)
                    {
                        connection.Close();
                    }
                }
            }

            return dataResult;
        }

        public static async Task<KeyValuePair<bool, string>> ExecuteQuery(string conn, string query)
        {
            KeyValuePair<bool, string> result = new KeyValuePair<bool, string>();
            using (SqlConnection connection = new SqlConnection(conn))
            {
                try
                {
                    await connection.OpenAsync();
                    using (SqlCommand command = new SqlCommand(query, connection))
                    {
                        command.CommandTimeout = 1800;
                        await command.ExecuteReaderAsync(CommandBehavior.SequentialAccess);
                        result = new KeyValuePair<bool, string>(true, "");
                    }
                }
                catch (SqlException e)
                {
                    result = new KeyValuePair<bool, string>(false, e.Message);
                    _log.Error($"Error Execute '{query}' => {e.Message}");
                }
                catch (Exception e)
                {
                    result = new KeyValuePair<bool, string>(false, e.Message);
                    _log.Error($"Error Execute '{query}' => {e.Message}");
                }
            }
            return result;
        }

        public static async Task BulkInsert(string conn, DataTable dataTable, string tblName, bool isTransCommit = false)
        {
            if (isTransCommit)
            {
                using (SqlConnection connection = new SqlConnection(conn))
                {
                    connection.Open();
                    SqlTransaction trans = connection.BeginTransaction();
                    using (SqlBulkCopy cp = new SqlBulkCopy(connection, SqlBulkCopyOptions.Default, trans))
                    {
                        cp.DestinationTableName = tblName;
                        cp.BatchSize = 10000;
                        cp.BulkCopyTimeout = 300;

                        foreach (DataColumn c in dataTable.Columns)
                        {
                            cp.ColumnMappings.Add(c.ColumnName, c.ColumnName);
                        }

                        try
                        {
                            await cp.WriteToServerAsync(dataTable);
                            trans.Commit();
                        }
                        catch (SqlException ex)
                        {
                            if (ex.Message.Contains("Received an invalid column length from the bcp client for colid"))
                            {
                                string pattern = @"\d+";
                                Match match = Regex.Match(ex.Message, pattern);
                                int colid = Convert.ToInt32(match.Value) - 1;

                                FieldInfo fi = typeof(SqlBulkCopy).GetField("_sortedColumnMappings", BindingFlags.NonPublic | BindingFlags.Instance);
                                var sortedColumns = fi.GetValue(cp);
                                var items = (object[])sortedColumns.GetType().GetField("_items", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(sortedColumns);
                                FieldInfo itemData = items[colid].GetType().GetField("_metadata", BindingFlags.NonPublic | BindingFlags.Instance);
                                var metadata = itemData.GetValue(items[colid]);

                                var column = metadata.GetType().GetField("column", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance).GetValue(metadata);
                                var length = metadata.GetType().GetField("length", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance).GetValue(metadata);

                                //throw new DataFormatException($"Column: {column} contains data with a length greater than: {length}");
                                _log.Error($"Column: {column} contains data with a length greater than: {length}");
                            }
                        }
                        catch (Exception e)
                        {
                            trans.Rollback();
                            _log.Error($"Bulk insert error {tblName}: {e.Message}");
                        }
                        finally
                        {
                            if (connection.State == ConnectionState.Open)
                            {
                                connection.Close();
                            }
                        }
                    }
                }
            }
            else
            {
                using (SqlConnection connection = new SqlConnection(conn))
                {
                    connection.Open();
                    using (SqlBulkCopy cp = new SqlBulkCopy(connection))
                    {
                        cp.DestinationTableName = tblName;
                        cp.BatchSize = 10000;
                        cp.BulkCopyTimeout = 300;

                        foreach (DataColumn c in dataTable.Columns)
                        {
                            cp.ColumnMappings.Add(c.ColumnName, c.ColumnName);
                        }

                        try
                        {
                            await cp.WriteToServerAsync(dataTable);
                        }
                        catch (SqlException ex)
                        {
                            if (ex.Message.Contains("Received an invalid column length from the bcp client for colid"))
                            {
                                string pattern = @"\d+";
                                Match match = Regex.Match(ex.Message, pattern);
                                int colid = Convert.ToInt32(match.Value) - 1;

                                FieldInfo fi = typeof(SqlBulkCopy).GetField("_sortedColumnMappings", BindingFlags.NonPublic | BindingFlags.Instance);
                                var sortedColumns = fi.GetValue(cp);
                                var items = (object[])sortedColumns.GetType().GetField("_items", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(sortedColumns);
                                FieldInfo itemData = items[colid].GetType().GetField("_metadata", BindingFlags.NonPublic | BindingFlags.Instance);
                                var metadata = itemData.GetValue(items[colid]);

                                var column = metadata.GetType().GetField("column", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance).GetValue(metadata);
                                var length = metadata.GetType().GetField("length", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance).GetValue(metadata);

                                //throw new DataFormatException($"Column: {column} contains data with a length greater than: {length}");
                                _log.Error($"Column: {column} contains data with a length greater than: {length}");
                            }
                        }
                        catch (Exception e)
                        {
                            _log.Error($"Bulk insert error {tblName}: {e.Message}");
                        }
                        finally
                        {
                            if (connection.State == ConnectionState.Open)
                            {
                                connection.Close();
                            }
                        }
                    }
                }
            }

        }

        public static async Task<KeyValuePair<bool, string>> Insert(string conn, string tablename, DataTable data)
        {
            KeyValuePair<bool, string> result = new KeyValuePair<bool, string>();
            using (SqlConnection connection = new SqlConnection(conn))
            {
                await connection.OpenAsync();
                string queryLog = string.Empty;

                try
                {
                    #region generate query insert
                    List<string> fields = new List<string>();
                    List<string> parameters = new List<string>();
                    foreach (var c in data.Columns)
                    {
                        fields.Add(c.ToString());
                        parameters.Add($"@{c.ToString()}");
                    }
                    string columns = string.Join(",", fields);
                    string values = string.Join(",", parameters);

                    StringBuilder sb = new StringBuilder();
                    string query = string.Empty;
                    sb.AppendLine($"INSERT INTO {tablename} ({columns}) VALUES({values})");
                    query = sb.ToString();
                    queryLog = query;
                    #endregion

                    using (SqlCommand cmd = new SqlCommand(query, connection))
                    {
                        //cmd.Transaction = trans;
                        int i = 0;
                        var row = data.Rows[0];
                        foreach (var c in data.Columns)
                        {
                            object obVal = new object();
                            obVal = row[c.ToString()].ToString();
                            if (((System.Data.DataColumn)c).DataType.Name == "DateTime")
                            {
                                if (((System.DateTime)row[c.ToString()]).Year == 1)
                                {
                                    obVal = DBNull.Value;
                                }
                            }
                            cmd.Parameters.AddWithValue($"@{c.ToString()}", obVal);
                            i++;
                        }
                        //Console.WriteLine("");
                        cmd.ExecuteNonQuery();
                        result = new KeyValuePair<bool, string>(true, string.Empty);
                    }
                }
                catch (Exception e)
                {
                    result = new KeyValuePair<bool, string>(false, e.Message);
                    _log.Error($"Error Insert in Table '{tablename}' {e.Message}");
                }
                return result;
            }
        }

        public static async Task<KeyValuePair<bool, string>> InsertFromObject(string conn, string tablename, object data)
        {
            KeyValuePair<bool, string> result = new KeyValuePair<bool, string>();
            using (SqlConnection connection = new SqlConnection(conn))
            {
                await connection.OpenAsync();
                string queryLog = string.Empty;

                Type type = data.GetType();
                PropertyInfo[] properties = type.GetProperties();

                string columns = string.Join(", ", properties.Select(p => p.Name));
                string values = string.Join(", ", properties.Select(p => "@" + p.Name));

                string query = $"INSERT INTO {tablename} ({columns}) VALUES ({values})";

                try
                {
                    SqlCommand cmd = new SqlCommand(query, connection);
                    foreach (var prop in properties)
                    {
                        cmd.Parameters.AddWithValue("@" + prop.Name, prop.GetValue(data) ?? DBNull.Value);
                    }

                    cmd.ExecuteNonQuery();
                }
                catch (Exception e)
                {
                    result = new KeyValuePair<bool, string>(false, e.Message);
                    _log.Error($"Error Insert in Table '{tablename}' {e.Message}");
                }
                finally
                {
                    if (connection.State == ConnectionState.Open)
                    {
                        connection.Close();
                    }
                }
                return result;
            }
        }

        public static async Task<KeyValuePair<bool, string>> UpdateFromObject(string conn, string tablename, object data, List<string> keyColumn)
        {
            KeyValuePair<bool, string> result = new KeyValuePair<bool, string>();
            using (SqlConnection connection = new SqlConnection(conn))
            {
                await connection.OpenAsync();
                Type type = data.GetType();
                PropertyInfo[] properties = type.GetProperties();


                string whereCondition = string.Join(" AND ", keyColumn.Select(x => $"{x} = @{x}"));

                string setClause = string.Join(", ", properties.Select(p => $"{p.Name} = @{p.Name}"));
                string query = $"UPDATE {tablename} SET {setClause} WHERE {whereCondition}";

                try
                {
                    SqlCommand cmd = new SqlCommand(query, connection);
                    foreach (var prop in properties)
                    {
                        cmd.Parameters.AddWithValue("@" + prop.Name, prop.GetValue(data) ?? DBNull.Value);
                    }

                    cmd.ExecuteNonQuery();
                }
                catch (Exception e)
                {
                    result = new KeyValuePair<bool, string>(false, e.Message);
                    _log.Error($"Error Insert in Table '{tablename}' {e.Message}");
                }
                finally
                {
                    if (connection.State == ConnectionState.Open)
                    {
                        connection.Close();
                    }
                }
                return result;
            }
        }

        public static DataTable ConvertToDataTable<T>(List<T> dataList)
        {
            DataTable dataTable = new DataTable();
            var properties = typeof(T).GetProperties();
            foreach (var property in properties)
            {
                Type propType = Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType;
                dataTable.Columns.Add(property.Name, propType);
            }

            foreach (var data in dataList)
            {
                var values = new object[properties.Length];
                for (int i = 0; i < properties.Length; i++)
                {
                    try
                    {
                        object value = properties[i].GetValue(data);

                        if (value is DateTime dt && dt < new DateTime(1753, 1, 1))
                        {
                            values[i] = DBNull.Value;
                        }
                        else
                        {
                            values[i] = value ?? DBNull.Value;
                        }
                    }
                    catch (Exception e)
                    {
                        _log.Error($"{properties[i].Name} => {e.Message}");
                        values[i] = DBNull.Value;
                    }
                }
                dataTable.Rows.Add(values);
            }
            return dataTable;
        }

        public static List<T> ConvertToListObject<T>(DataTable table) where T : new()
        {
            List<T> list = new List<T>();

            foreach (DataRow row in table.Rows)
            {
                T obj = new T();

                foreach (DataColumn col in table.Columns)
                {
                    PropertyInfo property = obj.GetType().GetProperty(col.ColumnName);
                    if (property != null)
                    {
                        if (row[col] != DBNull.Value)
                        {
                            if (col.DataType.Name == "Guid")
                            {
                                property.SetValue(obj, Convert.ChangeType(row[col].ToString().ToUpper(), property.PropertyType));
                            }
                            else
                            {
                                property.SetValue(obj, Convert.ChangeType(row[col], property.PropertyType));
                            }
                        }
                        else
                        {
                            property.SetValue(obj, null);
                        }
                    }
                }

                list.Add(obj);
            }

            return list;
        }

        public static DataTable ConvertListToDataTable<T>(List<string> dataList, bool isCompare = false, long numb = 0, string filename = null) where T : new()
        {
            DataTable dataTable = new DataTable();
            var properties = typeof(T).GetProperties();
            foreach (var property in properties)
            {
                dataTable.Columns.Add(property.Name, property.PropertyType);
            }
            var headers = dataList.FirstOrDefault().Split(',').Select(x => x.Replace("\"", "")).ToList();
            List<string> dataListRaw = dataList.Skip(1).ToList();
            foreach (var data in dataListRaw)
            {
                var values = data.Split(',');
                DataRow row = dataTable.NewRow();
                if (isCompare)
                {
                    for (int i = 0; i < properties.Length; i++)
                    {
                        try
                        {
                            var find_header = headers.FindIndex(x => x.ToLower() == properties[i].Name.ToLower());
                            if (find_header > -1)
                            {
                                if (properties[i].PropertyType.Name == "DateTime")
                                {
                                    row[properties[i].Name] = Convert.ToDateTime(values[find_header].Replace("\"", ""));
                                }
                                else
                                {
                                    row[properties[i].Name] = values[find_header].Replace("\"", "");
                                }
                            }
                            else
                            {
                                if (properties[i].Name == "csv_filename")
                                {
                                    if (!string.IsNullOrEmpty(filename))
                                    {
                                        row[properties[i].Name] = filename;
                                    }
                                }
                                else if (properties[i].Name == "file_sequence")
                                {
                                    row[properties[i].Name] = numb;
                                }
                                else
                                {
                                    row[properties[i].Name] = string.Empty;
                                }
                            }
                        }
                        catch (Exception)
                        {
                        }
                    }
                }
                else
                {
                    try
                    {
                        for (int j = 0; j < headers.Count; j++)
                        {
                            if (properties[j].PropertyType.Name == "DateTime")
                            {
                                if (string.IsNullOrEmpty(values[j].Replace("\"", "")))
                                {
                                    row[properties[j].Name] = DBNull.Value;
                                }
                                else
                                {
                                    row[properties[j].Name] = Convert.ToDateTime(values[j].Replace("\"", ""));
                                }
                            }
                            else if (properties[j].PropertyType.Name == "Boolean")
                            {
                                if (string.IsNullOrEmpty(values[j].Replace("\"", "")))
                                {
                                    row[properties[j].Name] = DBNull.Value;
                                }
                                else
                                {
                                    row[properties[j].Name] = (values[j].Replace("\"", "") == "1") ? true : false;
                                }
                            }
                            else
                            {
                                row[properties[j].Name] = row[properties[j].Name] = values[j].Replace("\"", "").Replace(",", " ");
                            }
                        }
                    }
                    catch (Exception) { }
                }

                dataTable.Rows.Add(row);
            }

            return dataTable;
        }

        public static DataTable ConvertListToDataTableDynamic(List<string> dataList)
        {
            DataTable dataTable = new DataTable();

            if (dataList.Count > 0)
            {
                // Add columns
                string[] headers = dataList.First().Split(',');
                foreach (var header in headers)
                {
                    if (header == "start_active_date")
                    {
                        dataTable.Columns.Add(header, typeof(DateTime));
                    }
                    else if (header != "start_active_date" && header != "product_code")
                    {
                        dataTable.Columns.Add(header, typeof(float));
                    }
                    else
                    {
                        dataTable.Columns.Add(header, typeof(string));
                    }

                }

                // Add rows
                for (int i = 1; i < dataList.Count; i++)
                {
                    string[] rowValues = dataList[i].Split(',');
                    dataTable.Rows.Add(rowValues);
                }
            }

            return dataTable;
        }
    }
}
