using Microsoft.EntityFrameworkCore;
using MedSys.Models;

namespace MedSys.Data
{
    public class ClinicDbContext : DbContext
    {
        public ClinicDbContext(DbContextOptions<ClinicDbContext> options) : base(options) { }

        public DbSet<Student> Students => Set<Student>();
        public DbSet<Medicine> Medicines => Set<Medicine>();
        public DbSet<Consultation> Consultations => Set<Consultation>();
        public DbSet<StaffUser> StaffUsers => Set<StaffUser>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Student>().HasData(
                new Student { StudentId = "1002468", FullName = "Alexander Smith", DateOfBirth = new DateTime(2007, 11, 12), Gender = "Male", GradeLevel = "11", Allergies = "Peanuts, Amoxicillin, Latex" },
                new Student { StudentId = "1003159", FullName = "Bianca Martinez", DateOfBirth = new DateTime(2008, 3, 4), Gender = "Female", GradeLevel = "10", Allergies = "None" },
                new Student { StudentId = "1002871", FullName = "Christopher Tang", DateOfBirth = new DateTime(2007, 8, 19), Gender = "Male", GradeLevel = "11", Allergies = "Aspirin" },
                new Student { StudentId = "1003502", FullName = "Danielle Lee", DateOfBirth = new DateTime(2009, 1, 14), Gender = "Female", GradeLevel = "9", Allergies = "None" }
            );

            modelBuilder.Entity<Medicine>().HasData(
                new Medicine { Id = 1, Name = "Paracetamol 500mg", BatchNumber = "AB12345", ExpiryDate = new DateTime(2027, 6, 14), QuantityInStock = 500, LowStockThreshold = 20 },
                new Medicine { Id = 2, Name = "Ibuprofen 200mg", BatchNumber = "XY67890", ExpiryDate = new DateTime(2027, 4, 14), QuantityInStock = 10, LowStockThreshold = 20 },
                new Medicine { Id = 3, Name = "Amoxicillin 250mg", BatchNumber = "AZ45678", ExpiryDate = new DateTime(2026, 12, 29), QuantityInStock = 100, LowStockThreshold = 20 },
                new Medicine { Id = 4, Name = "Azithromycin 200mg", BatchNumber = "AB12345", ExpiryDate = new DateTime(2027, 5, 14), QuantityInStock = 500, LowStockThreshold = 20 },
                new Medicine { Id = 5, Name = "Cetirizine 250mg", BatchNumber = "XY67890", ExpiryDate = new DateTime(2027, 8, 14), QuantityInStock = 70, LowStockThreshold = 20 }
            );
        }
    }
}