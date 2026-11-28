namespace Core.DTO;

public sealed record FlightDto(
    long Id,
    string FlightNumber,
    string AirportCode,
    string Stage,
    string? Airline,
    string? OtherAirportIataCode,
    string? ScheduledAtUtc,
    string? Status,
    string? Gate
);

public sealed record AirportDto(
    string Code,
    string? Name,
    string? City,
    string? TimeZoneId
);

public sealed record AirlineDto(
    long Id,
    string? Name,
    string? IataCode,
    string? IcaoCode
);

public sealed record AircraftDto(
    long Id,
    string? Registration,
    string? Manufacturer,
    string? Model
);

public sealed record AirportFactDto(
    string Key,
    string AirportCode,
    string Stage,
    string ValueJson
);

