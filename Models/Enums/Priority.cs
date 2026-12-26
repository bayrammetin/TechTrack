using System.ComponentModel.DataAnnotations;

namespace TechTrack.Models.Enums
{
    /// <summary>
    /// Arıza/servis kaydı öncelik seviyelerini tanımlar.
    /// </summary>
    public enum Priority
    {
        [Display(Name = "Düşük")]
        Low,

        [Display(Name = "Normal")]
        Normal,

        [Display(Name = "Yüksek")]
        High,

        [Display(Name = "Kritik")]
        Critical
    }
}
