using Microsoft.AspNetCore.Mvc;
using MiniStackOverflow.Models;
using System.Diagnostics;

namespace MiniStackOverflow.Controllers
{
    public class HomeController : Controller
    {
        // Display the error page for an unhandled request failure.
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
