namespace CarDamageEstimator.Api.Models;

public class Vehicle
{
    public int Id { get; set; }
    public int Year { get; set; }
    public string Make { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public string? Vin { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>Request body for creating or updating a vehicle.</summary>
public record VehicleInput(int Year, string Make, string Model, string? Vin);
