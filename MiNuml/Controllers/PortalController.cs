using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiNuml.Data;
using MiNuml.Models;
using MiNuml.Models.ViewModels;

namespace MiNuml.Controllers;

/// <summary>Everything a signed-in student can see: only their own data.</summary>
[Authorize(Roles = Roles.Student)]
public class PortalController : AppController
{
    private readonly AppDbContext _db;
    public PortalController(AppDbContext db) => _db = db;

    public async Task<IActionResult> Profile()
    {
        var id = CurrentStudentId;
        var student = await _db.Students.FindAsync(id);
        if (student == null) return NotFound();

        var visits = await _db.Visits.Include(v => v.Medicine)
            .Where(v => v.StudentId == student.Id).OrderByDescending(v => v.VisitDate).ToListAsync();

        return View(new PortalProfileVm
        {
            Student = student,
            VisitCount = visits.Count,
            ReferralCount = await _db.Referrals.CountAsync(r => r.StudentId == student.Id),
            Recent = visits.Take(4).ToList()
        });
    }

    [HttpGet]
    public async Task<IActionResult> EditProfile()
    {
        var s = await _db.Students.FindAsync(CurrentStudentId);
        if (s == null) return NotFound();
        return View(new ProfileEditVm { Department = s.Department, Semester = s.Semester, BloodGroup = s.BloodGroup, Allergy = s.Allergy });
    }

    [HttpPost]
    public async Task<IActionResult> EditProfile(ProfileEditVm vm)
    {
        var s = await _db.Students.FindAsync(CurrentStudentId);
        if (s == null) return NotFound();
        if (!ModelState.IsValid) return View(vm);

        // Name, Student ID and email stay as registered
        s.Department = vm.Department.Trim();
        s.Semester = vm.Semester ?? s.Semester;
        s.BloodGroup = string.IsNullOrWhiteSpace(vm.BloodGroup) ? "-" : vm.BloodGroup.Trim();
        s.Allergy = string.IsNullOrWhiteSpace(vm.Allergy) ? "None" : vm.Allergy.Trim();
        if (!await TrySaveAsync(_db, "Sorry, your profile could not be updated. Please try again.")) return View(vm);

        Toast("Profile updated");
        return RedirectToAction(nameof(Profile));
    }

    public async Task<IActionResult> History()
    {
        var id = CurrentStudentId;
        var visits = await _db.Visits.Include(v => v.Medicine).Include(v => v.Referral)
            .Where(v => v.StudentId == id).OrderByDescending(v => v.VisitDate).ToListAsync();
        return View(visits);
    }

    public async Task<IActionResult> Referrals()
    {
        var id = CurrentStudentId;
        var list = await _db.Referrals.Where(r => r.StudentId == id)
            .OrderByDescending(r => r.ReferralDate).ToListAsync();
        return View(list);
    }

    [HttpPost]
    public async Task<IActionResult> UploadPhoto(IFormFile? photo)
    {
        var student = await _db.Students.FindAsync(CurrentStudentId);
        if (student == null) return NotFound();

        if (photo == null || photo.Length == 0) Toast("Choose a picture first");
        else if (photo.Length > 2 * 1024 * 1024) Toast("Picture must be under 2 MB");
        else if (photo.ContentType != "image/jpeg" && photo.ContentType != "image/png") Toast("Only JPG or PNG pictures are allowed");
        else
        {
            using var ms = new MemoryStream();
            await photo.CopyToAsync(ms);
            student.Photo = ms.ToArray();
            student.PhotoContentType = photo.ContentType;
            if (!await TrySaveAsync(_db, "Sorry, your picture could not be saved. Please try again.")) return RedirectToAction(nameof(Profile));
            Toast("Profile picture saved");
        }
        return RedirectToAction(nameof(Profile));
    }

    [HttpPost]
    public async Task<IActionResult> RemovePhoto()
    {
        var student = await _db.Students.FindAsync(CurrentStudentId);
        if (student == null) return NotFound();
        student.Photo = null;
        student.PhotoContentType = null;
        if (!await TrySaveAsync(_db, "Sorry, your picture could not be removed. Please try again.")) return RedirectToAction(nameof(Profile));
        Toast("Picture removed");
        return RedirectToAction(nameof(Profile));
    }

    [HttpGet]
    public async Task<IActionResult> Photo()
    {
        var student = await _db.Students.FindAsync(CurrentStudentId);
        if (student?.Photo == null) return NotFound();
        return File(student.Photo, student.PhotoContentType ?? "image/jpeg");
    }
}
