using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using OfficeMealApp.Models;

namespace OfficeMealApp.Controllers
{
    public class HomeController : Controller
    {
        public IActionResult Index()
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                if (User.IsInRole("Admin"))
                {
                    return RedirectToAction("Index", "Admin");
                }
                if (User.IsInRole("Manager") || User.HasClaim("IsAssistantManager", "True"))
                {
                    return RedirectToAction("Index", "Manager");
                }
                return RedirectToAction("Index", "Member");
            }
            return RedirectToAction("Login", "Auth");
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
