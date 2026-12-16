using System.ComponentModel;
using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MedSys.Data;
using MedSys.Models;

namespace MedSys.Controllers
{
    [Authorize]
    public class DashboardController : Controller
    {
        private readonly ClinicDbContext _db;
        private readonly IConfiguration _config;
        private readonly IWebHostEnvironment _env;

        public DashboardController(ClinicDbContext db, IConfiguration config, IWebHostEnvironment env)
        {
            _db = db;
            _config = config;
            _env = env;
        }

        public async Task<IActionResult> Index()
        {
            var today = DateTime.Today;

            var consultations = await _db.Consultations
                .Include(c => c.Student)
                .Include(c => c.Medicine)
                .OrderByDescending(c => c.VisitDate)
                .ToListAsync();

            var medicines = await _db.Medicines
                .OrderBy(m => m.ExpiryDate)
                .ThenBy(m => m.QuantityInStock)
                .ToListAsync();

            var totalStudents = await _db.Students.CountAsync();

            var alertMeds = medicines
                .Where(m => m.ExpiryDate.Date < today || m.GetStatus(today) != "In Stock")
                .ToList();

            var vm = new DashboardViewModel
            {
                TodayConsultationsCount = consultations.Count(c => c.VisitDate.Date == today),
                TotalStudentsCount = totalStudents,
                LowStockCount = medicines.Count(m => m.QuantityInStock <= m.LowStockThreshold),
                ExpiringOrExpiredCount = medicines.Count(m => m.ExpiryDate.Date <= today.AddDays(30)),
                AlertMedicines = alertMeds,
                RecentConsultations = consultations.Take(8).ToList()
            };

            return View(vm);
        }

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> BackupDatabase()
        {
            var connString = _config.GetConnectionString("DefaultConnection");
            if (string.IsNullOrWhiteSpace(connString))
            {
                TempData["Error"] = "Database connection string is missing.";
                return RedirectToAction(nameof(Index));
            }

            var parts = connString
                .Split(';', StringSplitOptions.RemoveEmptyEntries)
                .Select(p => p.Split('=', 2))
                .Where(p => p.Length == 2)
                .ToDictionary(p => p[0].Trim().ToLowerInvariant(), p => p[1].Trim());

            var server = parts.GetValueOrDefault("server", "localhost");
            var port = parts.GetValueOrDefault("port", "3306");
            var database = parts.GetValueOrDefault("database", "medsys_db");
            var userId = parts.GetValueOrDefault("user id", parts.GetValueOrDefault("uid", "root"));
            var password = parts.GetValueOrDefault("password", parts.GetValueOrDefault("pwd", ""));

            var mysqldumpPath = ResolveMysqldumpPath();
            if (mysqldumpPath == null)
            {
                TempData["Error"] = "Could not locate mysqldump.exe. Add your MySQL bin folder to PATH or install MySQL client tools.";
                return RedirectToAction(nameof(Index));
            }

            var tempPath = Path.Combine(Path.GetTempPath(), $"medsys_backup_{Guid.NewGuid():N}.sql");

            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = mysqldumpPath,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };

                psi.ArgumentList.Add("-h");
                psi.ArgumentList.Add(server);
                psi.ArgumentList.Add("-P");
                psi.ArgumentList.Add(port);
                psi.ArgumentList.Add("-u");
                psi.ArgumentList.Add(userId);

                if (!string.IsNullOrEmpty(password))
                {
                    psi.ArgumentList.Add($"-p{password}");
                }

                psi.ArgumentList.Add("--single-transaction");
                psi.ArgumentList.Add("--routines");
                psi.ArgumentList.Add("--triggers");
                psi.ArgumentList.Add(database);
                psi.ArgumentList.Add("-r");
                psi.ArgumentList.Add(tempPath);

                using var process = Process.Start(psi);
                if (process == null)
                {
                    TempData["Error"] = "Unable to start mysqldump process.";
                    return RedirectToAction(nameof(Index));
                }

                var stderr = await process.StandardError.ReadToEndAsync();
                await process.WaitForExitAsync();

                if (process.ExitCode != 0 || !System.IO.File.Exists(tempPath))
                {
                    TempData["Error"] = string.IsNullOrWhiteSpace(stderr)
                        ? "MySQL backup failed. Verify MySQL credentials and database access."
                        : $"MySQL backup failed: {stderr.Trim()}";
                    return RedirectToAction(nameof(Index));
                }

                var bytes = await System.IO.File.ReadAllBytesAsync(tempPath);
                var fileName = $"medsys_backup_{DateTime.Now:yyyyMMdd_HHmm}.sql";
                return File(bytes, "application/sql", fileName);
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Backup error: {ex.Message}";
                return RedirectToAction(nameof(Index));
            }
            finally
            {
                if (System.IO.File.Exists(tempPath))
                    System.IO.File.Delete(tempPath);
            }
        }

        private static string? ResolveMysqldumpPath()
        {
            // 1. Check if already available in PATH
            try
            {
                var checkPsi = new ProcessStartInfo
                {
                    FileName = "mysqldump",
                    ArgumentList = { "--version" },
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                using var proc = Process.Start(checkPsi);
                if (proc != null)
                {
                    proc.WaitForExit(2000);
                    if (proc.ExitCode == 0)
                        return "mysqldump";
                }
            }
            catch (Win32Exception)
            {
                // Not in PATH; check common installation folders below
            }

            // 2. Check common Windows locations (MySQL Server, XAMPP, Laragon, Wamp)
            var candidatePaths = new List<string>
            {
                @"C:\xampp\mysql\bin\mysqldump.exe",
                @"C:\laragon\bin\mysql\current\bin\mysqldump.exe",
                @"C:\wamp64\bin\mysql\mysql8.0.31\bin\mysqldump.exe"
            };

            var programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            var programFilesX86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);

            foreach (var root in new[] { programFiles, programFilesX86 })
            {
                if (string.IsNullOrWhiteSpace(root)) continue;
                var mysqlBase = Path.Combine(root, "MySQL");
                if (Directory.Exists(mysqlBase))
                {
                    var matches = Directory.GetFiles(mysqlBase, "mysqldump.exe", SearchOption.AllDirectories);
                    candidatePaths.AddRange(matches);
                }
            }

            return candidatePaths.FirstOrDefault(System.IO.File.Exists);
        }
    }
}