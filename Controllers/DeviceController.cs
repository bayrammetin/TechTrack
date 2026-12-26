using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Npgsql;
using TechTrack.Models;
using TechTrack.Services;

namespace TechTrack.Controllers
{
    public class DeviceController : Controller
    {
        private readonly IPostgresDataService _db;
        private readonly RoleContext _roleContext;

        public DeviceController(IPostgresDataService db, RoleContext roleContext)
        {
            _db = db;
            _roleContext = roleContext;
        }

        public IActionResult Index()
        {
            var role = _roleContext.ActiveRole;
            ViewBag.ActiveRole = role;
            var devices = _db.GetDevices(role);
            return View(devices);
        }

        [HttpGet]
        public IActionResult Create()
        {
            var role = _roleContext.ActiveRole;
            ViewBag.ActiveRole = role;

            if (!TryPrepareDropdowns(role, out var errorMsg))
            {
                TempData["ErrorMessage"] = errorMsg;
                return RedirectToAction(nameof(Index));
            }

            return View(new DeviceFormModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(DeviceFormModel form)
        {
            var role = _roleContext.ActiveRole;
            ViewBag.ActiveRole = role;

            if (ModelState.IsValid)
            {
                try
                {
                    var newId = _db.CreateDevice(form, role);
                    TempData["SuccessMessage"] = $"'{form.Brand} {form.Model}' (#{newId}) PostgreSQL veritabanına eklendi!";
                    return RedirectToAction(nameof(Index));
                }
                catch (PostgresException ex)
                {
                    ModelState.AddModelError(string.Empty, PostgresDataService.FormatPostgresError(ex, role));
                }
            }

            TryPrepareDropdowns(role, out _);
            return View(form);
        }

        [HttpGet]
        public IActionResult Edit(int id)
        {
            var role = _roleContext.ActiveRole;
            ViewBag.ActiveRole = role;

            var device = _db.GetDeviceById(id, role);
            if (device == null) return NotFound();

            if (!TryPrepareDropdowns(role, out var errorMsg))
            {
                TempData["ErrorMessage"] = errorMsg;
                return RedirectToAction(nameof(Index));
            }

            var form = new DeviceFormModel
            {
                Id = device.Id,
                CustomerId = device.CustomerId,
                CategoryId = device.CategoryId,
                Brand = device.Brand,
                Model = device.Model,
                SerialNumber = device.SerialNumber,
                PurchaseDate = device.PurchaseDate,
                WarrantyEndDate = device.WarrantyEndDate
            };

            return View(form);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(int id, DeviceFormModel form)
        {
            var role = _roleContext.ActiveRole;
            ViewBag.ActiveRole = role;

            if (id != form.Id) return BadRequest();

            if (ModelState.IsValid)
            {
                try
                {
                    _db.UpdateDevice(form, role);
                    TempData["SuccessMessage"] = $"'{form.Brand} {form.Model}' (#{form.Id}) güncellendi!";
                    return RedirectToAction(nameof(Index));
                }
                catch (PostgresException ex)
                {
                    ModelState.AddModelError(string.Empty, PostgresDataService.FormatPostgresError(ex, role));
                }
            }

            TryPrepareDropdowns(role, out _);
            return View(form);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Delete(int id)
        {
            var role = _roleContext.ActiveRole;
            try
            {
                _db.DeleteDevice(id, role);
                TempData["SuccessMessage"] = $"Cihaz #{id} PostgreSQL veritabanından silindi!";
            }
            catch (PostgresException ex)
            {
                TempData["ErrorMessage"] = PostgresDataService.FormatPostgresError(ex, role);
            }

            return RedirectToAction(nameof(Index));
        }

        private bool TryPrepareDropdowns(string role, out string? errorMessage)
        {
            errorMessage = null;
            try
            {
                ViewBag.Customers = _db.GetCustomers(role)
                    .Select(c => new SelectListItem { Value = c.Id.ToString(), Text = $"{c.FullName} ({c.Email})" })
                    .ToList();

                ViewBag.Categories = _db.GetCategories(role)
                    .Select(c => new SelectListItem { Value = c.Id.ToString(), Text = c.Name })
                    .ToList();

                return true;
            }
            catch (PostgresException ex)
            {
                errorMessage = PostgresDataService.FormatPostgresError(ex, role);
                return false;
            }
        }
    }
}
