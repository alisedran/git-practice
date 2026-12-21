using FleetRental.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace FleetRental.Data;

public class FleetRentalDbContext : IdentityDbContext<IdentityUser>
{
    public FleetRentalDbContext(DbContextOptions<FleetRentalDbContext> options) : base(options)
    {
    }

    public DbSet<Vehicle> Vehicles => Set<Vehicle>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Contract> Contracts => Set<Contract>();
    public DbSet<ContractVehicle> ContractVehicles => Set<ContractVehicle>();
    public DbSet<ContractPayment> ContractPayments => Set<ContractPayment>();
    public DbSet<VehicleObligation> VehicleObligations => Set<VehicleObligation>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Vehicle>(e =>
        {
            e.HasIndex(v => v.PlateNumber).IsUnique();
            e.HasIndex(v => v.ChassisNumber).IsUnique().HasFilter("[ChassisNumber] IS NOT NULL AND [ChassisNumber] <> N''");
            e.Property(v => v.PurchasePrice).HasColumnType("decimal(18,0)");
            e.Property(v => v.Status).HasConversion<string>().HasMaxLength(20);
        });

        builder.Entity<Customer>(e =>
        {
            e.Property(c => c.NationalId).HasMaxLength(30);
            e.Property(c => c.Phone).HasMaxLength(20);
            e.HasIndex(c => c.NationalId).IsUnique();
        });

        builder.Entity<Contract>(e =>
        {
            e.Property(c => c.AgreedPrice).HasColumnType("decimal(18,0)");
            e.Property(c => c.DownPayment).HasColumnType("decimal(18,0)");
            e.Property(c => c.ClosingPendingAmount).HasColumnType("decimal(18,0)");
            e.Property(c => c.ClosingWaivedAmount).HasColumnType("decimal(18,0)");
            e.Property(c => c.Status).HasConversion<string>().HasMaxLength(30);
            e.Ignore(c => c.InitialBalance);

            e.HasOne(c => c.Customer).WithMany(c => c.Contracts)
                .HasForeignKey(c => c.CustomerId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<ContractVehicle>(e =>
        {
            e.HasIndex(v => new { v.ContractId, v.VehicleId }).IsUnique();
            e.HasIndex(v => v.VehicleId).IsUnique().HasFilter("[Status] = N'Active'");
            e.Property(v => v.AgreedPrice).HasColumnType("decimal(18,0)");
            e.Property(v => v.DownPayment).HasColumnType("decimal(18,0)");
            e.Property(v => v.Status).HasConversion<string>().HasMaxLength(20);
            e.HasOne(v => v.Contract).WithMany(c => c.Vehicles)
                .HasForeignKey(v => v.ContractId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(v => v.Vehicle).WithMany(v => v.ContractVehicles)
                .HasForeignKey(v => v.VehicleId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<ContractPayment>(e =>
        {
            e.Property(p => p.Amount).HasColumnType("decimal(18,0)");
            e.Property(p => p.Type).HasConversion<string>().HasMaxLength(30);
            e.Property(p => p.Method).HasConversion<string>().HasMaxLength(30);

            e.HasOne(p => p.Contract).WithMany(c => c.Payments)
                .HasForeignKey(p => p.ContractId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<VehicleObligation>(e =>
        {
            e.Property(o => o.Amount).HasColumnType("decimal(18,0)");
            e.Property(o => o.Type).HasConversion<string>().HasMaxLength(30);
            e.Property(o => o.Status).HasConversion<string>().HasMaxLength(30);

            e.HasOne(o => o.Vehicle).WithMany(v => v.Obligations)
                .HasForeignKey(o => o.VehicleId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(o => o.Contract).WithMany(c => c.Obligations)
                .HasForeignKey(o => o.ContractId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<AuditLog>(e =>
        {
            e.HasIndex(a => a.Timestamp);
        });
    }
}
