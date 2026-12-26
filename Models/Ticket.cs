using System.ComponentModel.DataAnnotations;
using TechTrack.Models.Enums;

namespace TechTrack.Models
{
    /// <summary>
    /// Bir arıza/servis kaydını temsil eden model sınıfı.
    /// İleride Entity Framework ile veritabanına bağlanmaya hazır yapıdadır.
    /// </summary>
    public class Ticket
    {
        /// <summary>
        /// Arıza kaydının benzersiz kimlik numarası.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Arızanın ilişkili olduğu cihazın Id'si (Foreign Key).
        /// </summary>
        [Required(ErrorMessage = "Lütfen bir cihaz seçiniz.")]
        [Display(Name = "Cihaz")]
        public int DeviceId { get; set; }

        /// <summary>
        /// Arıza kaydının başlığı / kısa açıklaması.
        /// </summary>
        [Required(ErrorMessage = "Arıza başlığı zorunludur.")]
        [Display(Name = "Arıza Başlığı")]
        [StringLength(150, ErrorMessage = "Başlık en fazla 150 karakter olabilir.")]
        public string Title { get; set; } = string.Empty;

        /// <summary>
        /// Arızanın detaylı açıklaması.
        /// </summary>
        [Required(ErrorMessage = "Arıza açıklaması zorunludur.")]
        [Display(Name = "Detaylı Açıklama")]
        [StringLength(2000, ErrorMessage = "Açıklama en fazla 2000 karakter olabilir.")]
        public string Description { get; set; } = string.Empty;

        /// <summary>
        /// Arızanın öncelik seviyesi (Düşük, Normal, Yüksek, Kritik).
        /// </summary>
        [Required(ErrorMessage = "Öncelik seviyesi seçimi zorunludur.")]
        [Display(Name = "Öncelik Seviyesi")]
        public Priority Priority { get; set; } = Priority.Normal;

        /// <summary>
        /// Arızanın mevcut durumu (Açık, İşlemde, Çözüldü, Kapatıldı).
        /// </summary>
        [Display(Name = "Durum")]
        public TicketStatus Status { get; set; } = TicketStatus.Open;

        /// <summary>
        /// Arıza kaydının oluşturulma tarihi.
        /// </summary>
        [Display(Name = "Oluşturulma Tarihi")]
        [DataType(DataType.DateTime)]
        public DateTime CreatedDate { get; set; } = DateTime.Now;

        /// <summary>
        /// Arıza kaydını oluşturan kişi.
        /// </summary>
        [Required(ErrorMessage = "Bildiren kişi alanı zorunludur.")]
        [Display(Name = "Bildiren Kişi")]
        [StringLength(80, ErrorMessage = "Bildiren kişi en fazla 80 karakter olabilir.")]
        public string ReportedBy { get; set; } = string.Empty;

        // ─── Navigation Property (EF Core için hazır) ───
        /// <summary>
        /// İlişkili cihaz nesnesi. In-Memory modda servis tarafından doldurulur.
        /// </summary>
        public Device? Device { get; set; }
    }
}
