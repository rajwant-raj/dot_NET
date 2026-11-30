using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Drawing.Printing;
using System.Windows.Forms;

namespace SmartStudentManager
{
    public class Student
    {
        public string Name { get; set; }
        public string RollNo { get; set; }
        public string Course { get; set; }
        public string Gender { get; set; }
        public decimal Mark1 { get; set; }
        public decimal Mark2 { get; set; }
        public decimal Mark3 { get; set; }
        public int TotalClasses { get; set; }
        public int AttendedClasses { get; set; }

        public decimal Average => (Mark1 + Mark2 + Mark3) / 3m;

        public decimal AttendancePercentage =>
            TotalClasses == 0 ? 0m : (decimal)AttendedClasses / TotalClasses * 100m;

        public string Grade
        {
            get
            {
                if (Average >= 90) return "A+";
                if (Average >= 80) return "A";
                if (Average >= 70) return "B";
                if (Average >= 60) return "C";
                if (Average >= 50) return "D";
                return "F";
            }
        }

        public string Result => Average >= 40 ? "PASS" : "FAIL";

        public override string ToString() => RollNo + " - " + Name;
    }

    public static class StudentRepository
    {
        private const string MasterConnectionString =
            @"Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=master;Integrated Security=True;";

        private const string ConnectionString =
            @"Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=StudentDB;Integrated Security=True;";

        public static void EnsureDatabaseSchema()
        {
            using (SqlConnection masterConn = new SqlConnection(MasterConnectionString))
            using (SqlCommand dbCmd = new SqlCommand(
                "IF DB_ID('StudentDB') IS NULL CREATE DATABASE StudentDB;", masterConn))
            {
                masterConn.Open();
                dbCmd.ExecuteNonQuery();
            }

            const string sql = @"
                IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Students')
                BEGIN
                    CREATE TABLE Students (
                        RollNo          VARCHAR(20)   PRIMARY KEY,
                        Name            NVARCHAR(100) NOT NULL,
                        Course          NVARCHAR(100) NOT NULL,
                        Gender          VARCHAR(10)   NOT NULL CHECK (Gender IN ('Male','Female','Other')),
                        Mark1           DECIMAL(5,2)  NOT NULL CHECK (Mark1 BETWEEN 0 AND 100),
                        Mark2           DECIMAL(5,2)  NOT NULL CHECK (Mark2 BETWEEN 0 AND 100),
                        Mark3           DECIMAL(5,2)  NOT NULL CHECK (Mark3 BETWEEN 0 AND 100),
                        TotalClasses    INT           NOT NULL DEFAULT 0 CHECK (TotalClasses >= 0),
                        AttendedClasses INT           NOT NULL DEFAULT 0 CHECK (AttendedClasses >= 0),
                        CONSTRAINT CK_Attendance_Range CHECK (AttendedClasses <= TotalClasses)
                    );
                END
                IF NOT EXISTS (SELECT 1 FROM Students)
                BEGIN
                    INSERT INTO Students (RollNo, Name, Course, Gender, Mark1, Mark2, Mark3, TotalClasses, AttendedClasses)
                    VALUES
                        ('2401010922', 'Raghav Kaushik',         'B.Tech CSE', 'Male', 88.00, 91.00, 86.00, 50, 46),
                        ('2401010924', 'Rahul Kaintura',         'B.Tech CSE', 'Male', 84.00, 86.00, 84.00, 50, 44),
                        ('2401010926', 'Rahul Sinha',            'B.Tech CSE', 'Male', 92.00, 90.00, 92.00, 50, 47),
                        ('2401010936', 'Rajwant Raj',            'B.Tech CSE', 'Male', 78.00, 82.00, 77.00, 50, 43),
                        ('2401010945', 'Ravindra Singh Khattri', 'B.Tech CSE', 'Male', 82.50, 83.00, 82.00, 50, 45);
                END";

            using (SqlConnection conn = new SqlConnection(ConnectionString))
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                conn.Open();
                cmd.ExecuteNonQuery();
            }
        }

