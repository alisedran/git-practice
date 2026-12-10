using Microsoft.EntityFrameworkCore;
using Plant_Nursery.Data;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Mashtal");

builder.Services.AddDbContext<PlantNurseryDbContext>(options =>
    options.UseSqlServer(connectionString));

var app = builder.Build();

app.MapGet("/", () => "Hello World!");

app.MapGet("/health/database", async (PlantNurseryDbContext db) =>
{
    var canConnect = await db.Database.CanConnectAsync();

    return canConnect
        ? Results.Ok(new { database = "Mashtal", connected = true })
        : Results.Problem("Could not connect to the Mashtal database.");
});

app.Run();
