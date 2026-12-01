using ShiftDemo.Models;
namespace ShiftDemo.Services
{
    public class ShiftScheduler
    {
        // 30 mins for moving onto a new cleaning location
        private const int BufferMinutes = 30;
        // Initialize empty mode
        private readonly List<Employee> _employees = new();
        private readonly List<CleaningShift> _shifts = new();
        private readonly List<AuditLog> _logs = new();
        
        public ShiftScheduler()
        {
            // Reset the data
            ResetDemoData();
        }

        // Create the public version of the previously initialized lists
        public IReadOnlyList<Employee> Employees => _employees;
        public IReadOnlyList<CleaningShift> Shifts => _shifts.OrderBy(s => s.StartTime).ToList();
        public IReadOnlyList<AuditLog> Logs => _logs.OrderByDescending(l => l.Timestamp).ToList();

        // Calculate all assigned hours to a specific employee
        // (Taking into account possible sickleave)
        public double GetAssignedHours(int employeeId)
        {
            // combine all sickleave shifts
            return _shifts
                // Check the shifts that the employee didnt do 
                .Where(s => s.AssignedEmployeeId == employeeId && s.Status != ShiftStatus.NeedsSubstitute)
                .Sum(s => s.DurationHours);
        }

        /// Marks an employee to sick leave and releases unfinished shifts to queue.
        public void ReportSickLeave(int employeeId)
        {
            var employee = _employees.FirstOrDefault(e => e.Id == employeeId);
            if (employee == null) return;
            // update status
            employee.Status = EmployeeStatus.SickLeave;

            // get affected shifts
            var affectedShifts = _shifts
                .Where(s => s.AssignedEmployeeId == employeeId && s.Status != ShiftStatus.Completed)
                .ToList();

            // pudate affected shifts status'
            foreach (var shift in affectedShifts)
            {
                shift.AssignedEmployeeId = null;
                shift.Status = ShiftStatus.NeedsSubstitute;
            }

            AddLog(
                $"POIKKEUS: {employee.Name} merkitty sairaaksi. Vapautettu {affectedShifts.Count} vuoroa sijaisresursointiin.",
                isAlert: true);
        }

        // Mark employee as active
        public void MarkActive (int employeeId)
        {
            var employee = _employees.FirstOrDefault(e => e.Id == employeeId);
            if (employee == null) return;

            employee.Status = EmployeeStatus.Active;

            // Inform
            AddLog($"{employee.Name} palautettu aktiiviseksi.", isAlert: false);
        }

        // Set shift completed
        public void ToggleShiftCompleted(int shiftId)
        {
            // Take shift
            var shift = _shifts.FirstOrDefault(s => s.Id ==shiftId);
            // Check that shift not null and not in need of substitution
            if (shift == null || shift.Status == ShiftStatus.NeedsSubstitute) return;
            // Update shift status 
            shift.Status = shift.Status == ShiftStatus.Completed ? ShiftStatus.Scheduled : ShiftStatus.Completed;

            // Inform
            AddLog($"Vuoro #{shift.Id} ({shift.ClientName}) -> tila: {shift.Status}.", isAlert: false);
        }

        // Function for calculating recommended substitutes
        public List<SubstituteCandidate> GetSubstituteRecommendations(CleaningShift targetShift)
        {
            // create new list for candidates (based on start and end time)
            var results = new List<SubstituteCandidate>();
            var targetStart = targetShift.StartTime.ToTimeSpan();
            var targetEnd = targetShift.EndTime.ToTimeSpan();
            var buffer = TimeSpan.FromMinutes(BufferMinutes);

            // Loop through the active employees
            foreach (var emp in _employees.Where(e => e.Status == EmployeeStatus.Active))
            {
                // loop through the employees shifts
                var empShifts = _shifts.Where(s =>
                    s.AssignedEmployeeId == emp.Id &&
                    s.Id != targetShift.Id &&
                    s.Status != ShiftStatus.NeedsSubstitute);

                // Check if there are conflicts (taking into account buffer)
                // Overlapping not allowed
                bool hasConflict = empShifts.Any(s =>
                {
                    var sStart = s.StartTime.ToTimeSpan() - buffer;
                    var sEnd = s.EndTime.ToTimeSpan() + buffer;
                    // Check whether it would be feasible for the employee (timewise)
                    return targetStart < sEnd && targetEnd > sStart;
                });

                if (hasConflict) continue;

                int score = 50;
                var reasons = new List<string> { "Ei päällekkäisyyttä (+30 min siirtymä ok)" };

                // check whether location wise there are issues
                if (string.Equals(emp.HomeArea, targetShift.Area, StringComparison.OrdinalIgnoreCase))
                {
                    score += 35;
                    reasons.Add($"Sama alue ({targetShift.Area})");
                }
                else if (emp.AdjacentAreas.Contains(targetShift.Area, StringComparer.OrdinalIgnoreCase))
                {
                    score += 20;
                    reasons.Add($"Naapurialue (kotialue {emp.HomeArea})");
                }
                // Check whether the added shift would "overbook" for the day
                double currentHours = GetAssignedHours(emp.Id);
                double projectedHours = currentHours + targetShift.DurationHours;
                bool overMax = projectedHours > emp.MaxDailyHours;

                if (!overMax)
                {
                    score += 15;
                    reasons.Add($"Mahtuu päivätyöaikaan ({projectedHours:0.0}/{emp.MaxDailyHours:0.0} h)");
                }
                else
                {
                    score -= 25;
                    reasons.Add($"Ylittää max-tunnit ({projectedHours:0.0}/{emp.MaxDailyHours:0.0} h)");
                }
                // add the candidate to the list if feasible
                results.Add(new SubstituteCandidate
                {
                    Employee = emp,
                    Score = score,
                    ProjectedHoursAfterShift = projectedHours,
                    OverMaxHours = overMax,
                    Reasons = reasons
                });
            }

            // Order list by descending in order to get best candidate
            return results.OrderByDescending(r => r.Score).ToList();
        }

