# Student Information Management System Using ADO.NET

A C# Windows Forms desktop application backed by Microsoft SQL Server LocalDB using **ADO.NET** (`SqlConnection`, `SqlCommand`, `SqlDataReader`, `SqlDataAdapter`, `DataSet`, and `DataTable`).

**Course:** .NET Programming & C# Application Development (Topic 13 — Advanced)  
**Institution:** Department of Computer Science and Engineering, Uttaranchal Institute of Technology, Uttaranchal University, Dehradun  
**Faculty Coordinator:** Prof. Anuradha Brijwal (Assistant Professor)  
**Team Members (Roll No. 61–65):** Raghav Kaushik (`2401010922`), Rahul Kaintura (`2401010924`), Rahul Sinha (`2401010926`), Rajwant Raj (`2401010936`), Ravindra Singh Khattri (`2401010945`)

---

## Features

- **Full CRUD Persistence (SQL Server):** Add, edit, delete, and search student records stored in `StudentDB` (`dbo.Students`).
- **Connected & Disconnected ADO.NET:**
  - `SqlConnection` & parameterized `SqlCommand` (`ExecuteNonQuery`, `ExecuteScalar`) for safe inserts, updates, deletes, and duplicate roll-number checks.
  - `SqlDataReader` for fast single-student lookup (`Edit Student`, `Report Card`) and populating the `AttendanceForm` dropdown.
  - `SqlDataAdapter`, `DataSet`, and `DataTable` for disconnected `DataGridView` binding and live search filtering.
- **Automated Academic Calculations:** Computes three-subject average, grade (`A+` to `F`), `PASS`/`FAIL` status, and attendance percentage with validation (`AttendedClasses <= TotalClasses`).
- **Printable Report Cards:** Generates formatted student performance report cards with native `PrintDocument` and `PrintPreviewDialog`.
- **Zero-Config Startup:** Automatically creates `StudentDB`, `dbo.Students`, and 5 sample records on first launch.

---

## Prerequisites

- **OS:** Windows 10 or Windows 11 (64-bit)
- **IDE:** Visual Studio 2022 (Community Edition or higher) with the **.NET desktop development** workload
- **Database:** SQL Server Express LocalDB (`(localdb)\MSSQLLocalDB` — installed automatically with Visual Studio 2022) or SQL Server Express (`.\SQLEXPRESS`)
- **Runtime:** .NET 8.0 SDK (or .NET Framework 4.8)

---

## Option A: Create, Build, and Run in Visual Studio 2022

1. **Create the Project**
   - Open **Visual Studio 2022** → click **Create a new project**.
   - Select **Windows Forms App** (C#, Windows) → click **Next**.
   - Set **Project name** to `SmartStudentManager` → choose **.NET 8.0** (or **.NET Framework 4.8**) → click **Create**.

2. **Install `System.Data.SqlClient` (Only for .NET 6 / 7 / 8)**
   - Go to **Tools → NuGet Package Manager → Package Manager Console** and run:
     ```powershell
     Install-Package System.Data.SqlClient
     ```
   - *(Skip this step if targeting .NET Framework 4.8, where `System.Data.SqlClient` is built in.)*

3. **Add the Source Code**
   - Open `Program.cs` in **Solution Explorer**, clear the template code, and paste the full `Program.cs` code.
   - *(Optional)* Delete the unused `Form1.cs` file from Solution Explorer.

4. **Build and Run**
   - Press **`Ctrl + Shift + B`** to build and verify zero errors.
   - Press **`F5`** (or click **Start**) to launch the application.
   - On first run, `EnsureDatabaseSchema()` automatically creates `StudentDB`, creates `dbo.Students`, and inserts the 5 sample records into the grid.

---

## Option B: Create, Build, and Run via .NET CLI (PowerShell / CMD)

```powershell
dotnet new winforms -n SmartStudentManager
cd SmartStudentManager
dotnet add package System.Data.SqlClient
```

1. Replace the contents of `Program.cs` with the project source code.
2. Build and run from the project directory:
   ```powershell
   dotnet build
   dotnet run
   ```

---

## Optional: Manual Database Setup

If you prefer creating the database manually before running the app:

1. Open **Visual Studio → View → SQL Server Object Explorer**.
2. Expand **SQL Server → `(localdb)\MSSQLLocalDB` → Databases**.
3. Right-click **Databases → New Query**, paste `StudentDB_Schema.sql`, and press **`Ctrl + Shift + E`** to execute.

---

## Troubleshooting

- **LocalDB instance not running:** Open Command Prompt and start LocalDB:
  ```cmd
  sqllocaldb start MSSQLLocalDB
  ```
- **Using SQL Server Express (`.\SQLEXPRESS`) instead of LocalDB:** Update both connection strings in `StudentRepository` inside `Program.cs`:
  ```csharp
  private const string MasterConnectionString =
      @"Data Source=.\SQLEXPRESS;Initial Catalog=master;Integrated Security=True;";

  private const string ConnectionString =
      @"Data Source=.\SQLEXPRESS;Initial Catalog=StudentDB;Integrated Security=True;";
  ```
- **Build error `The type or namespace name 'SqlClient' does not exist`:** Run `Install-Package System.Data.SqlClient` in Package Manager Console (or `dotnet add package System.Data.SqlClient`).
