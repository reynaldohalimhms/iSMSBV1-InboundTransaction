using System;

namespace isms_bv1.Model
{
    public class LoggerModel
    {
        //jobname, filename, startjobdate, endjobdate, status, error_msg,activity_msg
        public string session_id { get; set; }
        public string servername { get; set; }
        public string jobname { get; set; }
        public string filename { get; set; }
        public DateTime startjob_date { get; set; }
        public DateTime endjob_date { get; set; }
        public string status { get; set; }
        public string job_type { get; set; }
        public long sequence_number { get; set; }
        public int total_record { get; set; }
        public string error_msg { get; set; } = string.Empty;
        public string activity_msg { get; set; } = string.Empty;
    }

    public class LoggerQueryAreaModel
    {
        public string jobname { get; set; }
        public string area { get; set; }
        public string filename { get; set; }
        public DateTime startjob_date { get; set; }
        public DateTime endjob_date { get; set; }
        public int total_data { get; set; }
        public long sequence_number { get; set; }
        public string job_task { get; set; }
    }

    public class LoggerActivityModel
    {
        public string filename { get; set; }
        public string activityname { get; set; } = string.Empty;
        public DateTime activity_startdate { get; set; }
        public DateTime activity_endjobdate { get; set; }
        public string activity_note { get; set; } = string.Empty;
    }
}
