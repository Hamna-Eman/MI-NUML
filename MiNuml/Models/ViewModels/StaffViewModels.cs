using System.ComponentModel.DataAnnotations;

namespace MiNuml.Models.ViewModels;

public class DashboardVm
{
    public DateTime Today { get; set; } = DateTime.Today;
    public string RoleName { get; set; } = "";
    public int VisitsToday { get; set; }
    public int Low { get; set; }
    public int Expiring { get; set; }
    public int OutOfStock { get; set; }
    public List<(string Day, int Count)> Week { get; set; } = new();
    public List<(string Name, int Count)> TopComplaints { get; set; } = new();
    public List<Medicine> Medicines { get; set; } = new();
    public List<Visit> RecentVisits { get; set; } = new();
    public string AlertText { get; set; } = "";
    public List<StockAlertRow> AlertRows { get; set; } = new();
}

public class VisitsIndexVm
{
    public string? Query { get; set; }
    public Student? Student { get; set; }
    public bool Searched { get; set; }
    public List<Visit> Recent { get; set; } = new();
}

public class AddVisitVm
{
    public int StudentId { get; set; }
    public Student? Student { get; set; }

    [Required(ErrorMessage = "Complaint is required"), StringLength(150)]
    public string Complaint { get; set; } = "";

    public int? MedicineId { get; set; }

    [Range(0, 500, ErrorMessage = "Quantity must be between 0 and 500")]
    public int Quantity { get; set; }

    [StringLength(300)] public string? Description { get; set; }

    // Medical Officer only
    [StringLength(500)] public string? Observations { get; set; }
    [StringLength(500)] public string? Treatment { get; set; }
    [StringLength(300)] public string? ReferralReason { get; set; }
    [StringLength(150)] public string? ReferralFacility { get; set; }

    public List<Medicine> Medicines { get; set; } = new();
}

public class QuickRecordVm
{
    [Required(ErrorMessage = "Student ID is required")]
    [RegularExpression(@"^\d{1,7}$", ErrorMessage = "Student ID: numbers only")]
    [Display(Name = "Student ID")]
    public string StudentNumber { get; set; } = "";

    [Required(ErrorMessage = "Student name is required")]
    [RegularExpression(@"^[A-Za-z .]+$", ErrorMessage = "Name: letters only")]
    [StringLength(100), Display(Name = "Student name")]
    public string FullName { get; set; } = "";

    [Required(ErrorMessage = "Department is required"), StringLength(100)]
    public string Department { get; set; } = "";

    [Required(ErrorMessage = "Semester is required")]
    [Range(1, 8, ErrorMessage = "Semester is required")]
    public int? Semester { get; set; }
}

public class ReferralFormVm
{
    [Required(ErrorMessage = "Student ID is required")]
    [RegularExpression(@"^\d{1,7}$", ErrorMessage = "Student ID: numbers only")]
    [Display(Name = "Student ID")]
    public string StudentNumber { get; set; } = "";

    [Required(ErrorMessage = "Hospital / clinic is required"), StringLength(150)]
    public string Facility { get; set; } = "";

    [Required(ErrorMessage = "Reason / diagnosis is required"), StringLength(300)]
    public string Reason { get; set; } = "";

    [StringLength(300)] public string? Complaints { get; set; }
    public int? BpSystolic { get; set; }
    public int? BpDiastolic { get; set; }
    public int? Pulse { get; set; }
    public decimal? Temperature { get; set; }
    [StringLength(300)] public string? TreatmentGiven { get; set; }
}

public class MedicoVm
{
    public List<MiNuml.Services.MedicineForecast> Forecasts { get; set; } = new();
    public string Selected { get; set; } = "all";
    public int[] History { get; set; } = new int[12];
    public int Linear { get; set; }
    public int Knn { get; set; }
    public int Predicted { get; set; }
    public int Stock { get; set; }
    public string[] MonthLabels { get; set; } = new string[12];
    public List<Medicine> Expiring { get; set; } = new();
}

/// <summary>One clickable bar of the Reports chart (one day, one month or one year).</summary>
public class ReportBar
{
    public string Key { get; set; } = "";     // goes into the link, e.g. "2026-12-07", "2026-12" or "2026"
    public string Label { get; set; } = "";   // e.g. "Mon"
    public string Sub { get; set; } = "";     // small text under the label, e.g. "7 Dec"
    public int Value { get; set; }            // visits in that day / month / year
    public bool Selected { get; set; }        // the bar whose medicines are shown below
}

public class ReportsVm
{
    public string Period { get; set; } = "monthly";
    public string Title { get; set; } = "";
    public string RangeLabel { get; set; } = "";   // e.g. "7 Dec - 11 Dec 2026"
    public string PeriodName { get; set; } = "";   // e.g. "last 5 working days"
    public List<ReportBar> Bars { get; set; } = new();
    public int Total { get; set; }

    // Medicines dispensed in the ONE selected day / month / year
    public string SelLabel { get; set; } = "";     // e.g. "Mon 7 Dec 2026"
    public string SelPhrase { get; set; } = "";    // e.g. "on Mon 7 Dec 2026"
    public int MedTotal { get; set; }              // all units dispensed in that period
    public List<(string Name, int Units)> TopMedicines { get; set; } = new();
}

public class PortalProfileVm
{
    public Student Student { get; set; } = null!;
    public int VisitCount { get; set; }
    public int ReferralCount { get; set; }
    public List<Visit> Recent { get; set; } = new();
}

/// <summary>What a student may change on their own profile.</summary>
public class ProfileEditVm
{
    [Required(ErrorMessage = "Department is required"), StringLength(100)]
    public string Department { get; set; } = "";

    [Required(ErrorMessage = "Semester is required")]
    [Range(1, 8, ErrorMessage = "Semester is required")]
    public int? Semester { get; set; }

    [Display(Name = "Blood group")]
    public string BloodGroup { get; set; } = "-";

    [StringLength(100)]
    public string? Allergy { get; set; }
}

/// <summary>The Medical Officer can also correct the name.</summary>
public class StudentEditVm : ProfileEditVm
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Full name is required")]
    [RegularExpression(@"^[A-Za-z .]+$", ErrorMessage = "Name: letters only")]
    [StringLength(100)]
    [Display(Name = "Full name")]
    public string FullName { get; set; } = "";
}
public record StockAlertRow(string Kind, string Label, string Names);   // Kind: expired | out | low | soon
