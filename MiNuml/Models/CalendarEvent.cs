using System.ComponentModel.DataAnnotations;

namespace MiNuml.Models;

public class CalendarEvent
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string Title { get; set; } = "";

    // Empty means the event applies to every department
    [StringLength(100)]
    public string? Department { get; set; }

    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }

    [Range(0, 10)]
    public int StressLevel { get; set; }
}
