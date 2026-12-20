using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace FleetRental.Data;

public class FleetRentalDesignTimeDbContextFactory : IDesignTimeDbContextFactory<FleetRentalDbContext>
{
    public FleetRentalDbContext CreateDbContext(string[] args)
    {
        var directory = Directory.GetCurrentDirectory();
        if (!File.Exists(Path.Combine(directory, "appsettings.json")) &&
            File.Exists(Path.Combine(directory, "FleetRental", "appsettings.json")))
            directory = Path.Combine(directory, "FleetRental");
        var configuration = new ConfigurationBuilder()
            .SetBasePath(directory)
            .AddJsonFile("appsettings.json")
            .AddJsonFile("appsettings.Development.json", optional: true)
            .AddEnvironmentVariables()
            .Build();
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("اتصال قاعدة البيانات غير مضبوط لأدوات التصميم.");
        var options = new DbContextOptionsBuilder<FleetRentalDbContext>()
            .UseSqlServer(connectionString)
            .Options;
        return new FleetRentalDbContext(options);
    }
}
