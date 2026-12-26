using System.ComponentModel.DataAnnotations;

namespace TechTrack.Models.Enums
{
    /// <summary>
    /// Cihaz kategori türlerini tanımlar.
    /// </summary>
    public enum DeviceCategory
    {
        [Display(Name = "Dizüstü Bilgisayar")]
        Laptop,

        [Display(Name = "Masaüstü Bilgisayar")]
        Desktop,

        [Display(Name = "Yazıcı / Tarayıcı")]
        Printer,

        [Display(Name = "Ağ Cihazı (Router/Switch)")]
        NetworkDevice,

        [Display(Name = "Sunucu")]
        Server,

        [Display(Name = "Tablet")]
        Tablet,

        [Display(Name = "Telefon")]
        Phone,

        [Display(Name = "Diğer")]
        Other
    }
}
