namespace ShiftDemo.Models
{
    // Class considering possible substitutes
    // in case of an employee getting sick
    public class SubstituteCandidate
    {
        public Employee Employee { get; set; } = default!;
        public int Score { get; set; }
        public double ProjectedHoursAfterShift { get; set; }
        public bool OverMaxHours { get; set; }
        public List<string> Reasons { get; set; } = new();
    }
}
