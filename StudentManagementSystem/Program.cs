using System;
using System.Globalization;
using Microsoft.Data.SqlClient;

internal class Program
{
    private static readonly string cs =
        @"Server=(localdb)\MSSQLLocalDB;Database=SmartCollegeDB;Trusted_Connection=True;";

    static void Main()
    {
        EnsureSchema();

        char choice;
        do
        {
            Console.Clear();
            Console.WriteLine("===== STUDENT MANAGEMENT SYSTEM =====");
            Console.WriteLine("1. Create Student");
            Console.WriteLine("2. Show Students");
            Console.WriteLine("3. Search Student");
            Console.WriteLine("4. Update Student");
            Console.WriteLine("5. Delete Student");
            Console.WriteLine("6. Assign Course");
            Console.WriteLine("7. Insert Marks");
            Console.WriteLine("8. Manage Courses");
            Console.WriteLine("9. Manage Departments");
            Console.WriteLine("0. Exit");
            Console.Write("Choice: ");

            choice = Console.ReadKey().KeyChar;
            Console.Clear();

            switch (choice)
            {
                case '1': CreateStudent(); break;
                case '2': ShowStudents(); break;
                case '3': SearchStudent(); break;
                case '4': UpdateStudent(); break;
                case '5': DeleteStudent(); break;
                case '6': AssignCourse(); break;
                case '7': InsertMarks(); break;
                case '8': ManageCourses(); break;
                case '9': ManageDepartments(); break;
            }
        }
        while (choice != '0');
    }

    // ================= SCHEMA =================
    static void EnsureSchema()
    {
        using SqlConnection con = new(cs);
        con.Open();

        string sql = @"
        IF OBJECT_ID('Departments','U') IS NULL
        CREATE TABLE Departments(
            DepartmentID INT IDENTITY(1,1) PRIMARY KEY,
            DepartmentName NVARCHAR(100) NOT NULL
        );

        IF OBJECT_ID('Students','U') IS NULL
        CREATE TABLE Students(
            StudentID INT IDENTITY(1,1) PRIMARY KEY,
            FirstName NVARCHAR(100),
            LastName NVARCHAR(100),
            DateOfBirth DATE,
            DepartmentID INT NOT NULL,
            FOREIGN KEY (DepartmentID) REFERENCES Departments(DepartmentID)
        );

        IF OBJECT_ID('Courses','U') IS NULL
        CREATE TABLE Courses(
            CourseID INT IDENTITY(1,1) PRIMARY KEY,
            CourseName NVARCHAR(200),
            DepartmentID INT NOT NULL,
            FOREIGN KEY (DepartmentID) REFERENCES Departments(DepartmentID)
        );

        IF OBJECT_ID('Enrollments','U') IS NULL
        CREATE TABLE Enrollments(
            StudentID INT NOT NULL,
            CourseID INT NOT NULL,
            Grade FLOAT,
            CONSTRAINT PK_Enrollments PRIMARY KEY(StudentID, CourseID),
            FOREIGN KEY(StudentID) REFERENCES Students(StudentID),
            FOREIGN KEY(CourseID) REFERENCES Courses(CourseID)
        );";

        new SqlCommand(sql, con).ExecuteNonQuery();
    }

