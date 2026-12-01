namespace ShiftDemo.Models
{
    // Class creating the auditlog
    public class AuditLog
    {
        public DateTime Timestamp { get; set; } = DateTime.Now;
        public string Message { get; set; } = string.Empty;
        public bool IsAlert { get; set; }
    }
}
