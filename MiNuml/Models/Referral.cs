using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MiNuml.Models;

public class Referral
{
    public int Id { get; set; }

    public int StudentId { get; set; }
    public Student? Student { get; set; }

    public int? VisitId { get; set; }
    public Visit? Visit { get; set; }

    [Required, StringLength(300), Display(Name = "Reason / provisional diagnosis")]
    public string Reason { get; set; } = "";

    [Required, StringLength(150), Display(Name = "Hospital / facility")]
    public string Facility { get; set; } = "";

    public DateTime ReferralDate { get; set; } = DateTime.Today;

    [StringLength(300)] public string? Complaints { get; set; }
    public int? BpSystolic { get; set; }
    public int? BpDiastolic { get; set; }
    public int? Pulse { get; set; }
    [Column(TypeName = "decimal(5,1)")] public decimal? Temperature { get; set; }
    [StringLength(300)] public string? TreatmentGiven { get; set; }

    [NotMapped]
    public string RefNo => $"MI-{ReferralDate:yyyy}-{Id:0000}";
}
