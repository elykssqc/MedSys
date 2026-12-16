using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MedSys.Data;
using MedSys.Models;

namespace MedSys.Controllers
{
    [Authorize]
    public class StudentsController : Controller
    {
        private readonly ClinicDbContext _db;
        public StudentsController(ClinicDbContext db) => _db = db;

        public async Task<IActionResult> Index(string? search, string? selectedId)
        {
            var allStudents = await _db.Students
                .Include(s => s.Consultations)
                    .ThenInclude(c => c.Medicine)
                .OrderBy(s => s.FullName)
                .ToListAsync();

            var filtered = string.IsNullOrWhiteSpace(search)
                ? allStudents
                : allStudents.Where(s =>
                    s.StudentId.Contains(search.Trim(), StringComparison.OrdinalIgnoreCase) ||
                    s.FullName.Contains(search.Trim(), StringComparison.OrdinalIgnoreCase))
                  .ToList();

            Student? activeStudent = null;
            if (!string.IsNullOrWhiteSpace(selectedId))
                activeStudent = filtered.FirstOrDefault(s => s.StudentId == selectedId)
                             ?? allStudents.FirstOrDefault(s => s.StudentId == selectedId);

            activeStudent ??= filtered.FirstOrDefault();

            ViewBag.Search = search ?? string.Empty;
            ViewBag.AllStudents = filtered;
            ViewBag.Medicines = await _db.Medicines.OrderBy(m => m.Name).ToListAsync();

            return View(activeStudent);
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View(new Student { DateOfBirth = DateTime.Today.AddYears(-15), Allergies = "None" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(string studentId, string fullName, DateTime dateOfBirth, string gender, string gradeLevel, string? allergies)
        {
            var cleanId = studentId?.Trim() ?? string.Empty;
            var cleanName = fullName?.Trim() ?? string.Empty;

            if (string.IsNullOrWhiteSpace(cleanId) || string.IsNullOrWhiteSpace(cleanName))
            {
                TempData["Error"] = "Student ID and Full Name are required.";
                return RedirectToAction(nameof(Index));
            }

            if (await _db.Students.AnyAsync(s => s.StudentId == cleanId))
            {
                TempData["Error"] = $"Student ID '{cleanId}' already exists.";
                return RedirectToAction(nameof(Index), new { search = cleanId });
            }

            var student = new Student
            {
                StudentId = cleanId,
                FullName = cleanName,
                DateOfBirth = dateOfBirth,
                Gender = string.IsNullOrWhiteSpace(gender) ? "Unspecified" : gender.Trim(),
                GradeLevel = string.IsNullOrWhiteSpace(gradeLevel) ? "N/A" : gradeLevel.Trim(),
                Allergies = string.IsNullOrWhiteSpace(allergies) ? "None" : allergies.Trim()
            };

            _db.Students.Add(student);
            await _db.SaveChangesAsync();

            TempData["Success"] = $"Student '{student.FullName}' added.";
            return RedirectToAction(nameof(Index), new { selectedId = student.StudentId });
        }

        [HttpGet]
        public async Task<IActionResult> Edit(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return NotFound();

            var student = await _db.Students.FindAsync(id);
            if (student == null) return NotFound();

            return View(student);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(string id, string fullName, DateTime dateOfBirth, string gender, string gradeLevel, string? allergies)
        {
            var student = await _db.Students.FindAsync(id);
            if (student == null) return NotFound();

            if (string.IsNullOrWhiteSpace(fullName))
            {
                TempData["Error"] = "Full Name cannot be empty.";
                return RedirectToAction(nameof(Edit), new { id });
            }

            student.FullName = fullName.Trim();
            student.DateOfBirth = dateOfBirth;
            student.Gender = string.IsNullOrWhiteSpace(gender) ? "Unspecified" : gender.Trim();
            student.GradeLevel = string.IsNullOrWhiteSpace(gradeLevel) ? "N/A" : gradeLevel.Trim();
            student.Allergies = string.IsNullOrWhiteSpace(allergies) ? "None" : allergies.Trim();

            await _db.SaveChangesAsync();

            TempData["Success"] = $"Updated profile for '{student.FullName}'.";
            return RedirectToAction(nameof(Index), new { selectedId = student.StudentId });
        }
    }
}