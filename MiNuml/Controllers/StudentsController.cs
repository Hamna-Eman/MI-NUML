using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiNuml.Data;
using MiNuml.Models;
using MiNuml.Models.ViewModels;

namespace MiNuml.Controllers;

[Authorize(Roles = Roles.Staff)]
public class StudentsController : AppController
{
    private readonly AppDbContext _db;
    public StudentsController(AppDbContext db) => _db = db;

    public async Task<IActionResult> Index()
        => View(await _db.Students.OrderBy(s => s.StudentNumber).ToListAsync());

    // Quick Record: for a student who has no portal account yet
    [HttpGet]
    public IActionResult QuickRecord(string? sid) => View(new QuickRecordVm { StudentNumber = sid ?? "" });

    [HttpPost]
    public async Task<IActionResult> QuickRecord(QuickRecordVm vm)
    {
        if (!ModelState.IsValid) return View(vm);

        if (await _db.Students.AnyAsync(s => s.StudentNumber == vm.StudentNumber))
        {
            ModelState.AddModelError(nameof(vm.StudentNumber), "That Student ID already exists.");
            return View(vm);
        }

        var student = new Student
        {
            StudentNumber = vm.StudentNumber,
            FullName = vm.FullName.Trim(),
            Department = vm.Department.Trim(),
            Semester = vm.Semester ?? 1,
            IsRegistered = false
        };
        _db.Students.Add(student);
        if (!await TrySaveAsync(_db, "Sorry, the student could not be saved. Please try again.")) return View(vm);

        return RedirectToAction("Create", "Visits", new { studentId = student.Id });
    }

    // ---------- Update ----------
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var s = await _db.Students.FindAsync(id);
        if (s == null) return NotFound();
        return View(new StudentEditVm
        {
            Id = s.Id, FullName = s.FullName, Department = s.Department,
            Semester = s.Semester, BloodGroup = s.BloodGroup, Allergy = s.Allergy
        });
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, StudentEditVm vm)
    {
        var s = await _db.Students.Include(x => x.User).FirstOrDefaultAsync(x => x.Id == id);
        if (s == null) return NotFound();
        vm.Id = id;
        if (!ModelState.IsValid) return View(vm);

        s.FullName = vm.FullName.Trim();
        s.Department = vm.Department.Trim();
        s.Semester = vm.Semester ?? s.Semester;
        s.BloodGroup = string.IsNullOrWhiteSpace(vm.BloodGroup) ? "-" : vm.BloodGroup.Trim();
        s.Allergy = string.IsNullOrWhiteSpace(vm.Allergy) ? "None" : vm.Allergy.Trim();
        if (s.User != null) s.User.FullName = s.FullName;
        if (!await TrySaveAsync(_db, "Sorry, the student could not be updated. Please try again.")) return View(vm);

        Toast("Student updated");
        return RedirectToAction(nameof(Index));
    }

    // ---------- Delete (only a record with no account or history) ----------
    [HttpPost, Authorize(Roles = Roles.MedicalOfficer)]
    public async Task<IActionResult> Delete(int id)
    {
        var s = await _db.Students.FindAsync(id);
        if (s == null) return NotFound();
        if (s.IsRegistered
            || await _db.Visits.AnyAsync(v => v.StudentId == id)
            || await _db.Referrals.AnyAsync(r => r.StudentId == id))
            Toast("This student has an account or medical history, so it cannot be deleted");
        else
        {
            _db.Students.Remove(s);
            if (!await TrySaveAsync(_db, "Sorry, the student could not be deleted. Please try again.")) return RedirectToAction(nameof(Index));
            Toast("Student deleted");
        }
        return RedirectToAction(nameof(Index));
    }
}
