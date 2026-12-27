using Microsoft.EntityFrameworkCore;
using MiNuml.Data;
using MiNuml.Models;

namespace MiNuml.Services;

public record HealthAlert(string Title, int Now, double Usual, string Unit, string Complaints, string Departments, string Note = "");

/// Health alerts are worked out for each department. Two kinds:
///   1. More visits from a department
///   2. A complaint that is rising inside a department
/// The last 7 days are compared with the 12 weeks before. The department's own stress level
/// (from the academic calendar) raises the "expected" level, so exam weeks need a bigger jump.
/// Medicine use is no longer an alert type (stock alerts are separate).
public class MedicoAlerts
{
    private readonly AppDbContext _db;
    public MedicoAlerts(AppDbContext db) => _db = db;

    public async Task<List<HealthAlert>> BuildAsync()
    {
        var today = DateTime.Today;
        var from = today.AddDays(-90);
        var visits = await _db.Visits.Include(v => v.Student)
            .Where(v => v.VisitDate >= from).ToListAsync();
        var events = await _db.CalendarEvents
            .Where(e => e.StartDate <= today && e.EndDate >= today).ToListAsync();
        var alerts = new List<HealthAlert>();

        // number of visits in each of the last 13 weeks (0 = last 7 days)
        double[] Weekly(IEnumerable<Visit> list)
        {
            var week = new double[13];
            foreach (var v in list)
            {
                int w = (today - v.VisitDate.Date).Days / 7;
                if (w is >= 0 and < 13) week[w]++;
            }
            return week;
        }

        // Same rule as before, but "usual" and its spread are multiplied by the stress factor
        bool Unusual(double[] week, int minimum, double factor, out double usualOut)
        {
            var past = week.Skip(1).ToArray();
            double usual = past.Average();
            double spread = Math.Sqrt(past.Average(x => (x - usual) * (x - usual)));
            usualOut = usual;
            double expected = usual * factor, margin = spread * factor;
            return week[0] >= minimum && week[0] > expected + 2 * margin && week[0] >= 1.5 * expected;
        }

        foreach (var dept in visits.Where(v => !string.IsNullOrEmpty(v.Student?.Department))
                                   .GroupBy(v => v.Student!.Department))
        {
            var name = dept.Key;
            var all = dept.ToList();
            var deptWeek = Weekly(all);

            // Stress: the highest level of the calendar events running today for this department
            int? stress = events.Where(e => string.IsNullOrEmpty(e.Department) || e.Department == name)
                                .Select(e => (int?)e.StressLevel).Max();
            double factor = Factor(stress);
            var note = NoteFor(stress, factor, deptWeek);

            var recent = all.Where(v => (today - v.VisitDate.Date).Days < 7).ToList();
            var topComplaints = Top(recent.Select(v => v.Complaint));

            // 1. More visits from this department
            if (Unusual(deptWeek, 5, factor, out var deptUsual))
                alerts.Add(new HealthAlert($"More visits from {name}", (int)deptWeek[0], deptUsual, "visits",
                    topComplaints, name, note));

            // 2. A complaint that is rising inside this department
            foreach (var c in all.GroupBy(v => v.Complaint.Trim().ToLower()))
            {
                var cWeek = Weekly(c);
                if (Unusual(cWeek, 4, factor, out var cUsual))
                    alerts.Add(new HealthAlert($"Rise in {c.Key}: {name}", (int)cWeek[0], cUsual, "visits",
                        c.Key, name, note));
            }
        }

        return alerts.OrderByDescending(a => a.Now / Math.Max(1, a.Usual)).ToList();
    }

    // No stress data or normal class weeks (level 3 or less): factor 1. Level 10: expect 1.5 times more.
    private static double Factor(int? stress) =>
        stress is int s ? 1 + Math.Max(0, s - 3) / 7.0 * 0.5 : 1;

    // Same scale as the sickness meter: a usual week = 3, double = 6, at most 10
    private static int Sickness(double now, double usual)
    {
        var level = (int)Math.Min(10, Math.Round(3 * now / Math.Max(1, usual)));
        return now < 3 ? Math.Min(3, level) : level;
    }

    private static string NoteFor(int? stress, double factor, double[] week)
    {
        if (stress == null) return "No calendar event today, so the normal limit was used.";
        var text = factor > 1
            ? $"Stress level {stress}: the alert limit was raised by {Math.Round((factor - 1) * 100)}%."
            : $"Stress level {stress}: the normal limit was used.";
        int sick = Sickness(week[0], week.Skip(1).Average());
        if (sick - stress >= 3) text += $" Sickness level {sick} is {sick - stress} points above what stress explains.";
        return text;
    }

    private static string Top(IEnumerable<string> items) => string.Join(", ",
        items.GroupBy(x => x.Trim().ToLower()).OrderByDescending(g => g.Count()).Take(3).Select(g => $"{g.Key} ({g.Count()})"));
}
