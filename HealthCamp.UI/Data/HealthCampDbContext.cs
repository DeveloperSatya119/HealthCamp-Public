using HealthCamp.UI.Models;
using Microsoft.EntityFrameworkCore;

namespace HealthCamp.UI.Data;

public class HealthCampDbContext(DbContextOptions<HealthCampDbContext> options) : DbContext(options)
{
    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<EmployeeHealthCheckup> EmployeeHealthCheckups => Set<EmployeeHealthCheckup>();
    public DbSet<ApplicationLog> ApplicationLogs => Set<ApplicationLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<AppUser>()
            .HasIndex(user => user.UserName)
            .IsUnique();

        modelBuilder.Entity<AppUser>()
            .Property(user => user.Role)
            .HasConversion<string>()
            .HasMaxLength(20);

        modelBuilder.Entity<EmployeeHealthCheckup>()
            .ToTable("EmployeeHealthCheckup");

        modelBuilder.Entity<ApplicationLog>()
            .ToTable("ApplicationLog");
    }
}
