using Microsoft.EntityFrameworkCore;
using MiNuml.Models;

namespace MiNuml.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<Student> Students => Set<Student>();
    public DbSet<Medicine> Medicines => Set<Medicine>();
    public DbSet<Visit> Visits => Set<Visit>();
    public DbSet<Referral> Referrals => Set<Referral>();
    public DbSet<RestockOrder> RestockOrders => Set<RestockOrder>();
    public DbSet<CalendarEvent> CalendarEvents => Set<CalendarEvent>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Student>().HasIndex(s => s.StudentNumber).IsUnique();
        b.Entity<AppUser>().HasIndex(u => u.Email).IsUnique();
        b.Entity<Medicine>().HasIndex(m => m.Name).IsUnique();

        // Student 1 --- 0..1 AppUser
        b.Entity<AppUser>()
            .HasOne(u => u.Student)
            .WithOne(s => s.User)
            .HasForeignKey<AppUser>(u => u.StudentId)
            .OnDelete(DeleteBehavior.SetNull);

        // Student 1 --- * Visit
        b.Entity<Visit>()
            .HasOne(v => v.Student).WithMany(s => s.Visits)
            .HasForeignKey(v => v.StudentId)
            .OnDelete(DeleteBehavior.Cascade);

        // Medicine 1 --- * Visit
        b.Entity<Visit>()
            .HasOne(v => v.Medicine).WithMany(m => m.Visits)
            .HasForeignKey(v => v.MedicineId)
            .OnDelete(DeleteBehavior.Restrict);

        // Student 1 --- * Referral
        b.Entity<Referral>()
            .HasOne(r => r.Student).WithMany(s => s.Referrals)
            .HasForeignKey(r => r.StudentId)
            .OnDelete(DeleteBehavior.Cascade);

        // Visit 1 --- 0..1 Referral (restrict avoids multiple cascade paths in SQL Server)
        b.Entity<Referral>()
            .HasOne(r => r.Visit).WithOne(v => v.Referral)
            .HasForeignKey<Referral>(r => r.VisitId)
            .OnDelete(DeleteBehavior.Restrict);

        // Medicine 1 --- * RestockOrder
        b.Entity<RestockOrder>()
            .HasOne(o => o.Medicine).WithMany(m => m.RestockOrders)
            .HasForeignKey(o => o.MedicineId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