        // Assigns the substitute for the sick employee
        public bool AssignSubstitute(int shiftId, int employeeId)
        {
            // Take shift and employee from enumerators
            var shift = _shifts.FirstOrDefault(s => s.Id == shiftId);
            var emp = _employees.FirstOrDefault(e => e.Id == employeeId && e.Status == EmployeeStatus.Active);
            // check that they are not null
            if (shift == null || emp == null) return false;

            // Assign shift to employee
            shift.AssignedEmployeeId = emp.Id;
            shift.Status = ShiftStatus.Scheduled; // update shift status

            AddLog($"Vuoro #{shift.Id} ({shift.ClientName}, {shift.Area}) siirretty tekijälle {emp.Name}.", isAlert: false);
            return true;
        }

        // Adds a quick shift to the shift list
        public void AddQuickShift(string clientName, string area, string serviceType, TimeOnly startTime, double durationHours)
        {
            // Check if there are shifts to assign
            int nextId = _shifts.Count == 0 ? 1 : _shifts.Max(s => s.Id) + 1;

            // Add the new shift to the list
            _shifts.Add(new CleaningShift
            {
                Id = nextId,
                ClientName = string.IsNullOrWhiteSpace(clientName) ? $"Pikakäynti #{nextId}" : clientName.Trim(),
                Area = area,
                ServiceType = serviceType,
                StartTime = startTime,
                DurationHours = durationHours,
                AssignedEmployeeId = null,
                Status = ShiftStatus.NeedsSubstitute
            });

            AddLog($"Lisätty uusi vuoro #{nextId} ({area}, {startTime:HH\\:mm}) sijaisjonoon.", isAlert: true);
        }

        // Resets the demodata
        public void ResetDemoData()
        {
            // Clear all datastructures
            _employees.Clear();
            _shifts.Clear();
            _logs.Clear();

            // Add new values
            _employees.AddRange(new[] 
            { 
            new Employee { Id = 1, Name = "Mikko Kuusisto", HomeArea = "Toukola", AdjacentAreas = new() { "Sörnäinen", "Pasila" }, MaxDailyHours = 7.5 },
            new Employee { Id = 2, Name = "Sandra Olin", HomeArea = "Sörnäinen", AdjacentAreas = new() { "Toukola", "Kallio" }, MaxDailyHours = 7.5 },
            new Employee { Id = 3, Name = "Vertti Piki", HomeArea = "Kallio", AdjacentAreas = new() { "Sörnäinen", "Pasila" }, MaxDailyHours = 7.5 },
            new Employee { Id = 4, Name = "Amanda Kaasisto", HomeArea = "Leppävaara", AdjacentAreas = new() { "Tapiola", "Munkkiniemi" }, MaxDailyHours = 8.0 },
            new Employee { Id = 5, Name = "Janne Kallio", HomeArea = "Pasila", AdjacentAreas = new() { "Toukola", "Kallio" }, MaxDailyHours = 7.5 }
        });

            _shifts.AddRange(new[]
            {
            new CleaningShift { Id = 101, ClientName = "Kotitalous A ", Area = "Sörnäinen", ServiceType = "Ylläpitosiivous", StartTime = new TimeOnly(08, 30), DurationHours = 2.0, AssignedEmployeeId = 1, Status = ShiftStatus.Completed },
            new CleaningShift { Id = 102, ClientName = "Kotitalous B ", Area = "Toukola", ServiceType = "Ylläpitosiivous", StartTime = new TimeOnly(11, 30), DurationHours = 2.5, AssignedEmployeeId = 1, Status = ShiftStatus.Scheduled },
            new CleaningShift { Id = 103, ClientName = "Kotitalous C ", Area = "Kallio", ServiceType = "Perusteellinen siivous", StartTime = new TimeOnly(09, 00), DurationHours = 3.0, AssignedEmployeeId = 2, Status = ShiftStatus.InProgress },
            new CleaningShift { Id = 104, ClientName = "Kotitalous D ", Area = "Tapiola", ServiceType = "Ylläpitosiivous", StartTime = new TimeOnly(13, 00), DurationHours = 2.0, AssignedEmployeeId = 2, Status = ShiftStatus.Scheduled },
            new CleaningShift { Id = 105, ClientName = "Kotitalous E ", Area = "Kallio", ServiceType = "Ylläpitosiivous", StartTime = new TimeOnly(10, 00), DurationHours = 2.5, AssignedEmployeeId = 3, Status = ShiftStatus.Scheduled },
            new CleaningShift { Id = 106, ClientName = "Kotitalous F ", Area = "Leppävaara", ServiceType = "Muuttosiivous", StartTime = new TimeOnly(09, 30), DurationHours = 3.5, AssignedEmployeeId = 4, Status = ShiftStatus.Scheduled }
        });

            AddLog("Esimerkkidata alustettu (kuvitteelliset asiakkaat ja työntekijät).", isAlert: false);
        }

        // Add the log
        private void AddLog(string message, bool isAlert)
        {
            _logs.Add(new AuditLog { Timestamp = DateTime.Now, Message = message, IsAlert = isAlert });
        }

    }
}