        public static DataTable GetStudentsDataTable(string searchFilter = "")
        {
            const string sql = @"
                SELECT RollNo, Name, Course, Gender, Mark1, Mark2, Mark3, TotalClasses, AttendedClasses
                FROM Students
                WHERE (@Filter = '' OR RollNo LIKE @Pattern OR Name LIKE @Pattern OR Course LIKE @Pattern)
                ORDER BY RollNo ASC;";

            DataSet ds = new DataSet("StudentRecordsDS");

            using (SqlConnection conn = new SqlConnection(ConnectionString))
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            using (SqlDataAdapter adapter = new SqlDataAdapter(cmd))
            {
                cmd.Parameters.AddWithValue("@Filter", searchFilter.Trim());
                cmd.Parameters.AddWithValue("@Pattern", "%" + searchFilter.Trim() + "%");
                adapter.Fill(ds, "Students");
            }

            DataTable rawTable = ds.Tables["Students"];
            DataTable displayTable = new DataTable("StudentsView");
            displayTable.Columns.Add("Roll Number", typeof(string));
            displayTable.Columns.Add("Name", typeof(string));
            displayTable.Columns.Add("Course", typeof(string));
            displayTable.Columns.Add("Gender", typeof(string));
            displayTable.Columns.Add("Average Marks", typeof(string));
            displayTable.Columns.Add("Attendance", typeof(string));
            displayTable.Columns.Add("Grade", typeof(string));
            displayTable.Columns.Add("Result", typeof(string));

            foreach (DataRow r in rawTable.Rows)
            {
                Student s = new Student
                {
                    RollNo = Convert.ToString(r["RollNo"]),
                    Name = Convert.ToString(r["Name"]),
                    Course = Convert.ToString(r["Course"]),
                    Gender = Convert.ToString(r["Gender"]),
                    Mark1 = Convert.ToDecimal(r["Mark1"]),
                    Mark2 = Convert.ToDecimal(r["Mark2"]),
                    Mark3 = Convert.ToDecimal(r["Mark3"]),
                    TotalClasses = Convert.ToInt32(r["TotalClasses"]),
                    AttendedClasses = Convert.ToInt32(r["AttendedClasses"])
                };

                displayTable.Rows.Add(
                    s.RollNo,
                    s.Name,
                    s.Course,
                    s.Gender,
                    s.Average.ToString("0.00"),
                    s.AttendancePercentage.ToString("0.00") + "%",
                    s.Grade,
                    s.Result
                );
            }

            return displayTable;
        }