    // ================= STUDENTS =================
    static void CreateStudent()
    {
        Console.Write("First Name: ");
        string f = Console.ReadLine();

        Console.Write("Last Name: ");
        string l = Console.ReadLine();

        DateTime dob = ReadDate("DOB (yyyy-MM-dd): ");
        int dep = ReadInt("Department ID: ");

        if (!Exists("Departments", "DepartmentID", dep))
        {
            Pause("Department does not exist.");
            return;
        }

        using SqlConnection con = new(cs);
        con.Open();

        var cmd = new SqlCommand(
            @"INSERT INTO Students(FirstName,LastName,DateOfBirth,DepartmentID)
              VALUES(@f,@l,@d,@dep);
              SELECT SCOPE_IDENTITY();", con);

        cmd.Parameters.AddWithValue("@f", f);
        cmd.Parameters.AddWithValue("@l", l);
        cmd.Parameters.AddWithValue("@d", dob);
        cmd.Parameters.AddWithValue("@dep", dep);

        int id = Convert.ToInt32((decimal)cmd.ExecuteScalar());
        Pause($"Student created with ID {id}");
    }

    static void ShowStudents()
    {
        using SqlConnection con = new(cs);
        con.Open();

        var r = new SqlCommand("SELECT * FROM Students", con).ExecuteReader();
        while (r.Read())
            Console.WriteLine($"{r["StudentID"]} | {r["FirstName"]} {r["LastName"]} | Dept {r["DepartmentID"]}");

        Pause();
    }

    static void SearchStudent()
    {
        int id = ReadInt("Student ID: ");

        using SqlConnection con = new(cs);
        con.Open();

        var cmd = new SqlCommand(@"
        SELECT s.FirstName,s.LastName,c.CourseName,e.Grade
        FROM Students s
        LEFT JOIN Enrollments e ON s.StudentID=e.StudentID
        LEFT JOIN Courses c ON e.CourseID=c.CourseID
        WHERE s.StudentID=@id", con);

        cmd.Parameters.AddWithValue("@id", id);
        var r = cmd.ExecuteReader();

        while (r.Read())
            Console.WriteLine($"{r["FirstName"]} {r["LastName"]} | {r["CourseName"]} | GPA {r["Grade"]}");

        Pause();
    }

    static void UpdateStudent()
    {
        int id = ReadInt("Student ID: ");
        Console.Write("New First Name: "); string f = Console.ReadLine();
        Console.Write("New Last Name: "); string l = Console.ReadLine();
        int dep = ReadInt("New Department ID: ");

        if (!Exists("Departments", "DepartmentID", dep))
        {
            Pause("Department does not exist.");
            return;
        }

        using SqlConnection con = new(cs);
        con.Open();

        var cmd = new SqlCommand(
            "UPDATE Students SET FirstName=@f,LastName=@l,DepartmentID=@dep WHERE StudentID=@id", con);

        cmd.Parameters.AddWithValue("@f", f);
        cmd.Parameters.AddWithValue("@l", l);
        cmd.Parameters.AddWithValue("@dep", dep);
        cmd.Parameters.AddWithValue("@id", id);

        Pause(cmd.ExecuteNonQuery() > 0 ? "Updated" : "Not found");
    }

    static void DeleteStudent()
    {
        int id = ReadInt("Student ID: ");

        using SqlConnection con = new(cs);
        con.Open();

        new SqlCommand("DELETE FROM Enrollments WHERE StudentID=@id", con)
        { Parameters = { new("@id", id) } }.ExecuteNonQuery();

        int rows = new SqlCommand("DELETE FROM Students WHERE StudentID=@id", con)
        { Parameters = { new("@id", id) } }.ExecuteNonQuery();

        Pause(rows > 0 ? "Deleted" : "Not found");
    }

    // ================= ENROLLMENTS =================
    static void AssignCourse()
    {
        int s = ReadInt("Student ID: ");
        int c = ReadInt("Course ID: ");

        if (!Exists("Students", "StudentID", s) || !Exists("Courses", "CourseID", c))
        {
            Pause("Student or Course does not exist.");
            return;
        }

        if (EnrollmentExists(s, c))
        {
            Pause("Already enrolled.");
            return;
        }

        using SqlConnection con = new(cs);
        con.Open();

        new SqlCommand("INSERT INTO Enrollments(StudentID,CourseID) VALUES(@s,@c)", con)
        {
            Parameters = { new("@s", s), new("@c", c) }
        }.ExecuteNonQuery();

        Pause("Course assigned");
    }

    static void InsertMarks()
    {
        int s = ReadInt("Student ID: ");
        int c = ReadInt("Course ID: ");
        int m = ReadInt("Marks: ");

        using SqlConnection con = new(cs);
        con.Open();

        new SqlCommand(@"
        UPDATE Enrollments SET Grade =
        CASE
            WHEN @m>=80 THEN 4.0
            WHEN @m>=70 THEN 3.5
            WHEN @m>=60 THEN 3.0
            WHEN @m>=50 THEN 2.5
            WHEN @m>=40 THEN 2.0
            ELSE 0
        END
        WHERE StudentID=@s AND CourseID=@c", con)
        {
            Parameters = { new("@m", m), new("@s", s), new("@c", c) }
        }.ExecuteNonQuery();

        Pause("Marks updated");
    }

    // ================= COURSES =================
    static void ManageCourses()
    {
        using SqlConnection con = new(cs);
        con.Open();

        var r = new SqlCommand("SELECT * FROM Courses", con).ExecuteReader();
        while (r.Read())
            Console.WriteLine($"{r["CourseID"]} - {r["CourseName"]}");
        r.Close();

        Console.Write("\nAdd new course? (y/n): ");
        if (Console.ReadKey().KeyChar == 'y')
        {
            Console.Write("\nName: ");
            string n = Console.ReadLine();
            int dep = ReadInt("Department ID: ");

            if (!Exists("Departments", "DepartmentID", dep))
            {
                Pause("Department does not exist.");
                return;
            }

            new SqlCommand(
                "INSERT INTO Courses(CourseName,DepartmentID) VALUES(@n,@d)", con)
            {
                Parameters = { new("@n", n), new("@d", dep) }
            }.ExecuteNonQuery();

            Pause("Course added");
        }
    }

    // ================= DEPARTMENTS =================
    static void ManageDepartments()
    {
        using SqlConnection con = new(cs);
        con.Open();

        var r = new SqlCommand("SELECT * FROM Departments", con).ExecuteReader();
        while (r.Read())
            Console.WriteLine($"{r["DepartmentID"]} - {r["DepartmentName"]}");
        r.Close();

        Console.Write("\nAdd new department? (y/n): ");
        if (Console.ReadKey().KeyChar == 'y')
        {
            Console.Write("\nName: ");
            string n = Console.ReadLine();

            new SqlCommand(
                "INSERT INTO Departments(DepartmentName) VALUES(@n)", con)
            { Parameters = { new("@n", n) } }.ExecuteNonQuery();

            Pause("Department added");
        }
    }

    // ================= HELPERS =================
    static bool Exists(string table, string col, int id)
    {
        using SqlConnection con = new(cs);
        con.Open();
        var cmd = new SqlCommand($"SELECT COUNT(*) FROM {table} WHERE {col}=@id", con);
        cmd.Parameters.AddWithValue("@id", id);
        return (int)cmd.ExecuteScalar() > 0;
    }

    static bool EnrollmentExists(int s, int c)
    {
        using SqlConnection con = new(cs);
        con.Open();
        var cmd = new SqlCommand(
            "SELECT COUNT(*) FROM Enrollments WHERE StudentID=@s AND CourseID=@c", con);
        cmd.Parameters.AddWithValue("@s", s);
        cmd.Parameters.AddWithValue("@c", c);
        return (int)cmd.ExecuteScalar() > 0;
    }

    static int ReadInt(string prompt)
    {
        while (true)
        {
            Console.Write(prompt);
            if (int.TryParse(Console.ReadLine(), out int v)) return v;
            Console.WriteLine("Invalid number.");
        }
    }

    static DateTime ReadDate(string prompt)
    {
        while (true)
        {
            Console.Write(prompt);
            if (DateTime.TryParseExact(Console.ReadLine(),
                "yyyy-MM-dd", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out DateTime d))
                return d;
            Console.WriteLine("Invalid date.");
        }
    }

    static void Pause(string msg = "Done")
    {
        Console.WriteLine("\n" + msg);
        Console.Write("Press any key...");
        Console.ReadKey();
    }
}
