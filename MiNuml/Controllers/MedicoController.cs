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
public class MedicoController : AppController
{
    private readonly AppDbContext _db;
    private readonly ForecastService _forecast;

    public MedicoController(AppDbContext db, ForecastService forecast)
    {
        _db = db;
        _forecast = forecast;
    }

    public async Task<IActionResult> Index(string? medicine = "all")
    {
        var forecasts = await _forecast.BuildAsync();
        var vm = new MedicoVm { Forecasts = forecasts, Selected = medicine ?? "all" };

        if (int.TryParse(vm.Selected, out var id) && forecasts.Any(f => f.Medicine.Id == id))
        {
            var f = forecasts.First(f => f.Medicine.Id == id);
            vm.History = f.History;
            vm.Linear = f.LinearPrediction;
            vm.Knn = f.KnnPrediction;
            vm.Stock = f.Medicine.Stock;
        }
        else
        {
            vm.Selected = "all";
            for (int i = 0; i < 12; i++) vm.History[i] = forecasts.Sum(f => f.History[i]);
            vm.Linear = ForecastService.Linear(vm.History);
            vm.Knn = ForecastService.Knn(vm.History, 3);
            vm.Stock = forecasts.Sum(f => f.Medicine.Stock);
        }
        vm.Predicted = (int)Math.Round((vm.Linear + vm.Knn) / 2.0);

        var today = DateTime.Today;
        for (int i = 0; i < 12; i++)
            vm.MonthLabels[i] = today.AddDays(-30 * (11 - i)).ToString("MMM", CultureInfo.InvariantCulture);

        ViewBag.Alerts = await new MedicoAlerts(_db).BuildAsync();
        ViewBag.Campus = await new CampusHealth(_db).BuildAsync();
        vm.Expiring = forecasts.Select(f => f.Medicine).Where(m => m.DaysToExpiry < 90).OrderBy(m => m.DaysToExpiry).ToList();
        ViewBag.PendingIds = (await _db.RestockOrders.Where(o => !o.IsReceived).Select(o => o.MedicineId).ToListAsync()).ToHashSet();
        return View(vm);
    }

    // Printable report for one health alert
    public async Task<IActionResult> Report(string title)
    {
        var alert = (await new MedicoAlerts(_db).BuildAsync()).FirstOrDefault(a => a.Title == title);
        return alert == null ? RedirectToAction(nameof(Index)) : View(alert);
    }

    // The Medical Officer approves an order; the quantity is recalculated on the server.
    [HttpPost]
    public async Task<IActionResult> Order(int medicineId)
    {
        var f = (await _forecast.BuildAsync()).FirstOrDefault(x => x.Medicine.Id == medicineId);
        if (f == null || f.Suggested <= 0) return RedirectToAction(nameof(Index));

        if (await _db.RestockOrders.AnyAsync(o => o.MedicineId == medicineId && !o.IsReceived))
        {
            Toast($"{f.Medicine.Name} already has a pending order");
            return RedirectToAction(nameof(Index));
        }
        _db.RestockOrders.Add(new RestockOrder { MedicineId = medicineId, Quantity = f.Suggested });
        if (!await TrySaveAsync(_db, "Sorry, the order could not be placed. Please try again.")) return RedirectToAction(nameof(Index));
        Toast($"Order placed: {f.Suggested} × {f.Medicine.Name}");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> OrderAll()
    {
        var pending = await _db.RestockOrders.Where(o => !o.IsReceived).Select(o => o.MedicineId).ToListAsync();
        var todo = (await _forecast.BuildAsync()).Where(f => f.Suggested > 0 && !pending.Contains(f.Medicine.Id)).ToList();
        foreach (var f in todo)
            _db.RestockOrders.Add(new RestockOrder { MedicineId = f.Medicine.Id, Quantity = f.Suggested });
        if (!await TrySaveAsync(_db, "Sorry, the orders could not be placed. Please try again.")) return RedirectToAction(nameof(Index));
        Toast(todo.Count > 0 ? $"{todo.Count} orders placed" : "Nothing to order");
        return RedirectToAction(nameof(Index));
    }
}
