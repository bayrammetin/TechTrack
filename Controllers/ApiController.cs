using Microsoft.AspNetCore.Mvc;
using Npgsql;
using TechTrack.Models;
using TechTrack.Services;

namespace TechTrack.Controllers
{
    [ApiController]
    [Route("api")]
    public class ApiController : ControllerBase
    {
        private readonly IPostgresDataService _db;
        private readonly RoleContext _roleContext;

        public ApiController(IPostgresDataService db, RoleContext roleContext)
        {
            _db = db;
            _roleContext = roleContext;
        }

        [HttpGet("devices")]
        public IActionResult GetDevices()
        {
            var role = _roleContext.ActiveRole;
            return ExecuteApi(role, () => Ok(new { role, data = _db.GetDevices(role) }));
        }

        [HttpPost("devices")]
        public IActionResult CreateDevice([FromBody] DeviceFormModel model)
        {
            var role = _roleContext.ActiveRole;
            if (!ModelState.IsValid) return ValidationProblem(ModelState);
            return ExecuteApi(role, () =>
            {
                var id = _db.CreateDevice(model, role);
                return Created($"/api/devices/{id}", new { id, role, message = "Cihaz eklendi." });
            });
        }

        [HttpPut("devices/{id:int}")]
        public IActionResult UpdateDevice(int id, [FromBody] DeviceFormModel model)
        {
            var role = _roleContext.ActiveRole;
            model.Id = id;
            if (!ModelState.IsValid) return ValidationProblem(ModelState);
            return ExecuteApi(role, () =>
            {
                _db.UpdateDevice(model, role);
                return Ok(new { id, role, message = "Cihaz güncellendi." });
            });
        }

        [HttpDelete("devices/{id:int}")]
        public IActionResult DeleteDevice(int id)
        {
            var role = _roleContext.ActiveRole;
            return ExecuteApi(role, () =>
            {
                _db.DeleteDevice(id, role);
                return Ok(new { id, role, message = "Cihaz silindi." });
            });
        }

        [HttpGet("tickets")]
        public IActionResult GetTickets()
        {
            var role = _roleContext.ActiveRole;
            return ExecuteApi(role, () => Ok(new { role, data = _db.GetTickets(role) }));
        }

        [HttpPost("tickets")]
        public IActionResult CreateTicket([FromBody] TicketCreateFormModel model)
        {
            var role = _roleContext.ActiveRole;
            if (!ModelState.IsValid) return ValidationProblem(ModelState);
            return ExecuteApi(role, () =>
            {
                var id = _db.CreateTicketViaProcedure(model, role);
                return Created($"/api/tickets/{id}", new { id, role, procedure = "sp_create_fault_ticket" });
            });
        }

        [HttpPost("tickets/{id:int}/logs")]
        public IActionResult AddRepairLog(int id, [FromBody] RepairLogFormModel model)
        {
            var role = _roleContext.ActiveRole;
            model.TicketId = id;
            if (!ModelState.IsValid) return ValidationProblem(ModelState);
            return ExecuteApi(role, () =>
            {
                _db.AddRepairLog(model, role);
                return Ok(new { ticketId = id, role, message = "Tamir logu eklendi." });
            });
        }

        [HttpPost("tickets/{id:int}/complete")]
        public IActionResult CompleteTicket(int id, [FromQuery] int? technicianId = null)
        {
            var role = _roleContext.ActiveRole;
            return ExecuteApi(role, () =>
            {
                _db.CompleteTicketViaProcedure(id, technicianId, role);
                return Ok(new { ticketId = id, role, procedure = "sp_complete_ticket", payment = _db.GetPaymentByTicketId(id, role) });
            });
        }

        [HttpGet("customers")]
        public IActionResult GetCustomers()
        {
            var role = _roleContext.ActiveRole;
            return ExecuteApi(role, () => Ok(new { role, data = _db.GetCustomers(role) }));
        }

        [HttpGet("views/{viewName}")]
        public IActionResult GetView(string viewName)
        {
            var role = _roleContext.ActiveRole;
            return ExecuteApi(role, () => viewName.ToLowerInvariant() switch
            {
                "vw_active_tickets" => Ok(new { role, view = "vw_active_tickets", data = _db.GetActiveTicketsView(role) }),
                "vw_technician_workload" => Ok(new { role, view = "vw_technician_workload", data = _db.GetTechnicianWorkloadView(role) }),
                "vw_device_fault_history" => Ok(new { role, view = "vw_device_fault_history", data = _db.GetDeviceFaultHistoryView(role) }),
                "vw_monthly_revenue" => Ok(new { role, view = "vw_monthly_revenue", data = _db.GetMonthlyRevenueView(role) }),
                "vw_masked_customer_tickets" => Ok(new { role, view = "vw_masked_customer_tickets", data = _db.GetMaskedCustomerTicketsView(role) }),
                _ => NotFound(new { error = $"Bilinmeyen view: {viewName}" })
            });
        }

        private IActionResult ExecuteApi(string role, Func<IActionResult> action)
        {
            try
            {
                return action();
            }
            catch (PostgresException ex)
            {
                var statusCode = ex.SqlState switch
                {
                    "42501" => StatusCodes.Status403Forbidden,
                    "23505" => StatusCodes.Status409Conflict,
                    "23503" or "23514" or "P0001" => StatusCodes.Status400BadRequest,
                    "P0002" => StatusCodes.Status404NotFound,
                    _ => StatusCodes.Status500InternalServerError
                };

                return StatusCode(statusCode, new
                {
                    role,
                    sqlState = ex.SqlState,
                    constraint = ex.ConstraintName,
                    error = PostgresDataService.FormatPostgresError(ex, role)
                });
            }
        }
    }
}
