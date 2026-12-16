using System;
using Microsoft.EntityFrameworkCore.Migrations;
using MySql.EntityFrameworkCore.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace MedSys.Migrations
{
    /// <inheritdoc />
    public partial class InitialMySqlCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "Medicines",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    Name = table.Column<string>(type: "longtext", nullable: false),
                    BatchNumber = table.Column<string>(type: "longtext", nullable: false),
                    ExpiryDate = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    QuantityInStock = table.Column<int>(type: "int", nullable: false),
                    LowStockThreshold = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Medicines", x => x.Id);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "StaffUsers",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    Username = table.Column<string>(type: "longtext", nullable: false),
                    FullName = table.Column<string>(type: "longtext", nullable: false),
                    Role = table.Column<string>(type: "longtext", nullable: false),
                    PasswordHash = table.Column<string>(type: "longtext", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StaffUsers", x => x.Id);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "Students",
                columns: table => new
                {
                    StudentId = table.Column<string>(type: "varchar(255)", nullable: false),
                    FullName = table.Column<string>(type: "longtext", nullable: false),
                    DateOfBirth = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    Gender = table.Column<string>(type: "longtext", nullable: false),
                    GradeLevel = table.Column<string>(type: "longtext", nullable: false),
                    Allergies = table.Column<string>(type: "longtext", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Students", x => x.StudentId);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "Consultations",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    StudentId = table.Column<string>(type: "varchar(255)", nullable: false),
                    VisitDate = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    Reason = table.Column<string>(type: "longtext", nullable: false),
                    Provider = table.Column<string>(type: "longtext", nullable: false),
                    MedicineId = table.Column<int>(type: "int", nullable: true),
                    QuantityDispensed = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Consultations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Consultations_Medicines_MedicineId",
                        column: x => x.MedicineId,
                        principalTable: "Medicines",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Consultations_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "StudentId",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.InsertData(
                table: "Medicines",
                columns: new[] { "Id", "BatchNumber", "ExpiryDate", "LowStockThreshold", "Name", "QuantityInStock" },
                values: new object[,]
                {
                    { 1, "AB12345", new DateTime(2027, 6, 14, 0, 0, 0, 0, DateTimeKind.Unspecified), 20, "Paracetamol 500mg", 500 },
                    { 2, "XY67890", new DateTime(2027, 4, 14, 0, 0, 0, 0, DateTimeKind.Unspecified), 20, "Ibuprofen 200mg", 10 },
                    { 3, "AZ45678", new DateTime(2026, 12, 29, 0, 0, 0, 0, DateTimeKind.Unspecified), 20, "Amoxicillin 250mg", 100 },
                    { 4, "AB12345", new DateTime(2027, 5, 14, 0, 0, 0, 0, DateTimeKind.Unspecified), 20, "Azithromycin 200mg", 500 },
                    { 5, "XY67890", new DateTime(2027, 8, 14, 0, 0, 0, 0, DateTimeKind.Unspecified), 20, "Cetirizine 250mg", 70 }
                });

            migrationBuilder.InsertData(
                table: "Students",
                columns: new[] { "StudentId", "Allergies", "DateOfBirth", "FullName", "Gender", "GradeLevel" },
                values: new object[,]
                {
                    { "1002468", "Peanuts, Amoxicillin, Latex", new DateTime(2007, 11, 12, 0, 0, 0, 0, DateTimeKind.Unspecified), "Alexander Smith", "Male", "11" },
                    { "1002871", "Aspirin", new DateTime(2007, 8, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), "Christopher Tang", "Male", "11" },
                    { "1003159", "None", new DateTime(2008, 3, 4, 0, 0, 0, 0, DateTimeKind.Unspecified), "Bianca Martinez", "Female", "10" },
                    { "1003502", "None", new DateTime(2009, 1, 14, 0, 0, 0, 0, DateTimeKind.Unspecified), "Danielle Lee", "Female", "9" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Consultations_MedicineId",
                table: "Consultations",
                column: "MedicineId");

            migrationBuilder.CreateIndex(
                name: "IX_Consultations_StudentId",
                table: "Consultations",
                column: "StudentId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Consultations");

            migrationBuilder.DropTable(
                name: "StaffUsers");

            migrationBuilder.DropTable(
                name: "Medicines");

            migrationBuilder.DropTable(
                name: "Students");
        }
    }
}
