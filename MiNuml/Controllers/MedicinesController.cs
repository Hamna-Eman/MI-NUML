using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiNuml.Data;
using MiNuml.Models;

namespace MiNuml.Controllers;

[Authorize(Roles = Roles.Staff)]
public class MedicinesController : AppController
{
    private readonly AppDbContext _db;
    public MedicinesController(AppDbContext db) => _db = db;

    public async Task<IActionResult> Index()
    {
        ViewBag.Pending = await _db.RestockOrders.Include(o => o.Medicine)
            .Where(o => !o.IsReceived).OrderBy(o => o.OrderedOn).ToListAsync();
        return View(await _db.Medicines.OrderBy(m => m.Name).ToListAsync());
    }

    // The ordered stock has arrived: add it to the shelf
    [HttpPost, Authorize(Roles = Roles.MedicalOfficer)]
    public async Task<IActionResult> Receive(int id)
    {
        var order = await _db.RestockOrders.Include(o => o.Medicine).FirstOrDefaultAsync(o => o.Id == id);
        if (order == null || order.IsReceived) return RedirectToAction(nameof(Index));

        order.IsReceived = true;
        order.ReceivedOn = DateTime.Now;
        order.Medicine!.Stock += order.Quantity;
        if (!await TrySaveAsync(_db, "Sorry, the stock could not be updated. Please try again.")) return RedirectToAction(nameof(Index));

        Toast($"{order.Quantity} units of {order.Medicine.Name} added to stock");
        return RedirectToAction(nameof(Index));
    }

    // ---------- Create and Update (one form for both) ----------
    [HttpGet, Authorize(Roles = Roles.MedicalOfficer)]
    public IActionResult Create() => View("Form", new Medicine { ExpiryDate = DateTime.Today.AddYears(1) });

    [HttpGet, Authorize(Roles = Roles.MedicalOfficer)]
    public async Task<IActionResult> Edit(int id)
    {
        var med = await _db.Medicines.FindAsync(id);
        return med == null ? NotFound() : View("Form", med);
    }

    [HttpPost, Authorize(Roles = Roles.MedicalOfficer)]
    public async Task<IActionResult> Save([Bind("Id,Name,Stock,MinimumLevel,ExpiryDate")] Medicine input)
    {
        var name = (input.Name ?? "").Trim();
        if (await _db.Medicines.AnyAsync(m => m.Name == name && m.Id != input.Id))
            ModelState.AddModelError(nameof(input.Name), "This medicine already exists.");
        if (!ModelState.IsValid) return View("Form", input);

        var med = input.Id == 0 ? new Medicine() : await _db.Medicines.FindAsync(input.Id);
        if (med == null) return NotFound();
        med.Name = name;
        med.Stock = input.Stock;
        med.MinimumLevel = input.MinimumLevel;
        med.ExpiryDate = input.ExpiryDate;
        if (input.Id == 0) _db.Medicines.Add(med);
        if (!await TrySaveAsync(_db, "Sorry, the medicine could not be saved. Please try again.")) return View("Form", input);

        Toast($"{med.Name} saved");
        return RedirectToAction(nameof(Index));
    }

    // ---------- Delete ----------
    [HttpPost, Authorize(Roles = Roles.MedicalOfficer)]
    public async Task<IActionResult> Delete(int id)
    {
        var med = await _db.Medicines.FindAsync(id);
        if (med == null) return NotFound();
        if (await _db.Visits.AnyAsync(v => v.MedicineId == id))
            Toast($"{med.Name} is used in visit records, so it cannot be deleted");
        else
        {
            _db.Medicines.Remove(med);
            if (!await TrySaveAsync(_db, "Sorry, this medicine could not be deleted. It may still be used by other records.")) return RedirectToAction(nameof(Index));
            Toast($"{med.Name} deleted");
        }
        return RedirectToAction(nameof(Index));
    }
}
