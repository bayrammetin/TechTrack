namespace TechTrack.Models
{
    /// <summary>
    /// StatsSummaryViewComponent tarafından kullanılan istatistik özet modeli.
    /// Dashboard KPI kartlarında gösterilecek verileri taşır.
    /// </summary>
    public class StatsSummaryViewModel
    {
        /// <summary>Sisteme kayıtlı toplam cihaz sayısı.</summary>
        public int TotalDevices { get; set; }

        /// <summary>Toplam arıza/servis kaydı sayısı.</summary>
        public int TotalTickets { get; set; }

        /// <summary>Bekleyen (Açık + İşlemde) arıza sayısı.</summary>
        public int PendingTickets { get; set; }

        /// <summary>Çözülmüş arıza sayısı.</summary>
        public int ResolvedTickets { get; set; }

        /// <summary>Kritik öncelikli açık arıza sayısı.</summary>
        public int CriticalTickets { get; set; }
    }
}
