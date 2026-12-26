using System.ComponentModel.DataAnnotations;

namespace TechTrack.Models
{
    public static class DbRoles
    {
        public const string Admin = "role_admin";
        public const string Technician = "role_technician";
        public const string Support = "role_support";

        public static readonly string[] Allowed = { Admin, Technician, Support };

        public static string GetDisplayName(string role) => role switch
        {
            Admin => "Yönetici (role_admin)",
            Technician => "Teknisyen (role_technician)",
            Support => "Destek (role_support)",
            _ => "Yönetici (role_admin)"
        };

        public static string GetShortName(string role) => role switch
        {
            Admin => "Yönetici",
            Technician => "Teknisyen",
            Support => "Destek",
            _ => "Yönetici"
        };

        public static string GetBadgeDescription(string role) => role switch
        {
            Admin => "Tüm tablo, view, prosedür ve fonksiyonlarda tam yetki (Maskesiz Müşteri Verisi)",
            Technician => "Arıza/Tamir logu güncelleme & sp_complete_ticket yetkisi (Müşteri İletişimi Maskeli)",
            Support => "Cihaz ekleme, sp_create_fault_ticket ile arıza açma & özet view okuma yetkisi",
            _ => ""
        };
    }

    public static class TicketStatuses
    {
        public static readonly (string Code, string Label, string BadgeClass, string Icon)[] All =
        {
            ("ACIK", "Açık", "bg-danger-subtle text-danger border-danger-subtle", "bi-exclamation-circle-fill"),
            ("INCELENIYOR", "İnceleniyor", "bg-warning-subtle text-warning-emphasis border-warning-subtle", "bi-search"),
            ("PARCA_BEKLIYOR", "Parça Bekliyor", "bg-info-subtle text-info-emphasis border-info-subtle", "bi-box-seam"),
            ("TAMAMLANDI", "Tamamlandı", "bg-success-subtle text-success border-success-subtle", "bi-check-circle-fill"),
            ("IPTAL", "İptal", "bg-secondary-subtle text-secondary border-secondary-subtle", "bi-slash-circle")
        };

        public static (string Label, string BadgeClass, string Icon) GetMeta(string status)
        {
            var match = All.FirstOrDefault(x => x.Code == status);
            return string.IsNullOrEmpty(match.Code)
                ? (status, "bg-light text-muted border", "bi-circle")
                : (match.Label, match.BadgeClass, match.Icon);
        }
    }

    public static class PriorityHelper
    {
        public static (string Label, string BadgeClass, string Icon) GetMeta(int priority) => priority switch
        {
            1 => ("1 - Çok Düşük", "bg-light text-secondary border", "bi-arrow-down"),
            2 => ("2 - Düşük", "bg-info-subtle text-info-emphasis border-info-subtle", "bi-arrow-down-short"),
            3 => ("3 - Normal", "badge-primary-custom", "bi-dash"),
            4 => ("4 - Yüksek", "bg-warning-subtle text-warning-emphasis border-warning-subtle", "bi-arrow-up-short"),
            5 => ("5 - Kritik", "bg-danger-subtle text-danger border-danger-subtle", "bi-lightning-fill"),
            _ => ($"{priority}", "bg-secondary-subtle text-secondary border", "bi-circle")
        };
    }

    // =========================================================================
    // 7 VARLIK (TABLO) MODELLERİ
    // =========================================================================