        public static Student GetStudentByRollNo(string rollNo)
        {
            const string sql = @"
                SELECT RollNo, Name, Course, Gender, Mark1, Mark2, Mark3, TotalClasses, AttendedClasses
                FROM Students
                WHERE RollNo = @RollNo;";

            using (SqlConnection conn = new SqlConnection(ConnectionString))
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@RollNo", rollNo);
                conn.Open();

                using (SqlDataReader reader = cmd.ExecuteReader(CommandBehavior.SingleRow))
                {
                    if (reader.Read())
                    {
                        return new Student
                        {
                            RollNo = reader.GetString(0),
                            Name = reader.GetString(1),
                            Course = reader.GetString(2),
                            Gender = reader.GetString(3),
                            Mark1 = reader.GetDecimal(4),
                            Mark2 = reader.GetDecimal(5),
                            Mark3 = reader.GetDecimal(6),
                            TotalClasses = reader.GetInt32(7),
                            AttendedClasses = reader.GetInt32(8)
                        };
                    }
                }
            }
            return null;
        }

        public static List<Student> GetAllStudentsViaReader()
        {
            const string sql = @"
                SELECT RollNo, Name, Course, Gender, Mark1, Mark2, Mark3, TotalClasses, AttendedClasses
                FROM Students
                ORDER BY RollNo ASC;";

            List<Student> list = new List<Student>();
            using (SqlConnection conn = new SqlConnection(ConnectionString))
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                conn.Open();
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        list.Add(new Student
                        {
                            RollNo = reader.GetString(0),
                            Name = reader.GetString(1),
                            Course = reader.GetString(2),
                            Gender = reader.GetString(3),
                            Mark1 = reader.GetDecimal(4),
                            Mark2 = reader.GetDecimal(5),
                            Mark3 = reader.GetDecimal(6),
                            TotalClasses = reader.GetInt32(7),
                            AttendedClasses = reader.GetInt32(8)
                        });
                    }
                }
            }
            return list;
        }

        public static bool RollNoExists(string rollNo)
        {
            const string sql = "SELECT COUNT(1) FROM Students WHERE RollNo = @RollNo;";
            using (SqlConnection conn = new SqlConnection(ConnectionString))
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@RollNo", rollNo);
                conn.Open();
                return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
            }
        }

        public static void InsertStudent(Student s)
        {
            const string sql = @"
                INSERT INTO Students (RollNo, Name, Course, Gender, Mark1, Mark2, Mark3, TotalClasses, AttendedClasses)
                VALUES (@RollNo, @Name, @Course, @Gender, @Mark1, @Mark2, @Mark3, @TotalClasses, @AttendedClasses);";

            using (SqlConnection conn = new SqlConnection(ConnectionString))
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@RollNo", s.RollNo);
                cmd.Parameters.AddWithValue("@Name", s.Name);
                cmd.Parameters.AddWithValue("@Course", s.Course);
                cmd.Parameters.AddWithValue("@Gender", s.Gender);
                cmd.Parameters.AddWithValue("@Mark1", s.Mark1);
                cmd.Parameters.AddWithValue("@Mark2", s.Mark2);
                cmd.Parameters.AddWithValue("@Mark3", s.Mark3);
                cmd.Parameters.AddWithValue("@TotalClasses", s.TotalClasses);
                cmd.Parameters.AddWithValue("@AttendedClasses", s.AttendedClasses);

                conn.Open();
                cmd.ExecuteNonQuery();
            }
        }

        public static void UpdateStudent(Student s)
        {
            const string sql = @"
                UPDATE Students
                SET Name = @Name, Course = @Course, Gender = @Gender,
                    Mark1 = @Mark1, Mark2 = @Mark2, Mark3 = @Mark3
                WHERE RollNo = @RollNo;";

            using (SqlConnection conn = new SqlConnection(ConnectionString))
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@RollNo", s.RollNo);
                cmd.Parameters.AddWithValue("@Name", s.Name);
                cmd.Parameters.AddWithValue("@Course", s.Course);
                cmd.Parameters.AddWithValue("@Gender", s.Gender);
                cmd.Parameters.AddWithValue("@Mark1", s.Mark1);
                cmd.Parameters.AddWithValue("@Mark2", s.Mark2);
                cmd.Parameters.AddWithValue("@Mark3", s.Mark3);

                conn.Open();
                cmd.ExecuteNonQuery();
            }
        }

        public static void UpdateAttendance(string rollNo, int totalClasses, int attendedClasses)
        {
            const string sql = @"
                UPDATE Students
                SET TotalClasses = @TotalClasses, AttendedClasses = @AttendedClasses
                WHERE RollNo = @RollNo;";

            using (SqlConnection conn = new SqlConnection(ConnectionString))
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@RollNo", rollNo);
                cmd.Parameters.AddWithValue("@TotalClasses", totalClasses);
                cmd.Parameters.AddWithValue("@AttendedClasses", attendedClasses);

                conn.Open();
                cmd.ExecuteNonQuery();
            }
        }

        public static void DeleteStudent(string rollNo)
        {
            const string sql = "DELETE FROM Students WHERE RollNo = @RollNo;";
            using (SqlConnection conn = new SqlConnection(ConnectionString))
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@RollNo", rollNo);
                conn.Open();
                cmd.ExecuteNonQuery();
            }
        }
    }

    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            try
            {
                StudentRepository.EnsureDatabaseSchema();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Database connection error:\n" + ex.Message,
                    "ADO.NET Startup Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            Application.Run(new MainForm());
        }
    }

    public class MainForm : Form
    {
        private DataGridView grid;
        private TextBox searchBox;

        public MainForm()
        {
            Text = "Student Information Management System (ADO.NET)";
            StartPosition = FormStartPosition.CenterScreen;
            Size = new Size(1120, 650);
            MinimumSize = new Size(1020, 560);
            BackColor = Color.WhiteSmoke;

            Label heading = new Label
            {
                Text = "STUDENT INFORMATION MANAGEMENT SYSTEM USING ADO.NET",
                Dock = DockStyle.Top,
                Height = 60,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI", 15, FontStyle.Bold),
                ForeColor = Color.DarkBlue,
                BackColor = Color.White
            };

            FlowLayoutPanel buttons = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 58,
                Padding = new Padding(10, 8, 10, 8),
                BackColor = Color.Gainsboro,
                WrapContents = false
            };

            Button addButton = MakeButton("Add Student", 120);
            Button editButton = MakeButton("Edit Selected", 120);
            Button deleteButton = MakeButton("Delete Selected", 125, Color.Firebrick);
            Button attendanceButton = MakeButton("Manage Attendance", 145);
            Button reportButton = MakeButton("Report Card", 115);

            searchBox = new TextBox
            {
                Width = 155,
                Height = 32,
                Margin = new Padding(12, 8, 4, 4),
                Font = new Font("Segoe UI", 10)
            };
            Button searchButton = MakeButton("Search / Refresh", 130, Color.Teal);

            addButton.Click += (s, e) =>
            {
                using (StudentForm form = new StudentForm(null))
                {
                    if (form.ShowDialog() == DialogResult.OK) RefreshGrid();
                }
            };

            editButton.Click += (s, e) =>
            {
                Student selected = GetSelectedStudent();
                if (selected == null) { MessageBox.Show("Please select a student first."); return; }
                using (StudentForm form = new StudentForm(selected))
                {
                    if (form.ShowDialog() == DialogResult.OK) RefreshGrid();
                }
            };

            deleteButton.Click += (s, e) =>
            {
                Student selected = GetSelectedStudent();
                if (selected == null) { MessageBox.Show("Please select a student to delete."); return; }
                if (MessageBox.Show($"Delete student {selected.Name} ({selected.RollNo})?",
                    "Confirm Delete", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
                {
                    StudentRepository.DeleteStudent(selected.RollNo);
                    RefreshGrid();
                }
            };

            attendanceButton.Click += (s, e) =>
            {
                using (AttendanceForm form = new AttendanceForm())
                {
                    form.ShowDialog();
                    RefreshGrid();
                }
            };

            reportButton.Click += (s, e) =>
            {
                Student selected = GetSelectedStudent();
                if (selected == null) { MessageBox.Show("Please select a student first."); return; }
                using (ReportForm form = new ReportForm(selected)) form.ShowDialog();
            };

            searchButton.Click += (s, e) => RefreshGrid();

            buttons.Controls.AddRange(new Control[]
            {
                addButton, editButton, deleteButton, attendanceButton, reportButton, searchBox, searchButton
            });

            grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                BackgroundColor = Color.White,
                RowHeadersVisible = false
            };

            Controls.Add(grid);
            Controls.Add(buttons);
            Controls.Add(heading);

            RefreshGrid();
        }

        private Button MakeButton(string text, int width, Color? bg = null)
        {
            return new Button
            {
                Text = text,
                Width = width,
                Height = 36,
                Margin = new Padding(4),
                BackColor = bg ?? Color.FromArgb(35, 85, 145),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9, FontStyle.Bold)
            };
        }

        private Student GetSelectedStudent()
        {
            if (grid.CurrentRow == null || grid.CurrentRow.Cells["Roll Number"].Value == null)
                return null;
            string roll = Convert.ToString(grid.CurrentRow.Cells["Roll Number"].Value);
            return StudentRepository.GetStudentByRollNo(roll);
        }

        private void RefreshGrid()
        {
            try
            {
                grid.DataSource = StudentRepository.GetStudentsDataTable(searchBox.Text);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading records:\n" + ex.Message, "ADO.NET Error");
            }
        }
    }

    public class StudentForm : Form
    {
        private TextBox nameBox, rollBox, courseBox;
        private RadioButton maleRadio, femaleRadio, otherRadio;
        private NumericUpDown mark1, mark2, mark3;
        private Student editingStudent;

        public StudentForm(Student student)
        {
            editingStudent = student;
            Text = student == null ? "Add Student" : "Edit Student";
            StartPosition = FormStartPosition.CenterParent;
            Size = new Size(470, 510);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            BackColor = Color.WhiteSmoke;

            TableLayoutPanel panel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(20),
                ColumnCount = 2,
                RowCount = 9
            };
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35));
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 65));
            Controls.Add(panel);

            AddLabel(panel, "Student Name:", 0); nameBox = AddTextBox(panel, 0);
            AddLabel(panel, "Roll Number:", 1); rollBox = AddTextBox(panel, 1);
            AddLabel(panel, "Course / Branch:", 2); courseBox = AddTextBox(panel, 2);
            AddLabel(panel, "Gender:", 3);

            FlowLayoutPanel genderPanel = new FlowLayoutPanel { Dock = DockStyle.Fill };
            maleRadio = new RadioButton { Text = "Male", AutoSize = true };
            femaleRadio = new RadioButton { Text = "Female", AutoSize = true };
            otherRadio = new RadioButton { Text = "Other", AutoSize = true };
            genderPanel.Controls.AddRange(new Control[] { maleRadio, femaleRadio, otherRadio });
            panel.Controls.Add(genderPanel, 1, 3);

            AddLabel(panel, "Subject 1 Marks:", 4); mark1 = AddMarkControl(panel, 4);
            AddLabel(panel, "Subject 2 Marks:", 5); mark2 = AddMarkControl(panel, 5);
            AddLabel(panel, "Subject 3 Marks:", 6); mark3 = AddMarkControl(panel, 6);

            Button saveButton = new Button
            {
                Text = "Save Student",
                Dock = DockStyle.Fill,
                Height = 40,
                BackColor = Color.SeaGreen,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            saveButton.Click += SaveStudent;
            panel.Controls.Add(saveButton, 1, 7);

            Button cancelButton = new Button { Text = "Cancel", Dock = DockStyle.Fill, Height = 35 };
            cancelButton.Click += (s, e) => Close();
            panel.Controls.Add(cancelButton, 1, 8);

            if (student != null)
            {
                nameBox.Text = student.Name;
                rollBox.Text = student.RollNo;
                rollBox.Enabled = false;
                courseBox.Text = student.Course;
                maleRadio.Checked = student.Gender == "Male";
                femaleRadio.Checked = student.Gender == "Female";
                otherRadio.Checked = student.Gender == "Other";
                mark1.Value = student.Mark1;
                mark2.Value = student.Mark2;
                mark3.Value = student.Mark3;
            }
        }

        private void AddLabel(TableLayoutPanel p, string text, int row) =>
            p.Controls.Add(new Label
            {
                Text = text,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font("Segoe UI", 9, FontStyle.Bold)
            }, 0, row);

        private TextBox AddTextBox(TableLayoutPanel p, int row)
        {
            TextBox box = new TextBox { Dock = DockStyle.Fill };
            p.Controls.Add(box, 1, row);
            return box;
        }

        private NumericUpDown AddMarkControl(TableLayoutPanel p, int row)
        {
            NumericUpDown ctrl = new NumericUpDown
            {
                Minimum = 0,
                Maximum = 100,
                DecimalPlaces = 2,
                Dock = DockStyle.Left,
                Width = 180
            };
            p.Controls.Add(ctrl, 1, row);
            return ctrl;
        }

        private void SaveStudent(object sender, EventArgs e)
        {
            string name = nameBox.Text.Trim();
            string roll = rollBox.Text.Trim();
            string course = courseBox.Text.Trim();

            if (name == "" || roll == "" || course == "")
            {
                MessageBox.Show("Please fill in the name, roll number and course.",
                    "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (!maleRadio.Checked && !femaleRadio.Checked && !otherRadio.Checked)
            {
                MessageBox.Show("Please select gender.");
                return;
            }
            if (editingStudent == null && StudentRepository.RollNoExists(roll))
            {
                MessageBox.Show("This roll number already exists in the database.");
                return;
            }

            Student target = editingStudent ?? new Student();
            target.Name = name;
            target.RollNo = roll;
            target.Course = course;
            target.Gender = maleRadio.Checked ? "Male" : femaleRadio.Checked ? "Female" : "Other";
            target.Mark1 = mark1.Value;
            target.Mark2 = mark2.Value;
            target.Mark3 = mark3.Value;

            if (editingStudent == null) StudentRepository.InsertStudent(target);
            else StudentRepository.UpdateStudent(target);

            MessageBox.Show("Student record saved to SQL Server via ADO.NET.");
            DialogResult = DialogResult.OK;
            Close();
        }
    }

    public class AttendanceForm : Form
    {
        private ComboBox studentCombo;
        private NumericUpDown totalBox, attendedBox;

        public AttendanceForm()
        {
            Text = "Attendance Management";
            StartPosition = FormStartPosition.CenterParent;
            Size = new Size(430, 310);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;

            TableLayoutPanel panel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(20),
                ColumnCount = 2,
                RowCount = 5
            };
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40));
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60));
            Controls.Add(panel);

            panel.Controls.Add(new Label { Text = "Select Student:", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, 0);
            studentCombo = new ComboBox
            {
                Dock = DockStyle.Fill,
                DropDownStyle = ComboBoxStyle.DropDownList,
                DataSource = StudentRepository.GetAllStudentsViaReader()
            };
            panel.Controls.Add(studentCombo, 1, 0);

            panel.Controls.Add(new Label { Text = "Total Classes:", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, 1);
            totalBox = MakeNumber(); panel.Controls.Add(totalBox, 1, 1);

            panel.Controls.Add(new Label { Text = "Attended Classes:", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, 2);
            attendedBox = MakeNumber(); panel.Controls.Add(attendedBox, 1, 2);

            Button save = new Button { Text = "Save Attendance", Dock = DockStyle.Fill, BackColor = Color.SeaGreen, ForeColor = Color.White };
            save.Click += SaveAttendance;
            panel.Controls.Add(save, 1, 3);

            Button close = new Button { Text = "Close", Dock = DockStyle.Fill };
            close.Click += (s, e) => Close();
            panel.Controls.Add(close, 1, 4);

            studentCombo.SelectedIndexChanged += LoadAttendance;
            if (studentCombo.Items.Count > 0) LoadAttendance(null, EventArgs.Empty);
        }

        private NumericUpDown MakeNumber() =>
            new NumericUpDown { Minimum = 0, Maximum = 10000, Dock = DockStyle.Left, Width = 180 };

        private void LoadAttendance(object sender, EventArgs e)
        {
            if (studentCombo.SelectedItem is Student student)
            {
                totalBox.Value = student.TotalClasses;
                attendedBox.Value = student.AttendedClasses;
            }
        }

        private void SaveAttendance(object sender, EventArgs e)
        {
            if (!(studentCombo.SelectedItem is Student student))
            {
                MessageBox.Show("Add a student before recording attendance.");
                return;
            }
            if (attendedBox.Value > totalBox.Value)
            {
                MessageBox.Show("Attended classes cannot exceed total classes.");
                return;
            }

            student.TotalClasses = (int)totalBox.Value;
            student.AttendedClasses = (int)attendedBox.Value;
            StudentRepository.UpdateAttendance(student.RollNo, student.TotalClasses, student.AttendedClasses);

            MessageBox.Show("Attendance saved. Attendance: " + student.AttendancePercentage.ToString("0.00") + "%");
        }
    }

    public class ReportForm : Form
    {
        private Student student;
        private PrintDocument printDocument;

        public ReportForm(Student selectedStudent)
        {
            student = selectedStudent;
            Text = "Student Performance Report";
            StartPosition = FormStartPosition.CenterParent;
            Size = new Size(550, 530);
            BackColor = Color.White;

            Label heading = new Label
            {
                Text = "STUDENT PERFORMANCE REPORT CARD",
                Dock = DockStyle.Top,
                Height = 60,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI", 14, FontStyle.Bold),
                ForeColor = Color.DarkBlue
            };

            TextBox details = new TextBox
            {
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                Font = new Font("Consolas", 11),
                Dock = DockStyle.Fill,
                Text = BuildReport()
            };

            FlowLayoutPanel bottom = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                Height = 55,
                FlowDirection = FlowDirection.RightToLeft,
                Padding = new Padding(8)
            };

            Button printButton = new Button { Text = "Print Preview", Width = 130, Height = 35 };
            Button closeButton = new Button { Text = "Close", Width = 90, Height = 35 };
            printButton.Click += ShowPrintPreview;
            closeButton.Click += (s, e) => Close();
            bottom.Controls.AddRange(new Control[] { printButton, closeButton });

            Controls.Add(details);
            Controls.Add(heading);
            Controls.Add(bottom);

            printDocument = new PrintDocument();
            printDocument.PrintPage += PrintReport;
        }

        private string BuildReport() =>
            "==================================================\r\n" +
            "                 STUDENT REPORT CARD              \r\n" +
            "==================================================\r\n\r\n" +
            $"Student Name       : {student.Name}\r\n" +
            $"Roll Number        : {student.RollNo}\r\n" +
            $"Course / Branch    : {student.Course}\r\n" +
            $"Gender             : {student.Gender}\r\n\r\n" +
            "---------------- ACADEMIC DETAILS ----------------\r\n" +
            $"Subject 1 Marks    : {student.Mark1} / 100\r\n" +
            $"Subject 2 Marks    : {student.Mark2} / 100\r\n" +
            $"Subject 3 Marks    : {student.Mark3} / 100\r\n" +
            $"Average Marks      : {student.Average:0.00}%\r\n" +
            $"Grade              : {student.Grade}\r\n" +
            $"Result             : {student.Result}\r\n\r\n" +
            "---------------- ATTENDANCE DETAILS --------------\r\n" +
            $"Total Classes      : {student.TotalClasses}\r\n" +
            $"Attended Classes   : {student.AttendedClasses}\r\n" +
            $"Attendance         : {student.AttendancePercentage:0.00}%\r\n\r\n" +
            "==================================================\r\n" +
            "Generated by Student Information Management System (ADO.NET)\r\n";

        private void ShowPrintPreview(object sender, EventArgs e)
        {
            using (PrintPreviewDialog preview = new PrintPreviewDialog())
            {
                preview.Document = printDocument;
                preview.Width = 900;
                preview.Height = 700;
                preview.ShowDialog(this);
            }
        }

        private void PrintReport(object sender, PrintPageEventArgs e)
        {
            using (Font font = new Font("Consolas", 11))
            using (Brush brush = new SolidBrush(Color.Black))
            {
                e.Graphics.DrawString(BuildReport(), font, brush,
                    new RectangleF(50, 50, e.MarginBounds.Width, e.MarginBounds.Height));
            }
        }
    }
}