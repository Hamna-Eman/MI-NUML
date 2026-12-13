using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiNuml.Data;
using MiNuml.Models;
using MiNuml.Models.ViewModels;

namespace MiNuml.Controllers;

[Authorize]
public class ReferralsController : AppController
{
    private readonly AppDbContext _db;
    public ReferralsController(AppDbContext db) => _db = db;

    [Authorize(Roles = Roles.MedicalOfficer)]
    public async Task<IActionResult> Index()
        => View(await _db.Referrals.Include(r => r.Student)
            .OrderByDescending(r => r.ReferralDate).ThenByDescending(r => r.Id).ToListAsync());

    [HttpGet, Authorize(Roles = Roles.MedicalOfficer)]
    public IActionResult Create(string? sid) => View(new ReferralFormVm { StudentNumber = sid ?? "" });

    [HttpPost, Authorize(Roles = Roles.MedicalOfficer)]
    public async Task<IActionResult> Create(ReferralFormVm vm)
    {
        // Check the form first: an empty field is null and must not reach .Trim()
        if (!ModelState.IsValid) return View(vm);

        var number = vm.StudentNumber.Trim();
        var student = await _db.Students.FirstOrDefaultAsync(s => s.StudentNumber == number);
        if (student == null)
        {
            ModelState.AddModelError(nameof(vm.StudentNumber), "Student ID not found.");
            return View(vm);
        }

        var r = new Referral
        {
            StudentId = student!.Id,
            Facility = vm.Facility.Trim(),
            Reason = vm.Reason.Trim(),
            ReferralDate = DateTime.Today,
            Complaints = vm.Complaints,
            BpSystolic = vm.BpSystolic,
            BpDiastolic = vm.BpDiastolic,
            Pulse = vm.Pulse,
            Temperature = vm.Temperature,
            TreatmentGiven = vm.TreatmentGiven
        };
        _db.Referrals.Add(r);
        if (!await TrySaveAsync(_db, "Sorry, the referral could not be saved. Please try again.")) return View(vm);
        return RedirectToAction(nameof(Slip), new { id = r.Id });
    }

    [Authorize(Roles = Roles.MedicalOfficer)]
    public async Task<IActionResult> Details(int id)
    {
        var r = await _db.Referrals.Include(x => x.Student).FirstOrDefaultAsync(x => x.Id == id);
        return r == null ? NotFound() : View(r);
    }

    // Printable slip. Staff can edit it before printing; a student can only open their own.
    public async Task<IActionResult> Slip(int id)
    {
        var r = await _db.Referrals.Include(x => x.Student).FirstOrDefaultAsync(x => x.Id == id);
        if (r == null) return NotFound();
        if (CurrentRole == Roles.Student && r.StudentId != CurrentStudentId) return Forbid();
        if (CurrentRole == Roles.Dispenser) return Forbid();

        ViewBag.Editable = CurrentRole == Roles.MedicalOfficer;
        return View(r);
    }
}
