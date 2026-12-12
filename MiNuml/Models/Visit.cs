using System.ComponentModel.DataAnnotations;

namespace MiNuml.Models;

public class Visit
{
    public int Id { get; set; }

    public int StudentId { get; set; }
    public Student? Student { get; set; }

    public DateTime VisitDate { get; set; } = DateTime.Now;

    [Required, StringLength(150)]
    public string Complaint { get; set; } = "";

    [StringLength(300)]
    public string? Description { get; set; }

    public int? MedicineId { get; set; }
    public Medicine? Medicine { get; set; }
    public int Quantity { get; set; }

    // Filled by the Medical Officer
    [StringLength(500)] public string? Observations { get; set; }
    [StringLength(500)] public string? Treatment { get; set; }

    [StringLength(100)]
    public string? RecordedBy { get; set; }

    public Referral? Referral { get; set; }
}
