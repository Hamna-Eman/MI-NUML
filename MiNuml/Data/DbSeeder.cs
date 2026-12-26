using Microsoft.AspNetCore.Identity;
using MiNuml.Models;
using MiNuml.Services;

namespace MiNuml.Data;

/// <summary>
/// Inserts demo data the first time the app runs (only when the tables are empty).
/// All demo accounts use the password:  Demo@123
/// </summary>
public static class DbSeeder
{
    public const string DemoPassword = "Demo@123";

    // SAMPLE dates, placed around today. Replace them with the official NUML academic calendar.
    private static void SeedCalendar(AppDbContext db)
    {
        if (db.CalendarEvents.Any()) return;
        var t = DateTime.Today;
        CalendarEvent E(string title, int from, int to, int level, string? dept = null) =>
            new() { Title = title, StartDate = t.AddDays(from), EndDate = t.AddDays(to), StressLevel = level, Department = dept };

        db.CalendarEvents.AddRange(
            E("Classes", -100, 60, 3),
            E("Midterms", -56, -49, 6),
            E("Finals", 21, 35, 8),
            E("Midterms", -3, 10, 7, "BS Information Technology"));
        db.SaveChanges();
    }

    // Sample students and visits for two more Computing departments. Runs once.
    public static void SeedComputing(AppDbContext db)
    {
        if (db.Students.Any(s => s.Department == "BS Artificial Intelligence" || s.Department == "BS Data Science")) return;

        void Add(string number, string name, string dept, int thisWeek, string complaint)
        {
            if (db.Students.Any(s => s.StudentNumber == number)) return;
            var student = new Student { StudentNumber = number, FullName = name, Department = dept, Semester = 3 };
            for (var week = 1; week <= 12; week++)
                student.Visits.Add(new Visit { VisitDate = DateTime.Today.AddDays(-7 * week - 2), Complaint = week % 2 == 0 ? "Headache" : "Cold", RecordedBy = "Dispenser" });
            for (var i = 0; i < thisWeek; i++)
                student.Visits.Add(new Visit { VisitDate = DateTime.Today.AddDays(-i - 1).AddHours(10), Complaint = complaint, RecordedBy = "Dispenser" });
            db.Students.Add(student);
        }

        Add("2258201", "Bilal Ahmed", "BS Artificial Intelligence", 2, "Headache");
        Add("2258202", "Mahnoor Raza", "BS Data Science", 1, "Cold");
        db.SaveChanges();
    }

