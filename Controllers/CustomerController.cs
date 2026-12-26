using Microsoft.AspNetCore.Mvc;
using Npgsql;
using TechTrack.Models;
using TechTrack.Services;

namespace TechTrack.Controllers
{
    public class CustomerController : Controller
    {
        private readonly IPostgresDataService _db;
        private readonly RoleContext _roleContext;

        public CustomerController(IPostgresDataService db, RoleContext roleContext)
        {
            _db = db;
            _roleContext = roleContext;
        }

        public IActionResult Index()
        {
            var role = _roleContext.ActiveRole;
            var vm = new CustomersPageViewModel { ActiveRole = role };

            try
            {
                vm.Customers = _db.GetCustomers(role);
            }
            catch (PostgresException ex)
            {
                // role_technician doğrudan customers tablosunu okuyamaz -> canlı PostgreSQL yetki engeli gösterilir!
                vm.PermissionError = PostgresDataService.FormatPostgresError(ex, role);
                vm.MaskedFallback = _db.GetMaskedCustomerTicketsView(role);
            }

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(CustomerRecord model)
        {
            var role = _roleContext.ActiveRole;
            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = "Lütfen müşteri bilgilerini eksiksiz ve geçerli formatta doldurunuz.";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                var id = _db.CreateCustomer(model, role);
                TempData["SuccessMessage"] = $"Müşteri '{model.FullName}' (#{id}) eklendi!";
            }
            catch (PostgresException ex)
            {
                TempData["ErrorMessage"] = PostgresDataService.FormatPostgresError(ex, role);
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
