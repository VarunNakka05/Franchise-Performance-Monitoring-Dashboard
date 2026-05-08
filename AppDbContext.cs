using FranchiseMonitoring.Models;
using Microsoft.EntityFrameworkCore;

namespace FranchiseMonitoring.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<User> Users { get; set; }
        public DbSet<Business> Businesses { get; set; }
        public DbSet<Franchise> Franchises { get; set; }
        public DbSet<Metric> Metrics { get; set; }
        public DbSet<QualityScore> QualityScores { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<QualityScore>()
                .HasOne(q => q.Franchise)
                .WithOne(f => f.ScoreRecord)
                .HasForeignKey<QualityScore>(q => q.FranchiseId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<User>()
                .HasIndex(u => u.Username)
                .IsUnique();

            modelBuilder.Entity<User>()
                .HasIndex(u => u.Email)
                .IsUnique();

            modelBuilder.Entity<Franchise>()
                .HasOne(f => f.Owner)
                .WithMany()
                .HasForeignKey(f => f.OwnerId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Franchise>()
                .HasOne(f => f.Business)
                .WithMany(b => b.Franchises)
                .HasForeignKey(f => f.BusinessId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Metric>()
                .Property(m => m.Sales)
                .HasPrecision(18, 2);
            modelBuilder.Entity<Metric>()
                .Property(m => m.Revenue)
                .HasPrecision(18, 2);
            modelBuilder.Entity<Metric>()
                .Property(m => m.Profit)
                .HasPrecision(18, 2);
        }
    }
}
