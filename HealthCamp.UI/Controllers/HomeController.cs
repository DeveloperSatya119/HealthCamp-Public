using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using HealthCamp.UI.Models;

namespace HealthCamp.UI.Controllers;

public class HomeController : Controller
{
    public IActionResult Index()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return User.IsInRole("Admin") || User.IsInRole("Viewer") || User.IsInRole("User")
                ? RedirectToAction("Index", "Dashboard")
                : RedirectToAction("Index", "Records");
        }

        return RedirectToAction("Login", "Account");
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
