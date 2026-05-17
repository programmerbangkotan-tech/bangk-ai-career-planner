using Microsoft.EntityFrameworkCore;

namespace bangko_ai_career_planner.Models;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<CareerPlan> CareerPlans => Set<CareerPlan>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("Users");
            entity.HasIndex(e => e.Username).IsUnique();
            entity.HasIndex(e => e.Email).IsUnique();
            entity.HasIndex(e => e.ClerkId).IsUnique();
        });

        modelBuilder.Entity<CareerPlan>(entity =>
        {
            entity.ToTable("CareerPlans");
            entity.HasOne(e => e.User)
                  .WithMany(u => u.CareerPlans)
                  .HasForeignKey(e => e.UserId)
                  .OnDelete(DeleteBehavior.Cascade);
        });
    }
}