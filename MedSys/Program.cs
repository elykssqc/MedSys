using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MedSys.Data;
using MedSys.Models;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllersWithViews();

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

builder.Services.AddDbContext<ClinicDbContext>(options =>
    options.UseMySQL(connectionString));

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";
    });

builder.Services.AddAuthorization();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
    db.Database.Migrate();

    var hasher = new PasswordHasher<StaffUser>();

    if (!db.StaffUsers.Any(u => u.Username == "admin"))
    {
        var admin = new StaffUser
        {
            Username = "admin",
            FullName = "Clinic Administrator",
            Role = "Admin"
        };
        admin.PasswordHash = hasher.HashPassword(admin, "Admin@123");
        db.StaffUsers.Add(admin);
    }

    if (!db.StaffUsers.Any(u => u.Username == "nurse"))
    {
        var nurse = new StaffUser
        {
            Username = "nurse",
            FullName = "School Nurse",
            Role = "Nurse"
        };
        nurse.PasswordHash = hasher.HashPassword(nurse, "Nurse@123");
        db.StaffUsers.Add(nurse);
    }

    db.SaveChanges();
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Dashboard}/{action=Index}/{id?}");

app.Run();