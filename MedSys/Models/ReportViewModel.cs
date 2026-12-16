using MedSys.Models;

namespace MedSys.Models
{
    public class MorbidityRow
    {
        public string Reason { get; set; } = string.Empty;
        public int VisitCount { get; set; }
        public int TotalDispensed { get; set; }
    }

    public class GradeSummaryRow
    {
        public string GradeLevel { get; set; } = string.Empty;
        public int VisitCount { get; set; }
    }

    public class ReportViewModel
    {
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public string? GradeFilter { get; set; }

        public int TotalConsultations { get; set; }
        public int TotalMedicineUnitsDispensed { get; set; }
        public int LowOrExpiringMedicinesCount { get; set; }

        public List<MorbidityRow> TopReasons { get; set; } = new();
        public List<GradeSummaryRow> VisitsByGrade { get; set; } = new();
        public List<Consultation> FilteredConsultations { get; set; } = new();
        public List<Medicine> InventorySnapshot { get; set; } = new();
    }
}