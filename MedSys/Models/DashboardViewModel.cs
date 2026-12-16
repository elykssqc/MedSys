using MedSys.Models;

namespace MedSys.Models
{
    public class DashboardViewModel
    {
        public int TodayConsultationsCount { get; set; }
        public int TotalStudentsCount { get; set; }
        public int LowStockCount { get; set; }
        public int ExpiringOrExpiredCount { get; set; }

        public List<Medicine> AlertMedicines { get; set; } = new();
        public List<Consultation> RecentConsultations { get; set; } = new();
    }
}