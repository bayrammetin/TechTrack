using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Npgsql;
using TechTrack.Models;
using TechTrack.Services;

namespace TechTrack.Controllers
{
    public class TicketController : Controller
    {
        private readonly IPostgresDataService _db;
        private readonly RoleContext _roleContext;

        public TicketController(IPostgresDataService db, RoleContext roleContext)
        {
            _db = db;
            _roleContext = roleContext;
        }

        public IActionResult Index()
        {
            var role = _roleContext.ActiveRole;
            ViewBag.ActiveRole = role;
            var tickets = _db.GetTickets(role);
            return View(tickets);
        }

        [HttpGet]
        public IActionResult Details(int id)
        {
            var role = _roleContext.ActiveRole;
            var ticket = _db.GetTicketById(id, role);
            if (ticket == null) return NotFound();

            var vm = new TicketDetailViewModel
            {
                Ticket = ticket,
                RepairLogs = _db.GetRepairLogs(id, role),
                Payment = _db.GetPaymentByTicketId(id, role),
                Technicians = _db.GetTechnicians(role),
                NewLog = new RepairLogFormModel
                {
                    TicketId = id,
                    TechnicianId = ticket.TechnicianId
                },
                ActiveRole = role
            };

            return View(vm);
        }

        [HttpGet]
        public IActionResult Create(int? deviceId)
        {
            var role = _roleContext.ActiveRole;
            ViewBag.ActiveRole = role;
            PrepareDropdowns(role);

            var model = new TicketCreateFormModel
            {
                DeviceId = deviceId ?? 0,
                Priority = 3
            };
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(TicketCreateFormModel model)
        {
            var role = _roleContext.ActiveRole;
            ViewBag.ActiveRole = role;

            if (ModelState.IsValid)
            {
                try
                {
                    // Stored Procedure çağrısı: sp_create_fault_ticket
                    var newTicketId = _db.CreateTicketViaProcedure(model, role);
                    TempData["SuccessMessage"] = $"Arıza kaydı #{newTicketId} ve ilk tamir logu `sp_create_fault_ticket` prosedürü ile tek transaction içinde oluşturuldu!";
                    return RedirectToAction(nameof(Details), new { id = newTicketId });
                }
                catch (PostgresException ex)
                {
                    ModelState.AddModelError(string.Empty, PostgresDataService.FormatPostgresError(ex, role));
                }
            }

            PrepareDropdowns(role);
            return View(model);
        }

        [HttpGet]
        public IActionResult Edit(int id)
        {
            var role = _roleContext.ActiveRole;
            ViewBag.ActiveRole = role;

            var ticket = _db.GetTicketById(id, role);
            if (ticket == null) return NotFound();

            PrepareDropdowns(role);
            var form = new TicketEditFormModel
            {
                Id = ticket.Id,
                TechnicianId = ticket.TechnicianId,
                Title = ticket.Title,
                Description = ticket.Description,
                Status = ticket.Status,
                Priority = ticket.Priority
            };
            return View(form);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(int id, TicketEditFormModel model)
        {
            var role = _roleContext.ActiveRole;
            ViewBag.ActiveRole = role;

            if (id != model.Id) return BadRequest();

            if (ModelState.IsValid)
            {
                try
                {
                    _db.UpdateTicket(model, role);
                    TempData["SuccessMessage"] = $"Arıza kaydı #{model.Id} güncellendi!";
                    return RedirectToAction(nameof(Details), new { id = model.Id });
                }
                catch (PostgresException ex)
                {
                    ModelState.AddModelError(string.Empty, PostgresDataService.FormatPostgresError(ex, role));
                }
            }

            PrepareDropdowns(role);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult AddLog(RepairLogFormModel model)
        {
            var role = _roleContext.ActiveRole;
            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = "Lütfen tamir logu için geçerli işlem açıklaması ve 0 veya üzeri maliyet giriniz.";
                return RedirectToAction(nameof(Details), new { id = model.TicketId });
            }

            try
            {
                _db.AddRepairLog(model, role);
                TempData["SuccessMessage"] = $"Tamir logu eklendi ({model.Cost:N2} TL).";
            }
            catch (PostgresException ex)
            {
                TempData["ErrorMessage"] = PostgresDataService.FormatPostgresError(ex, role);
            }

            return RedirectToAction(nameof(Details), new { id = model.TicketId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Complete(int id, int? technicianId, string? returnUrl)
        {
            var role = _roleContext.ActiveRole;
            try
            {
                // Stored Procedure çağrısı: sp_complete_ticket
                _db.CompleteTicketViaProcedure(id, technicianId, role);
                TempData["SuccessMessage"] = $"Arıza kaydı #{id} `sp_complete_ticket` prosedürü ile TAMAMLANDI ve fatura (garanti kontrolü yapılarak) oluşturuldu!";
            }
            catch (PostgresException ex)
            {
                TempData["ErrorMessage"] = PostgresDataService.FormatPostgresError(ex, role);
            }

            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult MarkPaid(int id)
        {
            var role = _roleContext.ActiveRole;
            try
            {
                _db.MarkPaymentPaid(id, role);
                TempData["SuccessMessage"] = $"Arıza #{id} faturası ÖDENDİ olarak işaretlendi.";
            }
            catch (PostgresException ex)
            {
                TempData["ErrorMessage"] = PostgresDataService.FormatPostgresError(ex, role);
            }

            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Delete(int id)
        {
            var role = _roleContext.ActiveRole;
            try
            {
                _db.DeleteTicket(id, role);
                TempData["SuccessMessage"] = $"Arıza kaydı #{id} veritabanından silindi!";
            }
            catch (PostgresException ex)
            {
                TempData["ErrorMessage"] = PostgresDataService.FormatPostgresError(ex, role);
            }

            return RedirectToAction(nameof(Index));
        }

        private void PrepareDropdowns(string role)
        {
            ViewBag.Devices = _db.GetDevices(role)
                .Select(d => new SelectListItem
                {
                    Value = d.Id.ToString(),
                    Text = $"{d.FullDeviceName} ({d.SerialNumber}) - {(d.IsUnderWarranty ? "Garantili" : "Garanti Dışı")}"
                })
                .ToList();

            ViewBag.Technicians = _db.GetTechnicians(role)
                .Where(t => t.IsActive)
                .Select(t => new SelectListItem
                {
                    Value = t.Id.ToString(),
                    Text = $"{t.FullName} ({t.Specialty})"
                })
                .ToList();

            ViewBag.Statuses = TicketStatuses.All
                .Select(s => new SelectListItem { Value = s.Code, Text = s.Label })
                .ToList();

            ViewBag.Priorities = Enumerable.Range(1, 5)
                .Select(p => new SelectListItem { Value = p.ToString(), Text = PriorityHelper.GetMeta(p).Label })
                .ToList();
        }
    }
}