    public class CustomerRecord
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Ad Soyad zorunludur.")]
        [StringLength(120)]
        [Display(Name = "Müşteri Ad Soyad")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "E-posta zorunludur.")]
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
        [StringLength(150)]
        [Display(Name = "E-posta")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Telefon numarası zorunludur.")]
        [StringLength(25)]
        [Display(Name = "Telefon")]
        public string Phone { get; set; } = string.Empty;

        [Display(Name = "Adres")]
        public string Address { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; }
    }

    public class TechnicianRecord
    {
        public int Id { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Specialty { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public bool IsActive { get; set; }
    }

    public class DeviceCategoryRecord
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
    }

    public class DeviceItem
    {
        public int Id { get; set; }
        public int CustomerId { get; set; }
        public int CategoryId { get; set; }
        public string Brand { get; set; } = string.Empty;
        public string Model { get; set; } = string.Empty;
        public string SerialNumber { get; set; } = string.Empty;
        public DateTime PurchaseDate { get; set; }
        public DateTime? WarrantyEndDate { get; set; }

        // İlişkili alanlar & UDF
        public string CategoryName { get; set; } = string.Empty;
        public string CustomerName { get; set; } = string.Empty;
        public string CustomerEmail { get; set; } = string.Empty;
        public string CustomerPhone { get; set; } = string.Empty;
        public bool IsUnderWarranty { get; set; }
        public bool IsMasked { get; set; }

        public string FullDeviceName => $"{Brand} {Model}";
    }

    public class DeviceFormModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Müşteri seçimi zorunludur.")]
        [Display(Name = "Müşteri")]
        public int CustomerId { get; set; }

        [Required(ErrorMessage = "Kategori seçimi zorunludur.")]
        [Display(Name = "Cihaz Kategorisi")]
        public int CategoryId { get; set; }

        [Required(ErrorMessage = "Marka zorunludur.")]
        [StringLength(80)]
        [Display(Name = "Marka")]
        public string Brand { get; set; } = string.Empty;

        [Required(ErrorMessage = "Model zorunludur.")]
        [StringLength(100)]
        [Display(Name = "Model")]
        public string Model { get; set; } = string.Empty;

        [Required(ErrorMessage = "Seri numarası zorunludur.")]
        [StringLength(60)]
        [Display(Name = "Seri Numarası")]
        public string SerialNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = "Satın alma tarihi zorunludur.")]
        [DataType(DataType.Date)]
        [Display(Name = "Satın Alma Tarihi")]
        public DateTime PurchaseDate { get; set; } = DateTime.Today;

        [DataType(DataType.Date)]
        [Display(Name = "Garanti Bitiş Tarihi")]
        public DateTime? WarrantyEndDate { get; set; } = DateTime.Today.AddYears(2);
    }

    public class FaultTicketItem
    {
        public int Id { get; set; }
        public int DeviceId { get; set; }
        public int? TechnicianId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Status { get; set; } = "ACIK";
        public int Priority { get; set; } = 3;
        public DateTime CreatedAt { get; set; }
        public DateTime? ClosedAt { get; set; }

        // İlişkili alanlar & UDF
        public string DeviceName { get; set; } = string.Empty;
        public string SerialNumber { get; set; } = string.Empty;
        public string CategoryName { get; set; } = string.Empty;
        public string CustomerName { get; set; } = string.Empty;
        public string CustomerEmail { get; set; } = string.Empty;
        public string CustomerPhone { get; set; } = string.Empty;
        public string TechnicianName { get; set; } = "Atanmadı";
        public bool IsUnderWarranty { get; set; }
        public bool IsMasked { get; set; }
        public decimal TotalRepairCost { get; set; }
        public decimal? PaymentAmount { get; set; }
        public string? PaymentStatus { get; set; }
    }

    public class TicketCreateFormModel
    {
        [Required(ErrorMessage = "Cihaz seçimi zorunludur.")]
        [Display(Name = "Arızalı Cihaz")]
        public int DeviceId { get; set; }

        [Display(Name = "Atanan Teknisyen")]
        public int? TechnicianId { get; set; }

        [Required(ErrorMessage = "Arıza başlığı zorunludur.")]
        [StringLength(150)]
        [Display(Name = "Arıza Başlığı")]
        public string Title { get; set; } = string.Empty;

        [Required(ErrorMessage = "Arıza açıklaması zorunludur.")]
        [Display(Name = "Detaylı Açıklama")]
        public string Description { get; set; } = string.Empty;

        [Required]
        [Range(1, 5, ErrorMessage = "Öncelik 1 ile 5 arasında olmalıdır.")]
        [Display(Name = "Öncelik (1-5)")]
        public int Priority { get; set; } = 3;
    }

    public class TicketEditFormModel
    {
        public int Id { get; set; }

        [Display(Name = "Atanan Teknisyen")]
        public int? TechnicianId { get; set; }

        [Required(ErrorMessage = "Arıza başlığı zorunludur.")]
        [StringLength(150)]
        [Display(Name = "Arıza Başlığı")]
        public string Title { get; set; } = string.Empty;

        [Required(ErrorMessage = "Açıklama zorunludur.")]
        [Display(Name = "Detaylı Açıklama")]
        public string Description { get; set; } = string.Empty;

        [Required]
        [Display(Name = "Durum")]
        public string Status { get; set; } = "ACIK";

        [Required]
        [Range(1, 5, ErrorMessage = "Öncelik 1 ile 5 arasında olmalıdır.")]
        [Display(Name = "Öncelik (1-5)")]
        public int Priority { get; set; } = 3;
    }

    public class RepairLogItem
    {
        public int Id { get; set; }
        public int TicketId { get; set; }
        public int? TechnicianId { get; set; }
        public string TechnicianName { get; set; } = "Sistem";
        public string ActionTaken { get; set; } = string.Empty;
        public string? PartUsed { get; set; }
        public decimal Cost { get; set; }
        public DateTime LoggedAt { get; set; }
    }

    public class RepairLogFormModel
    {
        public int TicketId { get; set; }

        [Display(Name = "İşlemi Yapan Teknisyen")]
        public int? TechnicianId { get; set; }

        [Required(ErrorMessage = "Yapılan işlem açıklaması zorunludur.")]
        [Display(Name = "Yapılan İşlem")]
        public string ActionTaken { get; set; } = string.Empty;

        [StringLength(120)]
        [Display(Name = "Kullanılan Parça (Opsiyonel)")]
        public string? PartUsed { get; set; }

        [Range(0, 9999999, ErrorMessage = "Maliyet 0 veya daha büyük olmalıdır.")]
        [Display(Name = "Maliyet (TL)")]
        public decimal Cost { get; set; }
    }

    public class PaymentItem
    {
        public int Id { get; set; }
        public int TicketId { get; set; }
        public decimal TotalAmount { get; set; }
        public string PaymentStatus { get; set; } = "BEKLIYOR";
        public DateTime? PaidAt { get; set; }
    }

    // =========================================================================
    // 5 VIEW SONUÇ MODELLERİ
    // =========================================================================

    public class ActiveTicketViewRow
    {
        public int TicketId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public int Priority { get; set; }
        public DateTime CreatedAt { get; set; }
        public int DeviceId { get; set; }
        public string DeviceName { get; set; } = string.Empty;
        public string SerialNumber { get; set; } = string.Empty;
        public string CategoryName { get; set; } = string.Empty;
        public bool IsUnderWarranty { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public string TechnicianName { get; set; } = string.Empty;
        public string TechnicianSpecialty { get; set; } = string.Empty;
    }

    public class TechnicianWorkloadViewRow
    {
        public int TechnicianId { get; set; }
        public string TechnicianName { get; set; } = string.Empty;
        public string Specialty { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public int ActiveTickets { get; set; }
        public int CompletedTickets { get; set; }
        public int CancelledTickets { get; set; }
        public int TotalTickets { get; set; }
    }

    public class DeviceFaultHistoryViewRow
    {
        public int DeviceId { get; set; }
        public string DeviceName { get; set; } = string.Empty;
        public string SerialNumber { get; set; } = string.Empty;
        public string CategoryName { get; set; } = string.Empty;
        public string CustomerName { get; set; } = string.Empty;
        public bool IsUnderWarranty { get; set; }
        public int TotalFaults { get; set; }
        public DateTime? LastFaultDate { get; set; }
        public decimal TotalRepairCost { get; set; }
    }

    public class MonthlyRevenueViewRow
    {
        public string RevenueMonth { get; set; } = string.Empty;
        public int CompletedTickets { get; set; }
        public int WarrantyCoveredCount { get; set; }
        public decimal TotalBilledAmount { get; set; }
        public decimal CollectedRevenue { get; set; }
        public decimal PendingRevenue { get; set; }
    }

    public class MaskedCustomerTicketViewRow
    {
        public int TicketId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public int Priority { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? ClosedAt { get; set; }
        public string DeviceName { get; set; } = string.Empty;
        public string SerialNumber { get; set; } = string.Empty;
        public string CustomerName { get; set; } = string.Empty;
        public string MaskedEmail { get; set; } = string.Empty;
        public string MaskedPhone { get; set; } = string.Empty;
        public string TechnicianName { get; set; } = string.Empty;
        public bool IsUnderWarranty { get; set; }
    }

    // =========================================================================
    // SAYFA VIEWMODELLERİ
    // =========================================================================

    public class TicketDetailViewModel
    {
        public FaultTicketItem Ticket { get; set; } = new();
        public List<RepairLogItem> RepairLogs { get; set; } = new();
        public PaymentItem? Payment { get; set; }
        public List<TechnicianRecord> Technicians { get; set; } = new();
        public RepairLogFormModel NewLog { get; set; } = new();
        public string ActiveRole { get; set; } = DbRoles.Admin;
    }

    public class ReportsDashboardViewModel
    {
        public string ActiveRole { get; set; } = DbRoles.Admin;
        public List<ActiveTicketViewRow> ActiveTickets { get; set; } = new();
        public List<TechnicianWorkloadViewRow> TechnicianWorkloads { get; set; } = new();
        public List<DeviceFaultHistoryViewRow> DeviceFaultHistories { get; set; } = new();
        public List<MonthlyRevenueViewRow> MonthlyRevenues { get; set; } = new();
        public List<MaskedCustomerTicketViewRow> MaskedCustomerTickets { get; set; } = new();
        public string? MonthlyRevenueError { get; set; }
    }

    public class CustomersPageViewModel
    {
        public string ActiveRole { get; set; } = DbRoles.Admin;
        public List<CustomerRecord> Customers { get; set; } = new();
        public string? PermissionError { get; set; }
        public List<MaskedCustomerTicketViewRow> MaskedFallback { get; set; } = new();
    }
}