    public static void Seed(AppDbContext db)
    {
        SeedCalendar(db);   // runs even if the other tables already have data

        if (db.Medicines.Any() || db.Students.Any()) return;

        var today = DateTime.Today;
        var hasher = new PasswordHasher<AppUser>();

        // ---------- Medicines (name, stock, minimum, expires in N days, typical monthly use) ----------
        // Chosen so the dashboard "Stock alert" shows every kind of row:
        //   Expired: Pyodine | Out of stock: Cough Syrup, Amoxicillin | Running low: Paracetamol, ORS Sachets | Expiring soon: Ibuprofen
        var medDefs = new (string Name, int Stock, int Min, int ExpDays, int Base)[]
        {
            ("Paracetamol", 8, 15, 150, 30),
            ("ORS Sachets", 5, 12, 120, 20),
            ("Ibuprofen", 35, 10, 20, 15),
            ("Cetirizine", 50, 10, 240, 12),
            ("Loperamide", 40, 10, 300, 10),
            ("Antacid", 30, 15, 200, 18),
            ("Cough Syrup", 0, 10, 100, 12),
            ("Amoxicillin", 0, 12, 180, 14),
            ("Pyodine", 25, 8, -10, 8),          // already expired
        };
        var meds = medDefs.Select(m => new Medicine
        {
            Name = m.Name, Stock = m.Stock, MinimumLevel = m.Min, ExpiryDate = today.AddDays(m.ExpDays)
        }).ToList();
        db.Medicines.AddRange(meds);

        // ---------- Students ----------
        var students = new List<Student>
        {
            new() { StudentNumber = "2258021", FullName = "Aman afzal",    Department = "BS Computer Science",      Semester = 5, Email = "aman@numl.edu.pk",  BloodGroup = "A+",  Allergy = "Dust",       IsRegistered = true },
            new() { StudentNumber = "2258094", FullName = "Izal khan", Department = "BS Computer Science",      Semester = 5, Email = "izal@numl.edu.pk", BloodGroup = "B+",  Allergy = "None",       IsRegistered = true },
            new() { StudentNumber = "2258015", FullName = "Ayesha Khan",   Department = "BS Software Engineering",  Semester = 4, Email = "ayesha@numl.edu.pk", BloodGroup = "O+",  Allergy = "Penicillin", IsRegistered = true },
            new() { StudentNumber = "2258033", FullName = "Hamza Ali",     Department = "BS Software Engineering",  Semester = 6, Email = "hamza@numl.edu.pk",  BloodGroup = "AB+", Allergy = "None",       IsRegistered = true },
            new() { StudentNumber = "2258101", FullName = "Usman Tariq",   Department = "BS Information Technology",Semester = 3, Email = null,                 BloodGroup = "O-",  Allergy = "None",       IsRegistered = false },
            new() { StudentNumber = "2258120", FullName = "Sana Malik",    Department = "BS Computer Science",      Semester = 2, Email = "sana@numl.edu.pk",   BloodGroup = "B-",  Allergy = "Peanuts",    IsRegistered = true },
        };
        db.Students.AddRange(students);

        // ---------- Users ----------
        var users = new List<AppUser>
        {
            new() { FullName = "Medical Officer", Email = "mo@numl.edu.pk",        Role = Roles.MedicalOfficer },
            new() { FullName = "Dispenser",       Email = "dispenser@numl.edu.pk", Role = Roles.Dispenser },
        };
        foreach (var s in students.Where(s => s.IsRegistered))
            users.Add(new AppUser { FullName = s.FullName, Email = s.Email!, Role = Roles.Student, Student = s });
        foreach (var u in users) u.PasswordHash = hasher.HashPassword(u, DemoPassword);
        db.Users.AddRange(users);

        // ---------- Visits: 12 x 30-day periods of history so Medico has something to learn from ----------
        var rnd = new Random(42);

        // The MI Room works Monday to Friday: pick a random day in 30-day period b, and try again if it is a Saturday or Sunday
        DateTime RandomWorkDay(int b)
        {
            DateTime d;
            do { d = today.AddDays(-(30 * b + rnd.Next(1, 30))); } while (WorkingDays.IsWeekend(d));
            return d;
        }
        var complaints = new Dictionary<string, string[]>
        {
            ["Paracetamol"] = new[] { "Fever", "Headache", "Body ache" },
            ["ORS Sachets"] = new[] { "Diarrhoea", "Dehydration" },
            ["Ibuprofen"] = new[] { "Body pain", "Injury", "Toothache" },
            ["Cetirizine"] = new[] { "Allergy", "Cold" },
            ["Loperamide"] = new[] { "Diarrhoea" },
            ["Antacid"] = new[] { "Stomach pain", "Acidity" },
            ["Cough Syrup"] = new[] { "Cough", "Sore throat" },
            ["Amoxicillin"] = new[] { "Throat infection", "Tooth infection" },
            ["Pyodine"] = new[] { "Wound", "Minor cut" },
        };
        var visits = new List<Visit>();

        for (int b = 0; b < 12; b++)               // b = 0 is the most recent 30 days
        {
            int k = 11 - b;                         // k = 0 oldest ... 11 newest
            for (int i = 0; i < meds.Count; i++)
            {
                double noise = 1 + (rnd.NextDouble() - 0.5) * 0.4;
                int target = (int)Math.Max(2, Math.Round(medDefs[i].Base * (0.62 + k * 0.032) * noise));
                while (target > 0)
                {
                    int q = Math.Min(target, rnd.Next(1, 4));
                    target -= q;
                    var list = complaints[meds[i].Name];
                    visits.Add(new Visit
                    {
                        Student = students[rnd.Next(students.Count)],
                        VisitDate = RandomWorkDay(b).AddHours(8 + rnd.Next(0, 8)),
                        Complaint = list[rnd.Next(list.Length)],
                        Medicine = meds[i],
                        Quantity = q,
                        RecordedBy = "Dispenser"
                    });
                }
            }
            // a few visits where no medicine was needed
            for (int n = 0; n < 4; n++)
                visits.Add(new Visit
                {
                    Student = students[rnd.Next(students.Count)],
                    VisitDate = RandomWorkDay(b).AddHours(8 + rnd.Next(0, 8)),
                    Complaint = n % 2 == 0 ? "Check-up" : "Dizziness",
                    Quantity = 0,
                    RecordedBy = "Medical Officer"
                });
        }

        // ---------- Two outbreaks in the last 7 days, so Medico AI raises health alerts ----------
        // (Medico compares the last 7 days with the 12 weeks before; these jump far above normal.)
        DateTime RecentWorkDay()
        {
            DateTime d;
            do { d = today.AddDays(-rnd.Next(0, 7)); } while (WorkingDays.IsWeekend(d));
            return d;
        }
        var csStudents = students.Where(s => s.Department == "BS Computer Science").ToList();
        var seStudents = students.Where(s => s.Department == "BS Software Engineering").ToList();

        // 1) Flu / fever in Computer Science  ->  "Unusual use of Paracetamol",
        //    "More visits from BS Computer Science", "Rise in complaint: fever"
        for (int n = 0; n < 18; n++)
            visits.Add(new Visit
            {
                Student = csStudents[rnd.Next(csStudents.Count)],
                VisitDate = RecentWorkDay().AddHours(8 + rnd.Next(0, 7)),
                Complaint = "Fever", Medicine = meds.First(m => m.Name == "Paracetamol"),
                Quantity = 2, RecordedBy = "Dispenser"
            });

        // 2) Stomach infection in Software Engineering  ->  "Unusual use of ORS Sachets",
        //    "More visits from BS Software Engineering", "Rise in complaint: diarrhoea"
        for (int n = 0; n < 12; n++)
            visits.Add(new Visit
            {
                Student = seStudents[rnd.Next(seStudents.Count)],
                VisitDate = RecentWorkDay().AddHours(8 + rnd.Next(0, 7)),
                Complaint = "Diarrhoea", Medicine = meds.First(m => m.Name == "ORS Sachets"),
                Quantity = 2, RecordedBy = "Dispenser"
            });

        // ---------- Recent visits that match the prototype ----------
        Student S(string no) => students.First(s => s.StudentNumber == no);
        Medicine M(string name) => meds.First(m => m.Name == name);

        visits.Add(new Visit { Student = S("2258033"), VisitDate = WorkingDays.OnOrBefore(today).AddHours(9),   Complaint = "Fever",        Medicine = M("Paracetamol"), Quantity = 2, RecordedBy = "Dispenser" });
        visits.Add(new Visit { Student = S("2258015"), VisitDate = WorkingDays.OnOrBefore(today.AddDays(-2)).AddHours(11),  Complaint = "Stomach Pain", Medicine = M("Antacid"), Quantity = 1, RecordedBy = "Dispenser" });
        visits.Add(new Visit { Student = S("2258021"), VisitDate = WorkingDays.OnOrBefore(today.AddDays(-5)).AddHours(10),  Complaint = "Headache",    Medicine = M("Paracetamol"), Quantity = 1, RecordedBy = "Dispenser" });
        var vFever = new Visit { Student = S("2258021"), VisitDate = WorkingDays.OnOrBefore(today.AddDays(-9)).AddHours(10), Complaint = "Severe Fever", Medicine = M("Paracetamol"), Quantity = 2, RecordedBy = "Medical Officer", Observations = "High fever and body aches", Treatment = "Paracetamol, 2 tablets" };
        var vDizzy = new Visit { Student = S("2258094"), VisitDate = WorkingDays.OnOrBefore(today.AddDays(-10)).AddHours(12), Complaint = "Dizziness", Quantity = 0, RecordedBy = "Medical Officer", Observations = "Dizziness, low BP", Treatment = "Rest and fluids" };
        var vInjury = new Visit { Student = S("2258015"), VisitDate = WorkingDays.OnOrBefore(today.AddDays(-11)).AddHours(13), Complaint = "Injury", Quantity = 0, RecordedBy = "Medical Officer", Observations = "Ankle injury", Treatment = "First aid given" };
        visits.AddRange(new[] { vFever, vDizzy, vInjury });
        db.Visits.AddRange(visits);

        // ---------- Referrals ----------
        db.Referrals.AddRange(
            new Referral { Student = S("2258021"), Visit = vFever,  Reason = "Severe Fever",                Facility = "PIMS Islamabad",  ReferralDate = vFever.VisitDate.Date,  Complaints = "Fever and body aches", BpSystolic = 120, BpDiastolic = 80, Pulse = 98, Temperature = 102m, TreatmentGiven = "Paracetamol, 2 tablets" },
            new Referral { Student = S("2258094"), Visit = vDizzy,  Reason = "Further Medical Examination", Facility = "PIMS Islamabad",  ReferralDate = vDizzy.VisitDate.Date,  Complaints = "Dizziness",            BpSystolic = 100, BpDiastolic = 65, Pulse = 80, Temperature = 98.4m, TreatmentGiven = "Rest and fluids" },
            new Referral { Student = S("2258015"), Visit = vInjury, Reason = "Injury",                      Facility = "Nearby Hospital", ReferralDate = vInjury.VisitDate.Date, Complaints = "Ankle injury",         TreatmentGiven = "First aid given" });

        db.SaveChanges();
    }
}
