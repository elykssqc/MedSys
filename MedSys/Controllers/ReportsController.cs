using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MedSys.Data;
using MedSys.Models;

namespace MedSys.Controllers
{
    [Authorize]
    public class ReportsController : Controller
    {
        private readonly ClinicDbContext _db;
        public ReportsController(ClinicDbContext db) => _db = db;

        public async Task<IActionResult> Index(DateTime? fromDate, DateTime? toDate, string? gradeFilter)
        {
            var query = _db.Consultations
                .Include(c => c.Student)
                .Include(c => c.Medicine)
                .AsQueryable();

            if (fromDate.HasValue)
                query = query.Where(c => c.VisitDate.Date >= fromDate.Value.Date);

            if (toDate.HasValue)
                query = query.Where(c => c.VisitDate.Date <= toDate.Value.Date);

            if (!string.IsNullOrWhiteSpace(gradeFilter) && gradeFilter != "All")
                query = query.Where(c => c.Student != null && c.Student.GradeLevel == gradeFilter);

            var consultations = await query
                .OrderByDescending(c => c.VisitDate)
                .ToListAsync();

            var medicines = await _db.Medicines
                .OrderBy(m => m.Name)
                .ToListAsync();

            var today = DateTime.Today;

            var vm = new ReportViewModel
            {
                FromDate = fromDate,
                ToDate = toDate,
                GradeFilter = gradeFilter ?? "All",
                TotalConsultations = consultations.Count,
                TotalMedicineUnitsDispensed = consultations.Sum(c => c.QuantityDispensed),
                LowOrExpiringMedicinesCount = medicines.Count(m => m.GetStatus(today) != "In Stock"),
                TopReasons = consultations
                    .GroupBy(c => string.IsNullOrWhiteSpace(c.Reason) ? "Unspecified" : c.Reason.Trim())
                    .Select(g => new MorbidityRow
                    {
                        Reason = g.Key,
                        VisitCount = g.Count(),
                        TotalDispensed = g.Sum(x => x.QuantityDispensed)
                    })
                    .OrderByDescending(r => r.VisitCount)
                    .ThenBy(r => r.Reason)
                    .ToList(),
                VisitsByGrade = consultations
                    .GroupBy(c => c.Student?.GradeLevel ?? "N/A")
                    .Select(g => new GradeSummaryRow
                    {
                        GradeLevel = g.Key,
                        VisitCount = g.Count()
                    })
                    .OrderBy(g => g.GradeLevel)
                    .ToList(),
                FilteredConsultations = consultations,
                InventorySnapshot = medicines
            };

            ViewBag.Grades = await _db.Students
                .Select(s => s.GradeLevel)
                .Distinct()
                .OrderBy(g => g)
                .ToListAsync();

            return View(vm);
        }

        [HttpGet]
        public async Task<IActionResult> ExportCsv(DateTime? fromDate, DateTime? toDate, string? gradeFilter)
        {
            var query = _db.Consultations
                .Include(c => c.Student)
                .Include(c => c.Medicine)
                .AsQueryable();

            if (fromDate.HasValue)
                query = query.Where(c => c.VisitDate.Date >= fromDate.Value.Date);

            if (toDate.HasValue)
                query = query.Where(c => c.VisitDate.Date <= toDate.Value.Date);

            if (!string.IsNullOrWhiteSpace(gradeFilter) && gradeFilter != "All")
                query = query.Where(c => c.Student != null && c.Student.GradeLevel == gradeFilter);

            var rows = await query.OrderByDescending(c => c.VisitDate).ToListAsync();

            var sb = new StringBuilder();
            sb.AppendLine("VisitDate,StudentId,StudentName,GradeLevel,Reason,Provider,Medicine,QuantityDispensed");

            foreach (var c in rows)
            {
                string Esc(string? val) => $"\"{(val ?? "").Replace("\"", "\"\"")}\"";
                sb.AppendLine(string.Join(",",
                    Esc(c.VisitDate.ToString("yyyy-MM-dd HH:mm")),
                    Esc(c.StudentId),
                    Esc(c.Student?.FullName),
                    Esc(c.Student?.GradeLevel),
                    Esc(c.Reason),
                    Esc(c.Provider),
                    Esc(c.Medicine?.Name ?? "None"),
                    c.QuantityDispensed
                ));
            }

            var bytes = Encoding.UTF8.GetBytes(sb.ToString());
            return File(bytes, "text/csv", $"medsys-report-{DateTime.Today:yyyyMMdd}.csv");
        }
    }
}