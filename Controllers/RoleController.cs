using Microsoft.AspNetCore.Mvc;
using TechTrack.Models;
using TechTrack.Services;

namespace TechTrack.Controllers
{
    public class RoleController : Controller
    {
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Switch(string role, string? returnUrl)
        {
            var safeRole = DbRoles.Allowed.Contains(role) ? role : DbRoles.Admin;

            Response.Cookies.Append(RoleContext.CookieName, safeRole, new CookieOptions
            {
                HttpOnly = true,
                Secure = Request.IsHttps,
                IsEssential = true,
                SameSite = SameSiteMode.Lax,
                Expires = DateTimeOffset.UtcNow.AddDays(7)
            });

            TempData["InfoMessage"] = $"Aktif PostgreSQL oturum rolü '{DbRoles.GetDisplayName(safeRole)}' olarak değiştirildi.";

            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            return RedirectToAction("Index", "Home");
        }
    }
}
