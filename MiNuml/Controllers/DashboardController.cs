using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiNuml.Data;
using MiNuml.Models;
using MiNuml.Models.ViewModels;
using MiNuml.Services;

namespace MiNuml.Controllers;

[Authorize(Roles = Roles.Staff)]
public class DashboardController : AppController
{
    private readonly AppDbContext _db;
    public DashboardController(AppDbContext db) => _db = db;

    public async Task<IActionResult> Index()
    {
        var today = DateTime.Today;
        var meds = await _db.Medicines.OrderBy(m => m.Id).ToListAsync();

        var vm = new DashboardVm
        {
            Today = today,
            RoleName = Roles.Display(CurrentRole),
            Medicines = meds,
            VisitsToday = await _db.Visits.CountAsync(v => v.VisitDate >= today && v.VisitDate < today.AddDays(1)),
            Low = meds.Count(m => m.Status == StockStatus.Low),
            Expiring = meds.Count(m => m.Status == StockStatus.Expiring),
            OutOfStock = meds.Count(m => m.Status == StockStatus.OutOfStock)
        };

        // Visits per day, last 5 working days (Monday to Friday)
        var days = WorkingDays.Last(5, today);
        var firstDay = days.First();
        var endDay = days.Last().AddDays(1);
        var weekDates = await _db.Visits
            .Where(v => v.VisitDate >= firstDay && v.VisitDate < endDay)
            .Select(v => v.VisitDate).ToListAsync();
        foreach (var day in days)
            vm.Week.Add((day.ToString("ddd"), weekDates.Count(x => x.Date == day)));

        // Top complaints, last 30 days
        var since = today.AddDays(-30);
        var top = await _db.Visits.Where(v => v.VisitDate >= since)
            .GroupBy(v => v.Complaint)
            .Select(g => new { Name = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count).Take(4).ToListAsync();
        vm.TopComplaints = top.Select(t => (t.Name, t.Count)).ToList();

        vm.RecentVisits = await _db.Visits.Include(v => v.Student)
            .OrderByDescending(v => v.VisitDate).Take(5).ToListAsync();

        // Text for the stock alert box (Medical Officer only)
        var parts = new List<string>();
        string Join(IEnumerable<string> n) => string.Join(", ", n);
        var outs = meds.Where(m => m.Status == StockStatus.OutOfStock).Select(m => m.Name).ToList();
        var lows = meds.Where(m => m.Status == StockStatus.Low).Select(m => m.Name).ToList();
        var exps = meds.Where(m => m.Status == StockStatus.Expiring).Select(m => m.Name).ToList();
        if (outs.Any()) parts.Add($"{Join(outs)} {(outs.Count == 1 ? "is" : "are")} out of stock.");
        if (lows.Any()) parts.Add($"{Join(lows)} {(lows.Count == 1 ? "is" : "are")} running low.");
        if (exps.Any()) parts.Add($"{Join(exps)} {(exps.Count == 1 ? "expires" : "expire")} soon.");
        var expired = meds.Where(m => m.Status == StockStatus.Expired).Select(m => m.Name).ToList();
        if (expired.Any()) parts.Add($"{Join(expired)} {(expired.Count == 1 ? "has" : "have")} expired.");
        vm.AlertText = string.Join(" ", parts);
        // Rows for the new stock alert card (most serious first)
        if (expired.Any()) vm.AlertRows.Add(new("expired", "Expired", Join(expired)));
        if (outs.Any()) vm.AlertRows.Add(new("out", "Out of stock", Join(outs)));
        if (lows.Any()) vm.AlertRows.Add(new("low", "Running low", Join(lows)));
        if (exps.Any()) vm.AlertRows.Add(new("soon", "Expiring soon", Join(exps)));

        return View(vm);
    }
}
