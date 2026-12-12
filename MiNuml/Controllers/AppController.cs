using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;

namespace MiNuml.Controllers;

/// <summary>Small base class with helpers shared by all controllers.</summary>
public abstract class AppController : Controller
{
    protected int? CurrentStudentId =>
        int.TryParse(User.FindFirstValue("StudentId"), out var id) ? id : null;

    protected string CurrentName => User.Identity?.Name ?? "";

    protected string CurrentRole => User.FindFirstValue(ClaimTypes.Role) ?? "";

    protected void Toast(string message) => TempData["Toast"] = message;

    protected IActionResult RedirectToHomeOfRole() =>
        CurrentRole == Models.Roles.Student
            ? RedirectToAction("Profile", "Portal")
            : RedirectToAction("Index", "Dashboard");
}
