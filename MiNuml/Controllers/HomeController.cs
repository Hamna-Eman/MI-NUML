using Microsoft.AspNetCore.Mvc;
using MiNuml.Models;

namespace MiNuml.Controllers;

public class HomeController : Controller
{
    public IActionResult Index()
    {
        // A signed-in user goes straight to their own home page.
        if (User.Identity?.IsAuthenticated == true)
            return User.IsInRole(Roles.Student)
                ? RedirectToAction("Profile", "Portal")
                : RedirectToAction("Index", "Dashboard");
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() => View();
}
