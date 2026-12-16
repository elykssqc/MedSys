using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MedSys.Data;
using MedSys.Models;

namespace MedSys.Controllers
{
    [Authorize]
    public class ConsultationsController : Controller
    {
        private readonly ClinicDbContext _db;
        public ConsultationsController(ClinicDbContext db) => _db = db;

        private string GetLockedProviderName(string? fallback = null)
        {
            var fullName = User.FindFirst("FullName")?.Value?.Trim();
            if (!string.IsNullOrWhiteSpace(fullName))
                return fullName;

            var username = User.Identity?.Name?.Trim();
            if (!string.IsNullOrWhiteSpace(username))
                return username;

            return !string.IsNullOrWhiteSpace(fallback) ? fallback.Trim() : "Clinic Staff";
        }

        private static bool HasAllergyConflict(string? studentAllergies, string medicineName)
        {
            if (string.IsNullOrWhiteSpace(studentAllergies) || string.IsNullOrWhiteSpace(medicineName))
                return false;

            var trimmed = studentAllergies.Trim();
            if (string.Equals(trimmed, "None", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(trimmed, "N/A", StringComparison.OrdinalIgnoreCase))
                return false;

            var allergies = trimmed.Split(new[] { ',', ';', '/', '\n', '\r' },
                StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            return allergies.Any(allergy =>
                medicineName.Contains(allergy, StringComparison.OrdinalIgnoreCase) ||
                allergy.Contains(medicineName, StringComparison.OrdinalIgnoreCase));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(string studentId, string reason, int? medicineId, int quantityDispensed)
        {
            if (string.IsNullOrWhiteSpace(studentId) || string.IsNullOrWhiteSpace(reason))
                return RedirectToAction("Index", "Students", new { search = studentId });

            using var tx = await _db.Database.BeginTransactionAsync();

            var student = await _db.Students.FindAsync(studentId.Trim());
            if (student == null)
            {
                await tx.RollbackAsync();
                TempData["Error"] = "Selected student was not found.";
                return RedirectToAction("Index", "Students");
            }

            if (medicineId.HasValue && quantityDispensed > 0)
            {
                var med = await _db.Medicines.FindAsync(medicineId.Value);
                if (med == null)
                {
                    await tx.RollbackAsync();
                    TempData["Error"] = "Selected medicine was not found.";
                    return RedirectToAction("Index", "Students", new { search = student.StudentId, selectedId = student.StudentId });
                }

                if (HasAllergyConflict(student.Allergies, med.Name))
                {
                    await tx.RollbackAsync();
                    TempData["Error"] = $"Allergy Alert: {student.FullName} has a recorded allergy ({student.Allergies}) that conflicts with '{med.Name}'. Dispensing blocked.";
                    return RedirectToAction("Index", "Students", new { search = student.StudentId, selectedId = student.StudentId });
                }

                if (med.ExpiryDate.Date < DateTime.Today)
                {
                    await tx.RollbackAsync();
                    TempData["Error"] = $"Cannot dispense '{med.Name}' (Batch {med.BatchNumber}) because it expired on {med.ExpiryDate:yyyy-MM-dd}.";
                    return RedirectToAction("Index", "Students", new { search = student.StudentId, selectedId = student.StudentId });
                }

                if (med.QuantityInStock < quantityDispensed)
                {
                    await tx.RollbackAsync();
                    TempData["Error"] = "Not enough stock available for the selected medicine.";
                    return RedirectToAction("Index", "Students", new { search = student.StudentId, selectedId = student.StudentId });
                }

                med.QuantityInStock -= quantityDispensed;
            }
            else
            {
                medicineId = null;
                quantityDispensed = 0;
            }

            var consultation = new Consultation
            {
                StudentId = student.StudentId,
                VisitDate = DateTime.Now,
                Reason = reason.Trim(),
                Provider = GetLockedProviderName(),
                MedicineId = medicineId,
                QuantityDispensed = quantityDispensed
            };

            _db.Consultations.Add(consultation);
            await _db.SaveChangesAsync();
            await tx.CommitAsync();

            TempData["Success"] = "Consultation logged and inventory updated.";
            return RedirectToAction("Index", "Students", new { search = student.StudentId, selectedId = student.StudentId });
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var consultation = await _db.Consultations
                .Include(c => c.Student)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (consultation == null) return NotFound();

            ViewBag.Medicines = await _db.Medicines.OrderBy(m => m.Name).ToListAsync();
            ViewBag.LockedProvider = GetLockedProviderName(consultation.Provider);
            return View(consultation);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, string reason, int? medicineId, int quantityDispensed)
        {
            using var tx = await _db.Database.BeginTransactionAsync();

            var existing = await _db.Consultations
                .Include(c => c.Student)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (existing == null) return NotFound();

            if (existing.MedicineId.HasValue && existing.QuantityDispensed > 0)
            {
                var oldMed = await _db.Medicines.FindAsync(existing.MedicineId.Value);
                if (oldMed != null)
                    oldMed.QuantityInStock += existing.QuantityDispensed;
            }

            if (medicineId.HasValue && quantityDispensed > 0)
            {
                var newMed = await _db.Medicines.FindAsync(medicineId.Value);
                if (newMed == null)
                {
                    await tx.RollbackAsync();
                    TempData["Error"] = "Selected medicine was not found.";
                    return RedirectToAction("Index", "Students", new { search = existing.StudentId, selectedId = existing.StudentId });
                }

                if (HasAllergyConflict(existing.Student?.Allergies, newMed.Name))
                {
                    await tx.RollbackAsync();
                    TempData["Error"] = $"Allergy Alert: {existing.Student?.FullName ?? "Student"} has a recorded allergy ({existing.Student?.Allergies}) that conflicts with '{newMed.Name}'. Dispensing blocked.";
                    return RedirectToAction("Index", "Students", new { search = existing.StudentId, selectedId = existing.StudentId });
                }

                if (newMed.ExpiryDate.Date < DateTime.Today)
                {
                    await tx.RollbackAsync();
                    TempData["Error"] = $"Cannot dispense '{newMed.Name}' (Batch {newMed.BatchNumber}) because it expired on {newMed.ExpiryDate:yyyy-MM-dd}.";
                    return RedirectToAction("Index", "Students", new { search = existing.StudentId, selectedId = existing.StudentId });
                }

                if (newMed.QuantityInStock < quantityDispensed)
                {
                    await tx.RollbackAsync();
                    TempData["Error"] = "Insufficient stock for the updated dispensed quantity.";
                    return RedirectToAction("Index", "Students", new { search = existing.StudentId, selectedId = existing.StudentId });
                }

                newMed.QuantityInStock -= quantityDispensed;
            }
            else
            {
                medicineId = null;
                quantityDispensed = 0;
            }

            existing.Reason = reason.Trim();
            existing.Provider = GetLockedProviderName(existing.Provider);
            existing.MedicineId = medicineId;
            existing.QuantityDispensed = quantityDispensed;

            await _db.SaveChangesAsync();
            await tx.CommitAsync();

            TempData["Success"] = "Consultation updated and stock synced.";
            return RedirectToAction("Index", "Students", new { search = existing.StudentId, selectedId = existing.StudentId });
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            using var tx = await _db.Database.BeginTransactionAsync();

            var existing = await _db.Consultations.FindAsync(id);
            if (existing == null) return NotFound();

            if (existing.MedicineId.HasValue && existing.QuantityDispensed > 0)
            {
                var med = await _db.Medicines.FindAsync(existing.MedicineId.Value);
                if (med != null)
                    med.QuantityInStock += existing.QuantityDispensed;
            }

            var studentId = existing.StudentId;
            _db.Consultations.Remove(existing);

            await _db.SaveChangesAsync();
            await tx.CommitAsync();

            TempData["Success"] = "Consultation deleted and dispensed stock restored.";
            return RedirectToAction("Index", "Students", new { search = studentId, selectedId = studentId });
        }
    }
}