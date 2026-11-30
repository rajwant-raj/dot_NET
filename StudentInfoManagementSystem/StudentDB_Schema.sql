IF DB_ID('StudentDB') IS NULL
BEGIN
    CREATE DATABASE StudentDB;
END
GO

USE StudentDB;
GO

IF OBJECT_ID('dbo.Students', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.Students (
        RollNo          VARCHAR(20)   PRIMARY KEY,
        Name            NVARCHAR(100) NOT NULL,
        Course          NVARCHAR(100) NOT NULL,
        Gender          VARCHAR(10)   NOT NULL CHECK (Gender IN ('Male', 'Female', 'Other')),
        Mark1           DECIMAL(5,2)  NOT NULL CHECK (Mark1 BETWEEN 0 AND 100),
        Mark2           DECIMAL(5,2)  NOT NULL CHECK (Mark2 BETWEEN 0 AND 100),
        Mark3           DECIMAL(5,2)  NOT NULL CHECK (Mark3 BETWEEN 0 AND 100),
        TotalClasses    INT           NOT NULL DEFAULT 0 CHECK (TotalClasses >= 0),
        AttendedClasses INT           NOT NULL DEFAULT 0 CHECK (AttendedClasses >= 0),
        CONSTRAINT CK_Attendance_Range CHECK (AttendedClasses <= TotalClasses)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Students)
BEGIN
    INSERT INTO dbo.Students (RollNo, Name, Course, Gender, Mark1, Mark2, Mark3, TotalClasses, AttendedClasses)
    VALUES
        ('2401010922', 'Raghav Kaushik',         'B.Tech CSE', 'Male', 88.00, 91.00, 86.00, 50, 46),
        ('2401010924', 'Rahul Kaintura',         'B.Tech CSE', 'Male', 84.00, 86.00, 84.00, 50, 44),
        ('2401010926', 'Rahul Sinha',            'B.Tech CSE', 'Male', 92.00, 90.00, 92.00, 50, 47),
        ('2401010936', 'Rajwant Raj',            'B.Tech CSE', 'Male', 92.00, 91.00, 90.00, 50, 43),
        ('2401010945', 'Ravindra Singh Khattri', 'B.Tech CSE', 'Male', 82.50, 83.00, 82.00, 50, 45);
END
GO

SELECT * FROM dbo.Students;
GO