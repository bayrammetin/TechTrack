using System.ComponentModel.DataAnnotations;

namespace TechTrack.Models.Enums
{
    /// <summary>
    /// Arıza/servis kaydının mevcut durumunu tanımlar.
    /// </summary>
    public enum TicketStatus
    {
        [Display(Name = "Açık")]
        Open,

        [Display(Name = "İşlemde")]
        InProgress,

        [Display(Name = "Çözüldü")]
        Resolved,

        [Display(Name = "Kapatıldı")]
        Closed
    }
}
