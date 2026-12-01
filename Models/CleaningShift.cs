namespace ShiftDemo.Models
{

    // enumerator for specific shift's status
    public enum ShiftStatus
    {
        Scheduled,
        InProgress,
        Completed,
        NeedsSubstitute
    }

    // The actual class handling the cleaning shift data,
    // class consists of id, client's name area, service typ, starttime, how long it takes
    // assigned employee, status and end time
    public class CleaningShift
    {
        public int Id { get; set; }
        public string ClientName { get; set; } = string.Empty;
        public string Area { get; set; } = string.Empty;
        public string ServiceType { get; set; } = "Ylläpitosiivous";
        public TimeOnly StartTime { get; set; }
        public double DurationHours { get; set; }
        public int? AssignedEmployeeId { get; set; }
        public ShiftStatus Status { get; set; } = ShiftStatus.Scheduled;

        public TimeOnly EndTime =>
            StartTime.AddMinutes((int)Math.Round(DurationHours * 60));
    }
}
