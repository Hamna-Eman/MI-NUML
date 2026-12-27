using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiNuml.Data;
using MiNuml.Models;
using MiNuml.Models.ViewModels;

namespace MiNuml.Controllers;

public class AccountController : AppController
{
    private readonly AppDbContext _db;
    private readonly PasswordHasher<AppUser> _hasher = new();

    public AccountController(AppDbContext db) => _db = db;

    // ------------------------------------------------------------ sign in
    [HttpGet]
    public async Task<IActionResult> Login(string? returnUrl = null)
    {
        // Came back to Sign in while still signed in? Sign out first.
        if (User.Identity?.IsAuthenticated == true)
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);

            // Load the page again, now as a signed-out visitor, so no sidebar shows
            return RedirectToAction("Login", new { returnUrl });
        }

        return View(new LoginVm { ReturnUrl = returnUrl });
    }

    [HttpPost]
    public async Task<IActionResult> Login(LoginVm vm)
    {
        if (!ModelState.IsValid) return View(vm);

        var key = vm.Email.Trim().ToLower();
        // The user may type the NUML email or the Student ID
        var user = await _db.Users.Include(u => u.Student)
            .FirstOrDefaultAsync(u => u.Email.ToLower() == key || (u.Student != null && u.Student.StudentNumber == key));

        if (user == null || _hasher.VerifyHashedPassword(user, user.PasswordHash, vm.Password) == PasswordVerificationResult.Failed)
        {
            // Clear both boxes so the user types the details again
            ModelState.Clear();
            vm.Email = "";
            vm.Password = "";
            ModelState.AddModelError("", "Invalid email / Student ID or password.");
            return View(vm);
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.FullName),
            new(ClaimTypes.Role, user.Role)
        };
        if (user.StudentId != null) claims.Add(new Claim("StudentId", user.StudentId.Value.ToString()));

        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme)));

        if (!string.IsNullOrEmpty(vm.ReturnUrl) && Url.IsLocalUrl(vm.ReturnUrl)) return LocalRedirect(vm.ReturnUrl);
        return user.Role == Roles.Student
            ? RedirectToAction("Profile", "Portal")
            : RedirectToAction("Index", "Dashboard");
    }

    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Index", "Home");
    }

    public IActionResult Denied() => View();

    // ------------------------------------------------------- registration

    [HttpGet]
    public IActionResult Register() => View(new RegisterVm());

    [HttpPost]
    public async Task<IActionResult> Register(RegisterVm vm)
    {
        vm.StudentNumber = (vm.StudentNumber ?? "").Trim();
        vm.Email = (vm.Email ?? "").Trim().ToLower();

        if (ModelState.IsValid)
        {
            if (await _db.Users.AnyAsync(u => u.Email.ToLower() == vm.Email))
                ModelState.AddModelError(nameof(vm.Email), "This email is already registered. Please sign in.");
        }
        var student = ModelState.IsValid
            ? await _db.Students.Include(s => s.User).FirstOrDefaultAsync(s => s.StudentNumber == vm.StudentNumber)
            : null;
        if (student is { IsRegistered: true })
            ModelState.AddModelError(nameof(vm.StudentNumber), "This Student ID is already registered. Please sign in.");

        if (!ModelState.IsValid) return View(vm);

        // A student who was added earlier by "Quick Record" keeps their old visits
        if (student == null)
        {
            student = new Student { StudentNumber = vm.StudentNumber };
            _db.Students.Add(student);
        }
        student.FullName = vm.FullName.Trim();
        student.Department = vm.Department.Trim();
        student.Semester = vm.Semester ?? 1;
        student.Email = vm.Email;
        student.BloodGroup = string.IsNullOrWhiteSpace(vm.BloodGroup) ? "-" : vm.BloodGroup;
        student.Allergy = string.IsNullOrWhiteSpace(vm.Allergy) ? "None" : vm.Allergy.Trim();
        student.IsRegistered = true;

        var user = new AppUser { FullName = student.FullName, Email = vm.Email, Role = Roles.Student, Student = student };
        user.PasswordHash = _hasher.HashPassword(user, vm.Password);
        _db.Users.Add(user);
        if (!await TrySaveAsync(_db, "Sorry, your account could not be created. Please try again.")) return View(vm);

        Toast("Account created. You can sign in now.");
        return RedirectToAction(nameof(Login));
    }

    // ----------------------------------------------------- forgot password

    [HttpGet]
    public IActionResult ForgotPassword() => View(new ForgotVm());

    [HttpPost]
    public async Task<IActionResult> ForgotPassword(ForgotVm vm)
    {
        if (!ModelState.IsValid) return View(vm);

        var email = vm.Email.Trim().ToLower();
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email.ToLower() == email);
        if (user != null)
        {
            // Demo mode: no e-mail server, so the 6-digit code is shown on the next page.
            var code = Random.Shared.Next(100000, 1000000).ToString();
            user.ResetCode = code;
            user.ResetCodeExpiry = DateTime.Now.AddMinutes(15);
            if (!await TrySaveAsync(_db, "Sorry, the reset code could not be created. Please try again.")) return View(vm);
            TempData["DemoCode"] = code;
        }
        return RedirectToAction(nameof(ResetPassword), new { email });
    }

    [HttpGet]
    public IActionResult ResetPassword(string? email)
    {
        ViewBag.DemoCode = TempData.Peek("DemoCode");
        return View(new ResetVm { Email = email ?? "" });
    }

    [HttpPost]
    public async Task<IActionResult> ResetPassword(ResetVm vm)
    {
        ViewBag.DemoCode = TempData.Peek("DemoCode");
        if (!ModelState.IsValid) return View(vm);

        var email = vm.Email.Trim().ToLower();
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email.ToLower() == email);
        if (user == null || user.ResetCode != vm.Code || user.ResetCodeExpiry == null || user.ResetCodeExpiry < DateTime.Now)
        {
            ModelState.AddModelError(nameof(vm.Code), "That code is wrong or has expired.");
            return View(vm);
        }

        user.PasswordHash = _hasher.HashPassword(user, vm.NewPassword);
        user.ResetCode = null;
        user.ResetCodeExpiry = null;
        if (!await TrySaveAsync(_db, "Sorry, your password could not be updated. Please try again.")) return View(vm);
        TempData.Remove("DemoCode");

        Toast("Password updated. Please sign in.");
        return RedirectToAction(nameof(Login));
    }
    // DEMO ONLY: one-click sign-in without a password. Works only when running from Visual Studio (Development).
    [HttpPost]
    public async Task<IActionResult> DemoLogin(string role)
    {
        if (!HttpContext.RequestServices.GetRequiredService<IWebHostEnvironment>().IsDevelopment())
            return NotFound();

        var email = role switch
        {
            Roles.MedicalOfficer => "mo@numl.edu.pk",
            Roles.Dispenser => "dispenser@numl.edu.pk",
            _ => "aman@numl.edu.pk"
        };
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == email);
        if (user == null) return RedirectToAction(nameof(Login));

        var claims = new List<Claim>
     {
        new(ClaimTypes.NameIdentifier, user.Id.ToString()),
        new(ClaimTypes.Name, user.FullName),
        new(ClaimTypes.Role, user.Role)
     };
        if (user.StudentId != null) claims.Add(new Claim("StudentId", user.StudentId.Value.ToString()));

        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme)));

        return user.Role == Roles.Student
            ? RedirectToAction("Profile", "Portal")
            : RedirectToAction("Index", "Dashboard");
    }
}
    

