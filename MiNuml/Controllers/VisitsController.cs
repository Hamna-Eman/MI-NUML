using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiNuml.Data;
using MiNuml.Models;
using MiNuml.Models.ViewModels;

namespace MiNuml.Controllers;

[Authorize(Roles = Roles.Staff)]
public class VisitsController : AppController
{
    private readonly AppDbContext _db;
    public VisitsController(AppDbContext db) => _db = db;

    // Find a student by ID, list recent visits
    public async Task<IActionResult> Index(string? sid)
    {
        var vm = new VisitsIndexVm { Query = sid?.Trim() };

        if (!string.IsNullOrEmpty(vm.Query))
        {
            vm.Searched = true;
            if (System.Text.RegularExpressions.Regex.IsMatch(vm.Query, @"^\d{1,7}$"))
                vm.Student = await _db.Students.FirstOrDefaultAsync(s => s.StudentNumber == vm.Query);
            else
                ViewBag.SearchError = "Student ID: numbers only";
        }

        vm.Recent = await _db.Visits.Include(v => v.Student)
            .OrderByDescending(v => v.VisitDate).Take(10).ToListAsync();
        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> Create(int studentId)
    {
        var student = await _db.Students.FindAsync(studentId);
        if (student == null) return NotFound();
        return View(await BuildForm(new AddVisitVm { StudentId = studentId }, student));
    }

    [HttpPost]
    public async Task<IActionResult> Create(AddVisitVm vm)
    {
        var student = await _db.Students.FindAsync(vm.StudentId);
        if (student == null) return NotFound();
        bool isMo = CurrentRole == Roles.MedicalOfficer;

        Medicine? med = null;
        if (vm.MedicineId != null)
        {
            med = await _db.Medicines.FindAsync(vm.MedicineId);
            if (med == null) ModelState.AddModelError(nameof(vm.MedicineId), "Medicine not found.");
            else if (med.DaysToExpiry < 0) ModelState.AddModelError(nameof(vm.MedicineId), "This medicine has expired.");   // new
            else if (vm.Quantity < 1) ModelState.AddModelError(nameof(vm.Quantity), "Enter a quantity of 1 or more.");
            else if (vm.Quantity > med.Stock) ModelState.AddModelError(nameof(vm.Quantity), $"Only {med.Stock} in stock.");
        } 
        if (isMo && !string.IsNullOrWhiteSpace(vm.ReferralReason) && string.IsNullOrWhiteSpace(vm.ReferralFacility))
            ModelState.AddModelError(nameof(vm.ReferralFacility), "Enter the hospital or facility.");

        if (!ModelState.IsValid) return View(await BuildForm(vm, student));

        var visit = new Visit
        {
            StudentId = student.Id,
            VisitDate = DateTime.Now,
            Complaint = vm.Complaint.Trim(),
            MedicineId = med?.Id,
            Quantity = med != null ? vm.Quantity : 0,
            Description = isMo ? null : vm.Description,
            Observations = isMo ? vm.Observations : null,
            Treatment = isMo ? vm.Treatment : null,
            RecordedBy = CurrentName
        };
        if (med != null) med.Stock -= vm.Quantity;
        _db.Visits.Add(visit);

        bool referred = isMo && !string.IsNullOrWhiteSpace(vm.ReferralReason);
        if (referred)
        {
            _db.Referrals.Add(new Referral
            {
                StudentId = student.Id,
                Visit = visit,
                Reason = vm.ReferralReason!.Trim(),
                Facility = vm.ReferralFacility!.Trim(),
                ReferralDate = DateTime.Today,
                Complaints = visit.Complaint,
                TreatmentGiven = vm.Treatment
            });
        }
        if (!await TrySaveAsync(_db, "Sorry, the visit could not be saved. Please try again.")) return View(await BuildForm(vm, student));

        Toast("Visit added" + (referred ? " and referral created" : ""));
        return RedirectToAction(nameof(Index), new { sid = student.StudentNumber });
    }

    private async Task<AddVisitVm> BuildForm(AddVisitVm vm, Student student)
    {
        vm.Student = student;
        vm.Medicines = await _db.Medicines.OrderBy(m => m.Name).ToListAsync();
        return vm;
    }
}
