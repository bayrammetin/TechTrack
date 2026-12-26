using TechTrack.Models;

namespace TechTrack.Services
{
    public interface IPostgresDataService
    {
        // Dashboard & KPI
        StatsSummaryViewModel GetStatsSummary(string role);

        // Referans tablolar
        List<CustomerRecord> GetCustomers(string role);
        int CreateCustomer(CustomerRecord model, string role);
        List<TechnicianRecord> GetTechnicians(string role);
        List<DeviceCategoryRecord> GetCategories(string role);

        // Cihazlar (CRUD + fn_is_under_warranty)
        List<DeviceItem> GetDevices(string role);
        DeviceItem? GetDeviceById(int id, string role);
        int CreateDevice(DeviceFormModel model, string role);
        void UpdateDevice(DeviceFormModel model, string role);
        void DeleteDevice(int id, string role);

        // Arıza Kayıtları (sp_create_fault_ticket, sp_complete_ticket, repair_logs, CRUD)
        List<FaultTicketItem> GetTickets(string role);
        FaultTicketItem? GetTicketById(int id, string role);
        int CreateTicketViaProcedure(TicketCreateFormModel model, string role);
        void UpdateTicket(TicketEditFormModel model, string role);
        void DeleteTicket(int id, string role);
        List<RepairLogItem> GetRepairLogs(int ticketId, string role);
        void AddRepairLog(RepairLogFormModel model, string role);
        PaymentItem? GetPaymentByTicketId(int ticketId, string role);
        void CompleteTicketViaProcedure(int ticketId, int? technicianId, string role);
        void MarkPaymentPaid(int ticketId, string role);

        // 5 Adet View
        List<ActiveTicketViewRow> GetActiveTicketsView(string role);
        List<TechnicianWorkloadViewRow> GetTechnicianWorkloadView(string role);
        List<DeviceFaultHistoryViewRow> GetDeviceFaultHistoryView(string role);
        List<MonthlyRevenueViewRow> GetMonthlyRevenueView(string role);
        List<MaskedCustomerTicketViewRow> GetMaskedCustomerTicketsView(string role);
    }
}
