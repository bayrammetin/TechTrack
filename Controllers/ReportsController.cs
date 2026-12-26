using Microsoft.AspNetCore.Mvc;
using Npgsql;
using TechTrack.Models;
using TechTrack.Services;

namespace TechTrack.Controllers
{
    public class ReportsController : Controller
    {
        private readonly IPostgresDataService _db;
        private readonly RoleContext _roleContext;

        public ReportsController(IPostgresDataService db, RoleContext roleContext)
        {
            _db = db;
            _roleContext = roleContext;
        }

        public IActionResult Index()
        {
            var role = _roleContext.ActiveRole;
            var vm = new ReportsDashboardViewModel
            {
                ActiveRole = role,
                ActiveTickets = _db.GetActiveTicketsView(role),
                TechnicianWorkloads = _db.GetTechnicianWorkloadView(role),
                DeviceFaultHistories = _db.GetDeviceFaultHistoryView(role),
                MaskedCustomerTickets = _db.GetMaskedCustomerTicketsView(role)
            };

            try
            {
                vm.MonthlyRevenues = _db.GetMonthlyRevenueView(role);
            }
            catch (PostgresException ex)
            {
                vm.MonthlyRevenueError = PostgresDataService.FormatPostgresError(ex, role);
            }

            return View(vm);
        }
    }
}
