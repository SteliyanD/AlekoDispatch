# AlekoDispatch

**AlekoDispatch** is an ASP.NET Core MVC web application for managing construction work sites, heavy machinery fleets, maintenance records, daily operator shift logs, and employee payroll tracking. Built specifically for a construction company I have worked with—and tailored to its real-world workflows and operational needs—it is developed with **.NET 10**, **Entity Framework Core**, and **ASP.NET Core Identity**, following a layered MVC architecture with a dedicated service layer, strongly-typed ViewModels, role-based access control, and an NUnit unit test suite.

## Demo Video

Watch a walkthrough of **AlekoDispatch** in action:

- **[Project Walkthrough on YouTube](https://www.youtube.com/watch?v=oqwuU6jh-m4)**

## Key Features

- **Dispatch Dashboard (`Home`):** Displays live operational metrics (total/active sites, operational vs. maintenance units, today's shift logs and fuel consumption, registered users, and the 5 most recent work logs), adapting between a guest welcome view and an authenticated command center.

- **Work Site Management (`WorkSites`):** Full CRUD lifecycle supporting `Planned`, `Active`, `Paused`, and `Completed` statuses, keyword search (name/location), status filtering, sorting (date or name), server-side pagination (10 records/page), deletion protection for sites with historical logs, and detail views with allocated machinery and recent shift history.

- **Heavy Machinery Fleet (`HeavyMachines`):** Full CRUD inventory across six equipment categories (`Excavator`, `Bulldozer`, `DumpTruck`, `HydraulicHammer`, `WheelLoader`, `Crusher`) with search, category/status filtering, server-side pagination (10 records/page), accumulated engine hours, and complete service history on each machine's details page.

- **Fleet Maintenance Ledger (`Maintenance`):** Tracks preventative maintenance and repairs (service date, machine, technician/workshop, description, engine hours at service, and cost in EUR) with total fleet spend aggregation, machine/keyword filtering, server-side pagination, and record creation from either the main index (via machine dropdown) or directly from a machine's details page.

- **Daily Work Logs & Automated Telemetry (`DailyWorkLogs`):** Tracks shift date, linked employee profile, hours worked, fuel consumed (L), debris hauled (tons), and notes with multi-criteria filtering and server-side pagination (10 records/page).
  - *Immutable Log Integrity:* Intentionally omits an edit/update action (supporting create, read, and delete only) so an administrator cannot alter the hours an employee has already logged.
  - *Automated Synchronization:* Creating a shift log adds worked hours to the machine's `CurrentEngineHours` and updates its `CurrentWorkSiteId` to match the log; deleting a log deducts those hours safely (clamped at zero).
  - *Explicit Assignment Management:* Deleting a historical work log subtracts the logged hours from the machine's total engine hours, but does not automatically revert `CurrentWorkSiteId` to a previous site. This prevents accidental fleet-location changes when removing an incorrectly entered entry; current machine assignments are updated only through new shift logs or explicit edits.

- **Employee Payroll & Administration (`MyHours` & `Areas/Admin`):**
  - *Operator Self-Service (`DailyWorkLogs/MyHours`):* Authenticated employees can review their profile, hourly rate, monthly vs. all-time hours worked, and calculated earnings filtered by month, year, or work site.
  - *Admin Employee Management (`/Admin/Employees`):* Dedicated `Administrator` area for managing operator profiles with search, status/role filtering, and server-side pagination (10 records/page); updating hourly rates; handling the 3-status `EmployeeAccountStatus` approval workflow (pending approval, active, deactivated); promoting/demoting employee roles (with self-demotion protection); and inspecting individual employee shift histories and payroll totals (`/Admin/Employees/Details/{id}`).

- **Mobile-Responsive Interface:** Adapts navigation and dense operational tables for small viewports (`< 768px`), placing account controls at the top of the collapsed mobile menu and transforming data tables into full-content 2-column grid cards with zero hidden columns or horizontal scrolling.

- **Role-Based Authorization & Security:**
  - **`Administrator`:** Full CRUD on work sites, machinery, and maintenance records; create/delete daily work logs; full access to `/Admin/Employees` management.
  - **`Employee`:** Read access to the dashboard, sites, fleet, and maintenance; submitting new daily work logs; viewing personal hours and earnings.
  - **Custom Identity & Account Lifecycle:** Custom `Login` and `Register` pages with automatic `EmployeeProfile` provisioning, duplicate-email validation, normalized phone number formatting (`PhoneNumberFormatter`), a 3-status approval workflow (`EmployeeAccountStatus`), and immediate Identity lockout enforcement when an administrator deactivates an operator.
  - **Defense-in-Depth:** Mandatory `[Authorize]` policies, `[ValidateAntiForgeryToken]` on all `POST` actions, Razor automatic HTML encoding, and custom `404`, `403`, and `500` error views (with diagnostic trace IDs shown only on server errors).

- **Resilience & Auto-Seeding:** Idempotent `DbInitializer` that applies pending migrations and seeds roles, test users, employee profiles, maintenance logs, and initial dispatch records on startup.

## Tech Stack

| Layer | Technology |
| ----- | ----- |
| **Framework** | .NET 10 / ASP.NET Core MVC |
| **Language** | C# |
| **Database & ORM** | Microsoft SQL Server & Entity Framework Core 10 |
| **Auth** | ASP.NET Core Identity (`Administrator`, `Employee` roles + `EmployeeProfile`) |
| **Frontend** | Razor Views, Bootstrap 5, Custom Responsive CSS/JS |
| **Testing** | NUnit 4 & EF Core InMemory (`AlekoDispatch.Tests`) |

## Project Structure

```text
AlekoDispatch/
├── AlekoDispatch.slnx
├── AlekoDispatch/
│   ├── Areas/
│   │   ├── Admin/              # Administrator-only Employees controller & views
│   │   └── Identity/           # Custom Login & Register ASP.NET Core Identity Razor Pages
│   ├── Common/                 # ValidationConstants & PhoneNumberFormatter
│   ├── Controllers/            # Home, WorkSites, HeavyMachines, Maintenance, DailyWorkLogs
│   ├── Data/
│   │   ├── Enums/              # MachineType, WorkSiteStatus, EmployeeAccountStatus
│   │   ├── Migrations/         # EF Core migrations
│   │   ├── Models/             # WorkSite, HeavyMachine, DailyWorkLog, MaintenanceRecord, EmployeeProfile
│   │   ├── ApplicationDbContext.cs
│   │   └── DbInitializer.cs
│   ├── Services/               # Service interfaces & implementations (6 services)
│   ├── ViewModels/             # ErrorViewModel & feature-grouped Form, Index, Details & Query ViewModels
│   ├── Views/                  # Strongly-typed Razor views & Shared 404/403/500 error pages
│   ├── wwwroot/                # Custom responsive CSS & automatic mobile table labeling JS
│   ├── appsettings.json
│   └── Program.cs
└── AlekoDispatch.Tests/
    └── Services/               # 30 NUnit unit tests covering all 6 application services
```

## Getting Started

Follow these steps to set up and run **AlekoDispatch** on your local machine.

### Prerequisites

Before running the application, make sure you have installed:

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- Microsoft SQL Server or SQL Server LocalDB
- An IDE such as Visual Studio 2022/2026 or Visual Studio Code (optional)

### 1. Clone the Repository

```bash
git clone https://github.com/SteliyanD/AlekoDispatch.git
cd AlekoDispatch
```

### 2. Configure the Database

Open `AlekoDispatch/appsettings.json` and locate the `ConnectionStrings` section. Update the `DefaultConnection` value to match your SQL Server instance.

For example, when using SQL Server LocalDB:

```json
"ConnectionStrings": {
  "DefaultConnection": "Server=(localdb)\\MSSQLLocalDB;Database=AlekoDispatch;Trusted_Connection=True;MultipleActiveResultSets=true"
}
```

Make sure your SQL Server instance is running and accessible.

### 3. Restore Dependencies

From the solution root directory (`AlekoDispatch/`), restore the required NuGet packages:

```bash
dotnet restore
```

### 4. Run Unit Tests

From the solution root directory (`AlekoDispatch/`), run the NUnit test suite to verify the application builds and passes before launching the server:

```bash
dotnet test
```

The test project (`AlekoDispatch.Tests`) executes 30 isolated unit tests across `WorkSiteService`, `HeavyMachineService`, `MaintenanceService`, `DailyWorkLogService`, `EmployeeService`, and `DashboardService` using EF Core InMemory databases—no SQL Server connection is required.

### 5. Run the Application

Start the application using:

```bash
dotnet run --project AlekoDispatch
```

Alternatively, open `AlekoDispatch.slnx` in Visual Studio and run the project using the **Start** button.

### 6. Database Initialization

On the first application startup, `DbInitializer` automatically:

- Applies any pending Entity Framework Core migrations.
- Creates the `Administrator` and `Employee` roles if they do not already exist.
- Seeds the initial administrator and employee accounts along with their linked `EmployeeProfile` records.
- Adds sample work sites, heavy machinery, maintenance records, and daily work logs when the corresponding tables are empty.

*No manual database migration is normally required.*

### 7. Access the Application & Demo Credentials

Once the application has started, open the local URL displayed in the terminal or Visual Studio output window. You can log in using one of the pre-seeded test accounts below:

| Role | Email | Password | Permissions |
| ----- | ----- | ----- | ----- |
| **Administrator** | `admin@aleko.bg` | `Admin123!` | Full CRUD on work sites, machinery & maintenance; create/delete daily work logs; manage employee profiles, roles & payroll (`/Admin/Employees`) |
| **Employee** | `employee@aleko.bg` | `Employee123!` | View dashboard, work sites, fleet & maintenance; submit new daily work logs; view personal hours & earnings (`My Hours`) |

> **Note:** The default accounts and credentials are defined in `DbInitializer.cs`. Review and change them before deploying the application to a production environment.