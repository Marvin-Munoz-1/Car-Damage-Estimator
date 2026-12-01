using CarDamageEstimator.Api.Data;
using CarDamageEstimator.Api.Models;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// ---------- Services ----------
builder.Services.AddOpenApi();

// Connection string comes from user-secrets locally and from
// App Service "Connection strings" / environment variables in Azure.
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// CORS: allowed frontend origins are set per environment (appsettings / App Service config).
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
    p.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();

// ---------- Startup tasks ----------
// Applies pending EF Core migrations when enabled (handy on the free tier; turn off if you
// move migrations into the pipeline later).
if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    using var scope = app.Services.CreateScope();
    scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.Migrate();
}

// ---------- Middleware ----------
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi(); // OpenAPI JSON at /openapi/v1.json
}

app.UseHttpsRedirection();
app.UseCors();

// ---------- Endpoints ----------
app.MapGet("/health", (IHostEnvironment env) =>
    Results.Ok(new { status = "healthy", environment = env.EnvironmentName }));

var vehicles = app.MapGroup("/api/vehicles");

vehicles.MapGet("/", async (AppDbContext db) =>
    await db.Vehicles.AsNoTracking().OrderByDescending(v => v.CreatedAt).ToListAsync());

vehicles.MapGet("/{id:int}", async (int id, AppDbContext db) =>
    await db.Vehicles.FindAsync(id) is { } v ? Results.Ok(v) : Results.NotFound());

vehicles.MapPost("/", async (VehicleInput input, AppDbContext db) =>
{
    if (Validate(input) is { } problem) return problem;

    var vehicle = new Vehicle
    {
        Year = input.Year,
        Make = input.Make.Trim(),
        Model = input.Model.Trim(),
        Vin = string.IsNullOrWhiteSpace(input.Vin) ? null : input.Vin.Trim().ToUpperInvariant()
    };
    db.Vehicles.Add(vehicle);
    await db.SaveChangesAsync();
    return Results.Created($"/api/vehicles/{vehicle.Id}", vehicle);
});

vehicles.MapPut("/{id:int}", async (int id, VehicleInput input, AppDbContext db) =>
{
    if (Validate(input) is { } problem) return problem;

    var vehicle = await db.Vehicles.FindAsync(id);
    if (vehicle is null) return Results.NotFound();

    vehicle.Year = input.Year;
    vehicle.Make = input.Make.Trim();
    vehicle.Model = input.Model.Trim();
    vehicle.Vin = string.IsNullOrWhiteSpace(input.Vin) ? null : input.Vin.Trim().ToUpperInvariant();
    await db.SaveChangesAsync();
    return Results.NoContent();
});

vehicles.MapDelete("/{id:int}", async (int id, AppDbContext db) =>
{
    var vehicle = await db.Vehicles.FindAsync(id);
    if (vehicle is null) return Results.NotFound();

    db.Vehicles.Remove(vehicle);
    await db.SaveChangesAsync();
    return Results.NoContent();
});

app.Run();

// Simple input validation shared by POST and PUT.
static IResult? Validate(VehicleInput input)
{
    var errors = new Dictionary<string, string[]>();
    var maxYear = DateTime.UtcNow.Year + 1;

    if (input.Year < 1900 || input.Year > maxYear)
        errors["year"] = [$"Year must be between 1900 and {maxYear}."];
    if (string.IsNullOrWhiteSpace(input.Make) || input.Make.Length > 50)
        errors["make"] = ["Make is required (max 50 characters)."];
    if (string.IsNullOrWhiteSpace(input.Model) || input.Model.Length > 50)
        errors["model"] = ["Model is required (max 50 characters)."];
    if (!string.IsNullOrWhiteSpace(input.Vin) && input.Vin.Trim().Length != 17)
        errors["vin"] = ["VIN must be exactly 17 characters."];

    return errors.Count > 0 ? Results.ValidationProblem(errors) : null;
}

// Exposes Program to the integration test project (WebApplicationFactory<Program>).
public partial class Program { }
