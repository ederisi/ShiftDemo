namespace ShiftDemo.Models
{
    // Define the enumerator for employee's status
    public enum EmployeeStatus
    {
        Active,
        SickLeave
    }

    // The actual employee data: id, name, home area, adjacent areas,
    // possible daily hours (expected 7.5 h) and the status ( expected as active)
    public class Employee
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string HomeArea { get; set; } = string.Empty;
        public List<string> AdjacentAreas { get; set; } = new();
        public double MaxDailyHours { get; set; } = 7.5;
        public EmployeeStatus Status { get; set; } = EmployeeStatus.Active;

    }
}
