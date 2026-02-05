using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Orbita.Web.Models;

namespace Orbita.Web.Controllers;

public class HomeController : Controller
{
    public IActionResult Index() => View();

    public IActionResult Pricing() => View();

    public IActionResult Features() => View();

    public IActionResult Setup() => View();

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel
        {
            RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
        });
    }
}
