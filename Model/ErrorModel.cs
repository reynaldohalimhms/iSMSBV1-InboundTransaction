using System;

namespace isms_bv1.Model
{
    public class ErrorModel
    {
        public string ServerName { get; set; }
        public string JobName { get; set; }
        public DateTime ErrorDate { get; set; }
        public string Message { get; set; }
    }

    public class ErrorInboundModel
    {
        public string ServerName { get; set; }
        public string AreaCode { get; set; }
        public string FileName { get; set; }
        public DateTime ErrorDate { get; set; }
        public string Message { get; set; }
    }
}
