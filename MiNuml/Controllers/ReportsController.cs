using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiNuml.Data;
using MiNuml.Models;
using MiNuml.Models.ViewModels;
using MiNuml.Services;

namespace MiNuml.Controllers;

[Authorize(Roles = Roles.MedicalOfficer)]
public class ReportsController : AppController
{
    private readonly AppDbContext _db;
    public ReportsController(AppDbContext db) => _db = db;

    // One bar on the chart = one whole day, month or year (Start is included, End is not)
    private record Slot(string Key, string Label, string Sub, DateTime Start, DateTime End);

    // period = daily / monthly / yearly (the buttons)
    // sel    = the bar that was clicked, e.g. "2026-12-07", "2026-12" or "2026" (empty = the latest bar)
    public async Task<IActionResult> Index(string period = "monthly", string? sel = null)
    {
        var today = DateTime.Today;
        period = Normalise(period);

        // 1. The bars of the chart
        var slots = Slots(period, today);
        var chosen = slots.FirstOrDefault(s => s.Key == sel) ?? slots.Last();   // unknown or missing -> latest bar

        var vm = new ReportsVm { Period = period };
        vm.Title = period == "daily" ? "Visits per day" : period == "yearly" ? "Visits per year" : "Visits per month";
        vm.PeriodName = period == "daily" ? "last 5 working days" : period == "yearly" ? "last 4 years" : "last 6 months";
        var first = slots.First().Start;
        var last = slots.Last().Start;
        vm.RangeLabel = period == "daily" ? $"{first:d MMM} - {last:d MMM yyyy}"
                      : period == "yearly" ? $"{first:yyyy} - {last:yyyy}"
                      : $"{first:MMM yyyy} - {last:MMM yyyy}";

        var end = slots.Last().End;
        var visitDates = await _db.Visits
            .Where(v => v.VisitDate >= first && v.VisitDate < end)
            .Select(v => v.VisitDate).ToListAsync();
        vm.Bars = slots.Select(s => new ReportBar
        {
            Key = s.Key,
            Label = s.Label,
            Sub = s.Sub,
            Value = visitDates.Count(d => d >= s.Start && d < s.End),
            Selected = s == chosen
        }).ToList();
        vm.Total = vm.Bars.Sum(b => b.Value);

        // 2. Medicines dispensed in the ONE selected day / month / year
        vm.SelLabel = period == "daily" ? chosen.Start.ToString("ddd d MMM yyyy")
                    : period == "yearly" ? chosen.Start.ToString("yyyy")
                    : chosen.Start.ToString("MMMM yyyy");
        vm.SelPhrase = (period == "daily" ? "on " : "in ") + vm.SelLabel;

        var dispensed = await _db.Visits
            .Where(v => v.VisitDate >= chosen.Start && v.VisitDate < chosen.End && v.MedicineId != null)
            .Select(v => new { Name = v.Medicine!.Name, v.Quantity })
            .ToListAsync();
        vm.MedTotal = dispensed.Sum(x => x.Quantity);
        vm.TopMedicines = dispensed.GroupBy(x => x.Name)
            .Select(g => (g.Key, g.Sum(x => x.Quantity)))
            .OrderByDescending(x => x.Item2).Take(4).ToList();

        return View(vm);
    }

    private static string Normalise(string p) => p == "daily" || p == "yearly" ? p : "monthly";

    // Builds the list of bars for the chosen period (oldest first)
    private static List<Slot> Slots(string period, DateTime today)
    {
        var inv = CultureInfo.InvariantCulture;   // keys always look the same, whatever the PC's language
        var slots = new List<Slot>();

        if (period == "daily")
        {
            // last 5 working days (Saturday and Sunday are skipped)
            foreach (var d in WorkingDays.Last(5, today))
                slots.Add(new Slot(d.ToString("yyyy-MM-dd", inv), d.ToString("ddd"), d.ToString("d MMM"), d, d.AddDays(1)));
        }
        else if (period == "yearly")
        {
            for (int y = today.Year - 3; y <= today.Year; y++)
                slots.Add(new Slot(y.ToString(inv), y.ToString(inv), "", new DateTime(y, 1, 1), new DateTime(y + 1, 1, 1)));
        }
        else
        {
            for (int m = 5; m >= 0; m--)
            {
                var start = new DateTime(today.Year, today.Month, 1).AddMonths(-m);
                slots.Add(new Slot(start.ToString("yyyy-MM", inv), start.ToString("MMM"), start.ToString("yyyy", inv), start, start.AddMonths(1)));
            }
        }
        return slots;
    }
}
