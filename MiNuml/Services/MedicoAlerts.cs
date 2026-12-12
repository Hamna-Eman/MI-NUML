using Microsoft.EntityFrameworkCore;
using MiNuml.Data;
using MiNuml.Models;

namespace MiNuml.Services;

public record HealthAlert(string Title, int Now, double Usual, string Unit, string Complaints, string Departments);

/// Compares the last 7 days with the 12 weeks before. The "usual" level is
/// recalculated from the newest records every time, so it adapts as data grows.
public class MedicoAlerts
{
    private readonly AppDbContext _db;
    public MedicoAlerts(AppDbContext db) => _db = db;

    public async Task<List<HealthAlert>> BuildAsync()
    {
        var from = DateTime.Today.AddDays(-90);
        var visits = await _db.Visits.Include(v => v.Student).Include(v => v.Medicine)
            .Where(v => v.VisitDate >= from).ToListAsync();
        var alerts = new List<HealthAlert>();

        void Check(Func<Visit, string?> key, Func<Visit, int> amount, string title, string unit, int minimum)
        {
            foreach (var g in visits.Where(v => key(v) != null).GroupBy(v => key(v)!))
            {
                var week = new double[13];                       // 0 = last 7 days
                foreach (var v in g)
                {
                    int w = (DateTime.Today - v.VisitDate.Date).Days / 7;
                    if (w is >= 0 and < 13) week[w] += amount(v);
                }
                var past = week.Skip(1).ToArray();
                double usual = past.Average();
                double spread = Math.Sqrt(past.Average(x => (x - usual) * (x - usual)));
                if (week[0] < minimum || week[0] <= usual + 2 * spread || week[0] < usual * 1.5) continue;

                var recent = g.Where(v => (DateTime.Today - v.VisitDate.Date).Days < 7).ToList();
                alerts.Add(new HealthAlert(string.Format(title, g.Key), (int)week[0], usual, unit,
                    Top(recent.Select(v => v.Complaint)),
                    Top(recent.Select(v => v.Student?.Department ?? "Unknown"))));
            }
        }

        Check(v => v.Medicine?.Name, v => v.Quantity, "Unusual use of {0}", "units", 10);
        Check(v => v.Student?.Department, v => 1, "More visits from {0}", "visits", 5);
        Check(v => v.Complaint.Trim().ToLower(), v => 1, "Rise in complaint: {0}", "visits", 5);
        return alerts;
    }

    private static string Top(IEnumerable<string> items) => string.Join(", ",
        items.GroupBy(x => x).OrderByDescending(g => g.Count()).Take(3).Select(g => $"{g.Key} ({g.Count()})"));
}
