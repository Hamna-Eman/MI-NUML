using Microsoft.EntityFrameworkCore;
using MiNuml.Data;

namespace MiNuml.Services;

public record Count(string Name, int Value);
public record DeptHealth(string Name, string Group, int Sickness, int? Stress, int Visits,
    double Usual, string Status, string Tag, List<Count> Complaints);
public record CampusVm(int Sickness, int? Stress, int Visits, double Usual, List<DeptHealth> Departments);

/// Sickness: last 7 days against the average of the 12 weeks before (usual = 3, double = 6).
/// Stress: the highest level on the academic calendar today.
public class CampusHealth
{
    private readonly AppDbContext _db;
    public CampusHealth(AppDbContext db) => _db = db;

    public async Task<CampusVm> BuildAsync()
    {
        var today = DateTime.Today;
        var from = today.AddDays(-90);
        var visits = await _db.Visits.Where(v => v.VisitDate >= from)
            .Select(v => new { v.VisitDate, v.Complaint, v.Student!.Department }).ToListAsync();
        var events = await _db.CalendarEvents
            .Where(e => e.StartDate <= today && e.EndDate >= today).ToListAsync();
        var names = await _db.Students.Select(s => s.Department).Distinct().ToListAsync();

        int Age(DateTime d) => (today - d.Date).Days;
        int Level(int now, double usual)
        {
            var level = (int)Math.Min(10, Math.Round(3 * now / Math.Max(1, usual)));
            return now < 3 ? Math.Min(3, level) : level;   // one or two visits is not an outbreak
        }

        var list = names.Select(name =>
        {
            var mine = visits.Where(v => v.Department == name).ToList();
            var week = mine.Where(v => Age(v.VisitDate) is >= 0 and < 7).ToList();
            var usual = mine.Count(v => Age(v.VisitDate) is >= 7 and < 91) / 12.0;
            var active = events.Where(e => string.IsNullOrEmpty(e.Department) || e.Department == name)
                .OrderByDescending(e => e.StressLevel).FirstOrDefault();
            int sick = Level(week.Count, usual);
            int? stress = active?.StressLevel;

            var status = stress == null ? "nodata"
                : sick >= 5 && sick - stress >= 3 ? "check"
                : stress >= 6 ? "exam" : "ok";
            var tag = status switch
            {
                "nodata" => "No calendar", "check" => "Check",
                "exam" => active!.Title, _ => "Normal"
            };
            var complaints = week.GroupBy(v => v.Complaint.Trim()).OrderByDescending(g => g.Count())
                .Take(3).Select(g => new Count(g.Key, g.Count())).ToList();
            return new DeptHealth(name, GroupOf(name), sick, stress, week.Count, usual, status, tag, complaints);
        }).OrderByDescending(d => d.Sickness).ThenByDescending(d => d.Visits).ToList();

        var now = visits.Count(v => Age(v.VisitDate) is >= 0 and < 7);
        var normal = visits.Count(v => Age(v.VisitDate) is >= 7 and < 91) / 12.0;
        var known = list.Where(d => d.Stress != null).ToList();
        int? campusStress = known.Count == 0 ? null : (int)Math.Round(known.Average(d => d.Stress!.Value));
        return new CampusVm(Level(now, normal), campusStress, now, normal, list);
    }

    private static string GroupOf(string department)
    {
        var d = department.ToLower();
        bool Has(params string[] words) => words.Any(d.Contains);
        if (Has("computer", "software", "information tech", "artificial", "data")) return "Computing";
        if (Has("psych", "relations", "econom", "social")) return "Social sciences";
        if (Has("english", "language", "management", "bba", "media", "mass comm", "urdu")) return "Languages, management, media";
        return "Other departments";
    }
}
