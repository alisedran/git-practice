using Microsoft.EntityFrameworkCore;

namespace Plant_Nursery.Data;

public sealed class PlantNurseryDbContext(DbContextOptions<PlantNurseryDbContext> options)
    : DbContext(options);
