using System.ComponentModel.DataAnnotations;
using TechTrack.Models.Enums;

namespace TechTrack.Models
{
    /// <summary>
    /// Sisteme kayıtlı bir cihazı temsil eden model sınıfı.
    /// İleride Entity Framework ile veritabanına bağlanmaya hazır yapıdadır.
    /// </summary>
    public class Device
    {
        /// <summary>
        /// Cihazın benzersiz kimlik numarası.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Cihazın marka ve model bilgisi (ör: "Dell Latitude 5520").
        /// </summary>
        [Required(ErrorMessage = "Marka & Model alanı zorunludur.")]
        [Display(Name = "Marka & Model")]
        [StringLength(100, ErrorMessage = "Marka & Model en fazla 100 karakter olabilir.")]
        public string BrandModel { get; set; } = string.Empty;

        /// <summary>
        /// Cihazın seri numarası.
        /// </summary>
        [Required(ErrorMessage = "Seri numarası zorunludur.")]
        [Display(Name = "Seri Numarası")]
        [StringLength(50, ErrorMessage = "Seri numarası en fazla 50 karakter olabilir.")]
        public string SerialNumber { get; set; } = string.Empty;

        /// <summary>
        /// Cihazın kategorisi (Laptop, Masaüstü, Yazıcı vb.).
        /// </summary>
        [Required(ErrorMessage = "Kategori seçimi zorunludur.")]
        [Display(Name = "Kategori")]
        public DeviceCategory Category { get; set; }

        /// <summary>
        /// Cihazın sahibi veya sorumlu kişi.
        /// </summary>
        [Required(ErrorMessage = "Cihaz sahibi alanı zorunludur.")]
        [Display(Name = "Cihaz Sahibi / Sorumlu")]
        [StringLength(80, ErrorMessage = "Cihaz sahibi en fazla 80 karakter olabilir.")]
        public string Owner { get; set; } = string.Empty;

        /// <summary>
        /// Cihazın satın alma / sisteme ekleme tarihi.
        /// </summary>
        [Display(Name = "Kayıt Tarihi")]
        [DataType(DataType.Date)]
        public DateTime PurchaseDate { get; set; } = DateTime.Now;

        /// <summary>
        /// Cihaz hakkında ek notlar.
        /// </summary>
        [Display(Name = "Notlar")]
        [StringLength(500, ErrorMessage = "Notlar en fazla 500 karakter olabilir.")]
        public string? Notes { get; set; }

        /// <summary>
        /// Cihazın aktif olup olmadığını gösterir.
        /// </summary>
        [Display(Name = "Aktif mi?")]
        public bool IsActive { get; set; } = true;
    }
}
