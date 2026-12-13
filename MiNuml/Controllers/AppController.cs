using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MiNuml.Controllers;

/// <summary>Small base class with helpers shared by all controllers.</summary>
public abstract class AppController : Controller
{
    protected int? CurrentStudentId =>
        int.TryParse(User.FindFirstValue("StudentId"), out var id) ? id : null;

    protected string CurrentName => User.Identity?.Name ?? "";

    protected string CurrentRole => User.FindFirstValue(ClaimTypes.Role) ?? "";

    protected void Toast(string message) => TempData["Toast"] = message;

    /// <summary>
    /// Saves to the database inside a try/catch. If the save fails (for example the database refuses the change,
    /// two people save the same thing at the same moment, or SQL Server stops) the user sees a friendly message
    /// instead of the error page. Returns true when saved and false when it failed.
    /// </summary>
    protected async Task<bool> TrySaveAsync(DbContext db, string failMessage = "Sorry, your changes could not be saved. Please try again.")
    {
        try
        {
            await db.SaveChangesAsync();
            return true;
        }
        catch (DbUpdateException ex)
        {
            // Keep the technical details in the log, show only a friendly message to the user
            HttpContext.RequestServices.GetRequiredService<ILogger<AppController>>()
                .LogError(ex, "Saving to the database failed");
            db.ChangeTracker.Clear();   // forget the changes that failed, so the page shows the real saved data
            Toast(failMessage);
            return false;
        }
    }

    protected IActionResult RedirectToHomeOfRole() =>
        CurrentRole == Models.Roles.Student
            ? RedirectToAction("Profile", "Portal")
            : RedirectToAction("Index", "Dashboard");
}
