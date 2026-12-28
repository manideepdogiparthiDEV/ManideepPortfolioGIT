using EligibilityApi.Models;
using Microsoft.EntityFrameworkCore;

namespace EligibilityApi.Data;

public class EligibilityDbContext : DbContext
{
    public EligibilityDbContext(DbContextOptions<EligibilityDbContext> options)
        : base(options)
    {
    }

    public DbSet<EligibilityCase> Cases => Set<EligibilityCase>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<EligibilityCase>(entity =>
        {
            entity.HasKey(c => c.Id);
            entity.HasIndex(c => c.CaseNumber).IsUnique();
            entity.Property(c => c.CaseNumber).HasMaxLength(20).IsRequired();
            entity.Property(c => c.ApplicantName).HasMaxLength(100).IsRequired();
            entity.Property(c => c.ProgramCode).HasMaxLength(20).IsRequired();
            entity.Property(c => c.MonthlyIncome).HasPrecision(12, 2);
            entity.Property(c => c.Status).HasMaxLength(20).IsRequired();
        });
    }
}
