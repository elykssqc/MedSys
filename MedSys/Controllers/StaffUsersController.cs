using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MedSys.Data;
using MedSys.Models;

namespace MedSys.Controllers
{
    [Authorize(Roles = "Admin")]
    public class StaffUsersController : Controller
    {
        private readonly ClinicDbContext _db;
        public StaffUsersController(ClinicDbContext db) => _db = db;

        public async Task<IActionResult> Index()
        {
            var users = await _db.StaffUsers
                .OrderBy(u => u.Role)
                .ThenBy(u => u.FullName)
                .ToListAsync();

            return View(users);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(string username, string fullName, string password)
        {
            var cleanUsername = username?.Trim() ?? string.Empty;
            var cleanName = fullName?.Trim() ?? string.Empty;
            const string assignedRole = "Nurse";

            if (string.IsNullOrWhiteSpace(cleanUsername) || string.IsNullOrWhiteSpace(cleanName) || string.IsNullOrWhiteSpace(password))
            {
                TempData["Error"] = "Username, Full Name, and Password are required.";
                return RedirectToAction(nameof(Index));
            }

            if (password.Length < 6)
            {
                TempData["Error"] = "Password must be at least 6 characters.";
                return RedirectToAction(nameof(Index));
            }

            var exists = await _db.StaffUsers
                .AnyAsync(u => u.Username.ToLower() == cleanUsername.ToLower());

            if (exists)
            {
                TempData["Error"] = $"Username '{cleanUsername}' is already taken.";
                return RedirectToAction(nameof(Index));
            }

            var user = new StaffUser
            {
                Username = cleanUsername,
                FullName = cleanName,
                Role = assignedRole
            };

            var hasher = new PasswordHasher<StaffUser>();
            user.PasswordHash = hasher.HashPassword(user, password);

            _db.StaffUsers.Add(user);
            await _db.SaveChangesAsync();

            TempData["Success"] = $"Staff account '{user.Username}' ({user.Role}) created.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateRole(int id, string role)
        {
            var user = await _db.StaffUsers.FindAsync(id);
            if (user == null) return NotFound();

            // Admins cannot change the role of themselves or any other Admin
            if (string.Equals(user.Role, "Admin", StringComparison.OrdinalIgnoreCase))
            {
                TempData["Error"] = "Admin roles cannot be modified.";
                return RedirectToAction(nameof(Index));
            }

            var newRole = string.Equals(role, "Admin", StringComparison.OrdinalIgnoreCase) ? "Admin" : "Nurse";
            user.Role = newRole;
            await _db.SaveChangesAsync();

            TempData["Success"] = $"Updated role for '{user.Username}' to {user.Role}.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(int id, string newPassword)
        {
            if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < 6)
            {
                TempData["Error"] = "New password must be at least 6 characters.";
                return RedirectToAction(nameof(Index));
            }

            var user = await _db.StaffUsers.FindAsync(id);
            if (user == null) return NotFound();

            var hasher = new PasswordHasher<StaffUser>();
            user.PasswordHash = hasher.HashPassword(user, newPassword);

            await _db.SaveChangesAsync();

            TempData["Success"] = $"Password reset for '{user.Username}'.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var user = await _db.StaffUsers.FindAsync(id);
            if (user == null) return NotFound();

            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (currentUserId == user.Id.ToString())
            {
                TempData["Error"] = "You cannot delete your own active account.";
                return RedirectToAction(nameof(Index));
            }

            if (string.Equals(user.Role, "Admin", StringComparison.OrdinalIgnoreCase))
            {
                TempData["Error"] = "Admin accounts cannot be deleted.";
                return RedirectToAction(nameof(Index));
            }

            _db.StaffUsers.Remove(user);
            await _db.SaveChangesAsync();

            TempData["Success"] = $"Deleted staff account '{user.Username}'.";
            return RedirectToAction(nameof(Index));
        }
    }
}