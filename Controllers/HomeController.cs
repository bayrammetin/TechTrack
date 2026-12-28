using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using TechTrack.Models;
using TechTrack.Services;

namespace TechTrack.Controllers
{
    public class HomeController : Controller
    {
        private readonly IPostgresDataService _db;
        private readonly RoleContext _roleContext;

        public HomeController(IPostgresDataService db, RoleContext roleContext)
        {
            _db = db;
            _roleContext = roleContext;
        }

        public IActionResult Index()
        {
            var role = _roleContext.ActiveRole;
            ViewBag.ActiveRole = role;
            ViewBag.RecentTickets = _db.GetTickets(role).Take(6).ToList();
            ViewBag.RecentDevices = _db.GetDevices(role).Take(4).ToList();
            return View();
        }

        public IActionResult About()
        {
            ViewBag.ActiveRole = _roleContext.ActiveRole;
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel
            {
                RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
            });
        }
    }
}
