using System.ComponentModel.DataAnnotations;

namespace MiNuml.Models;

public class Student
{
    public int Id { get; set; }

    [Required, StringLength(10), Display(Name = "Student ID")]
    public string StudentNumber { get; set; } = "";

    [Required, StringLength(100), Display(Name = "Full name")]
    public string FullName { get; set; } = "";

    [Required, StringLength(100)]
    public string Department { get; set; } = "";

    [Range(1, 8)]
    public int Semester { get; set; } = 1;

    [StringLength(100), Display(Name = "NUML email")]
    public string? Email { get; set; }

    [StringLength(5), Display(Name = "Blood group")]
    public string BloodGroup { get; set; } = "-";

    [StringLength(100)]
    public string Allergy { get; set; } = "None";

    /// <summary>True when the student has created a portal account.</summary>
    public bool IsRegistered { get; set; }

    public byte[]? Photo { get; set; }
    [StringLength(50)]
    public string? PhotoContentType { get; set; }

    // Navigation properties (relationships)
    public AppUser? User { get; set; }                       // 1 : 0..1
    public ICollection<Visit> Visits { get; set; } = new List<Visit>();         // 1 : many
    public ICollection<Referral> Referrals { get; set; } = new List<Referral>(); // 1 : many
}
