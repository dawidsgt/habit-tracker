using HabitTracker.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace HabitTracker.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Habit> Habits => Set<Habit>();
    public DbSet<HabitLog> HabitLogs => Set<HabitLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Habit>(e =>
        {
            e.Property(x => x.Name).IsRequired().HasMaxLength(200);
            e.Property(x => x.Category).HasMaxLength(100);
            e.Property(x => x.Frequency).HasMaxLength(20).IsRequired();
            e.Property(x => x.CustomDays).HasMaxLength(100);
        });

        modelBuilder.Entity<HabitLog>(e =>
        {
            e.Property(x => x.Status).HasMaxLength(20).IsRequired();
            e.HasOne(x => x.Habit)
             .WithMany(h => h.Logs)
             .HasForeignKey(x => x.HabitId)
             .OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.HabitId, x.Date }).IsUnique();
        });
    }
}
