using CarDamageEstimator.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace CarDamageEstimator.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Vehicle> Vehicles => Set<Vehicle>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Vehicle>(e =>
        {
            e.Property(v => v.Make).HasMaxLength(50).IsRequired();
            e.Property(v => v.Model).HasMaxLength(50).IsRequired();
            e.Property(v => v.Vin).HasMaxLength(17);
        });
    }
}
