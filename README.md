# Facilities Maintenance Request Desk

**Author:** Susan Nduta

A Windows desktop application for reporting and managing building maintenance, written in VB.NET (Windows Forms) with a MySQL database.

- **Requesters** submit requests and follow their progress.
- **Maintenance officers** assign technicians, set priorities, move requests through Open, In Progress and Resolved, and view reports.

## 1. What you need

| Software | Notes |
|---|---|
| Windows 10 or 11 | |
| Visual Studio 2026, any edition | Install the **.NET desktop development** workload. |
| MySQL Server 8.0.16 or newer (8.4 LTS recommended) | This is the database itself. |
| MySQL Workbench | This is only a tool to manage the server. **Installing Workbench does not install MySQL Server.** |

The project targets **.NET 10**, a long-term support version. .NET 8 reached the end of support in November 2026. Visual Studio 2022 cannot target .NET 10.

## 2. Set up MySQL

1. Download the MySQL Server installer from <https://dev.mysql.com/downloads/mysql/> and run it. In MySQL Configurator, keep port **3306**, choose a root password, and let the server run as a Windows service.
2. Check that the service runs: open `services.msc` and look for **MySQL84** (or similar) with status *Running*.
3. Install MySQL Workbench, open it, and connect to `localhost`, port 3306, as `root`.

## 3. Create the database

1. In Workbench choose **File > Open SQL Script** and open `FacilitiesMaintenanceDesk/facilities_maintenance_db.sql`.
2. Click the lightning bolt to run the whole script. Refresh the *Schemas* list: `facilities_maintenance_db` appears with five tables.
3. In the script, find the section **A LIMITED DATABASE ACCOUNT FOR THE APPLICATION**. Replace `REPLACE_WITH_A_STRONG_PASSWORD`, select the lines between `/*` and `*/`, and run the selection (Ctrl+Shift+Enter).

This creates the account `fmd_app`, which can use the application's tables but cannot delete records or change the audit history.

## 4. Configure the connection

In the `FacilitiesMaintenanceDesk` folder, copy `appsettings.json` to `appsettings.local.json` and enter the password from step 3:

```json
{
  "Database": {
    "Server": "localhost",
    "Port": 3306,
    "Name": "facilities_maintenance_db",
    "User": "fmd_app",
    "Password": "your password"
  }
}
```

`appsettings.local.json` replaces `appsettings.json` when it exists, and `.gitignore` keeps it out of Git. You can also leave the password empty and set the environment variable `FACILITIES_DB_PASSWORD`.

## 5. Run the application

1. Open `FacilitiesMaintenanceDesk.sln` in Visual Studio.
2. The NuGet packages are restored automatically. To install them by hand, use **Tools > NuGet Package Manager > Package Manager Console**:
   ```
   Install-Package MySql.Data
   Install-Package BCrypt.Net-Next
   ```
3. Set **FacilitiesMaintenanceDesk** as the startup project and press **F5**.
4. On the first start, the application asks you to **create the first officer account**. Do this straight after installation: whoever does it first becomes the officer.
5. Log in and open **User Accounts** to add the staff who report issues.

Visual Studio does not need its own connection to MySQL; the application connects by itself. To browse the data, use Workbench.

## 6. How it is built

| Folder | Responsibility |
|---|---|
| `Forms` | Windows and pages. They contain no SQL and no business rules. |
| `Services` | Permission checks, validation and actions. |
| `Data` | Repositories with parameterized SQL, transactions and connection handling. |
| `Models` | Classes such as `MaintenanceRequest`, including the status workflow rules. |
| `Helpers` | Styling, custom controls, validation, password hashing and logging. |
| `Modules` | The session of the signed-in user. |

The forms are built in code, so open them with **View Code** rather than the visual designer.

Points worth knowing:

- **History:** a request and its history entry are saved in one transaction. Priority changes are recorded in `request_history` with an unchanged status and a comment.
- **Charts:** .NET no longer includes the old Chart control, so `BarChart` in `CustomControls.vb` draws the charts.
- **Reports:** the date range applies to the date a request was *reported*. Technician figures count requests by their *current* technician.
- **Errors:** users see a plain message. Technical details go to `%LOCALAPPDATA%\FacilitiesMaintenanceDesk\Logs`, never including passwords.

## 7. Automated tests

The test project runs the real services against a real MySQL server. It creates `facilities_maintenance_test_db` and the account `fmd_test_app`, and removes both afterwards. Your own database is not touched. In PowerShell, in the solution folder:

```powershell
$env:FACILITIES_TEST_CONNECTION = "Server=localhost;Port=3306;Uid=root;Pwd=your root password"
dotnet run --project FacilitiesMaintenanceDesk.Tests
```

## 8. Manual test before a demonstration

| Step | Expected result |
|---|---|
| Log in with a wrong password | "The user name or password is incorrect." |
| As a requester, submit an empty request | A message names the missing field |
| Submit a complete request | It appears in My Requests with status Open |
| As an officer, click **Start work** without a technician | The application asks for a technician first |
| Assign a technician, start work, mark as resolved | The status changes each time, and a resolved date is set |
| Open **View details and history** | Every change is listed with user and time |
| Open **Reports**, tick a date, export to CSV | The figures follow the date range, and the file opens in Excel |
| Close and restart the application | All data is still there |

## 9. Problems

| Message | Solution |
|---|---|
| The MySQL server cannot be reached | Start the MySQL service. Check the server name and port. |
| MySQL refused the user name or password | Check `appsettings.local.json`, then rebuild so that the file is copied. |
| The database does not exist yet | Run the SQL script (section 3). |
