using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MedSys.Data;
using MedSys.Models;

namespace MedSys.Controllers
{
    [Authorize]
    public class MedicinesController : Controller
    {
        private readonly ClinicDbContext _db;
        public MedicinesController(ClinicDbContext db) => _db = db;

        public async Task<IActionResult> Index()
        {
            var items = await _db.Medicines.OrderBy(m => m.Name).ToListAsync();
            return View(items);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(string name, string batchNumber, DateTime expiryDate, int quantityInStock, int lowStockThreshold = 20)
        {
            if (string.IsNullOrWhiteSpace(name) || quantityInStock < 0)
            {
                TempData["Error"] = "Provide a valid medicine name and non-negative quantity.";
                return RedirectToAction(nameof(Index));
            }

            _db.Medicines.Add(new Medicine
            {
                Name = name.Trim(),
                BatchNumber = string.IsNullOrWhiteSpace(batchNumber) ? "BATCH-01" : batchNumber.Trim(),
                ExpiryDate = expiryDate,
                QuantityInStock = quantityInStock,
                LowStockThreshold = lowStockThreshold < 1 ? 1 : lowStockThreshold
            });

            await _db.SaveChangesAsync();
            TempData["Success"] = "Medicine batch added to inventory.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Restock(int id, int addQuantity)
        {
            if (addQuantity <= 0)
            {
                TempData["Error"] = "Restock quantity must be greater than zero.";
                return RedirectToAction(nameof(Index));
            }

            var med = await _db.Medicines.FindAsync(id);
            if (med == null) return NotFound();

            med.QuantityInStock += addQuantity;
            await _db.SaveChangesAsync();

            TempData["Success"] = $"Added {addQuantity} units to '{med.Name}' (Batch {med.BatchNumber}).";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var med = await _db.Medicines.FindAsync(id);
            if (med == null) return NotFound();

            return View(med);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, string name, string batchNumber, DateTime expiryDate, int quantityInStock, int lowStockThreshold)
        {
            var med = await _db.Medicines.FindAsync(id);
            if (med == null) return NotFound();

            if (string.IsNullOrWhiteSpace(name) || quantityInStock < 0)
            {
                TempData["Error"] = "Medicine name is required and stock cannot be negative.";
                return RedirectToAction(nameof(Edit), new { id });
            }

            med.Name = name.Trim();
            med.BatchNumber = string.IsNullOrWhiteSpace(batchNumber) ? "BATCH-01" : batchNumber.Trim();
            med.ExpiryDate = expiryDate;
            med.QuantityInStock = quantityInStock;
            med.LowStockThreshold = lowStockThreshold < 1 ? 1 : lowStockThreshold;

            await _db.SaveChangesAsync();

            TempData["Success"] = $"Updated '{med.Name}' batch details.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            using var tx = await _db.Database.BeginTransactionAsync();

            var med = await _db.Medicines.FindAsync(id);
            if (med == null) return NotFound();

            var linkedConsultations = await _db.Consultations
                .Where(c => c.MedicineId == id)
                .ToListAsync();

            foreach (var c in linkedConsultations)
            {
                c.MedicineId = null;
            }

            _db.Medicines.Remove(med);
            await _db.SaveChangesAsync();
            await tx.CommitAsync();

            TempData["Success"] = $"Deleted medicine batch '{med.Name}'.";
            return RedirectToAction(nameof(Index));
        }
    }
}