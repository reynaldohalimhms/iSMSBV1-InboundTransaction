using System.Data;

namespace isms_bv1.Model
{
    public class ExecuteOutput
    {
        public string area { get; set; } = string.Empty;
        public string jobname { get; set; } = string.Empty;
        public bool exec_success { get; set; }
        public string exec_msg { get; set; }
        public DataTable data { get; set; } = new DataTable();
    }

    public class ConnectionArea
    {
        public string area_code { get; set; }
        public string server_name { get; set; }
        public string db_connection { get; set; }
    }

    public class ConnectionDBModel
    {
        public string area { get; set; }
        public string db_connection { get; set; }
    }
}
