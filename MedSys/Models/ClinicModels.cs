using System.ComponentModel.DataAnnotations;

namespace MedSys.Models
{
    public class Student
    {
        [Key]
        public string StudentId { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public DateTime DateOfBirth { get; set; }
        public string Gender { get; set; } = string.Empty;
        public string GradeLevel { get; set; } = string.Empty;
        public string Allergies { get; set; } = "None";

        public ICollection<Consultation> Consultations { get; set; } = new List<Consultation>();
    }

    public class Medicine
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string BatchNumber { get; set; } = string.Empty;
        public DateTime ExpiryDate { get; set; }
        public int QuantityInStock { get; set; }
        public int LowStockThreshold { get; set; } = 20;

        public string GetStatus(DateTime today)
        {
            if (QuantityInStock <= LowStockThreshold) return "Low Stock";
            if (ExpiryDate.Date <= today.Date.AddDays(30)) return "Expiring Soon";
            return "In Stock";
        }
    }

    public class Consultation
    {
        public int Id { get; set; }
        public string StudentId { get; set; } = string.Empty;
        public Student? Student { get; set; }

        public DateTime VisitDate { get; set; } = DateTime.Now;
        public string Reason { get; set; } = string.Empty;
        public string Provider { get; set; } = string.Empty;

        public int? MedicineId { get; set; }
        public Medicine? Medicine { get; set; }
        public int QuantityDispensed { get; set; }
    }

    public class StaffUser
    {
        public int Id { get; set; }
        public string Username { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Role { get; set; } = "Nurse"; // "Admin" or "Nurse"
        public string PasswordHash { get; set; } = string.Empty;
    }
}