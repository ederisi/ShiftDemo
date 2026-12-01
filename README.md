# ShiftDemo — Cleaningservice Shift Scheduling Demo

Web page demo for a cleaning service shift scheduling application. The demo is built with Blazor WebAssembly and uses a simple in-memory data store to simulate the scheduling logic.

## Qualities of the demo

- **Three-column management table (`Pages/Home.razor`):**
  - **Employees and workload:** Shows employees' home areas, daily working hours relative to maximum hours, workload bars, and sick leave simulation (*Mark as sick* / *Reactivate*).
  - **Daily cleaning shifts:** Lists shifts in chronological order, allows marking shifts as ready and opens substitute selection for shifts needing substitutes.
  - **Event log:** Records exceptions, substitute assignments, quick shifts, and example data resets.
- **Quick shift addition:** Adds a new shift directly to the substitute queue based on customer, area, start time, and duration.
- **Substitute recommendation logic (`Services/ShiftScheduler.cs`):**
  - Releases sickleave employee' shifts to the *Needs Substitute* status.
  - Filters out conflicting shifts with a 30 minute transition buffer.
  - Scores available substitutes based on their location, availability, and workload.
- **Sample data reset:** Returns the application to its initial state.

## Running the demo

### Prerequisites
- .NET SDK installed

### From the command line
1. Open a terminal in the `ShiftDemo` project directory.
2. Restore the packages and run the application:
   ```
   bash
   dotnet restore
   dotnet run
   ```

(open the provided URL in a web browser, which the cmd provides)

### In Visual Studio
1. Open the `ShiftDemo` solution in Visual Studio.
2. Build the solution and run it with F5 (or Ctrl+F5).



# Structure of the demo
Models, services, and pages are organized in the following structure:

Models define the data structures for employees, shifts, and events. The pages handle the user interface and interactions.
Services include shiftscheduler which contains the logic for scheduling shifts and recommending substitutes.
Pages include the main interface for managing employees, shifts, and events.

