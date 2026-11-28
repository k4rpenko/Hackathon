using Core.DTO;
using Core.Entities;
using Core.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Application.Airport;


public sealed class AirportService(DbContext db) : IAirportService
{
    public async Task<IReadOnlyList<FlightDto>> GetFlightsAsync(
        string airportCode, CancellationToken ct)
    {
        var flights = await db.Set<FlightDB>()
            .AsNoTracking()
            .OrderByDescending(x => x.Id)
            .Take(1000)
            .ToListAsync(ct);

        var selected = flights
            .Where(x => string.Equals(
                x.AirportCode.ToString(),
                airportCode,
                StringComparison.OrdinalIgnoreCase))
            .Take(100)
            .ToList();

        return await MapFlightsAsync(selected, ct);
    }

    public async Task<FlightDto?> GetFlightAsync(
        long id, CancellationToken ct)
    {
        var flight = await db.Set<FlightDB>()
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, ct);

        if (flight is null)
            return null;

        var results = await MapFlightsAsync([flight], ct);
        return results.FirstOrDefault();
    }

    private async Task<IReadOnlyList<FlightDto>> MapFlightsAsync(
        List<FlightDB> flights,
        CancellationToken ct)
    {
        if (flights.Count == 0)
            return [];

        var ids = flights.Select(x => x.Id).ToArray();

        var observations = await db.Set<FlightObservationDB>()
            .AsNoTracking()
            .Where(x => ids.Contains(x.FlightId))
            .ToListAsync(ct);

        var latest = observations
            .GroupBy(x => x.FlightId)
            .ToDictionary(
                x => x.Key,
                x => x.OrderByDescending(o => o.RetrievedAtUtc)
                      .First());

        return flights.Select(f =>
        {
            latest.TryGetValue(f.Id, out var observation);

            return new FlightDto(
                f.Id,
                f.FlightNumber,
                f.AirportCode.ToString(),
                f.Stage.ToString(),
                f.OperatingCarrier,
                f.OtherAirportIataCode,
                f.ScheduledAtUtc.ToString("O"),
                observation?.Status.ToString(),
                observation?.Gate
            );
        }).ToList();
    }

    public async Task<IReadOnlyList<AirportDto>> GetAirportsAsync(
        CancellationToken ct)
    {
        var rows = await db.Set<AirportDB>()
            .AsNoTracking()
            .ToListAsync(ct);

        return rows.Select(x => new AirportDto(
            x.Code.ToString(),
            x.Name,
            x.City,
            x.TimeZoneId
        )).ToList();
    }

    public async Task<IReadOnlyList<AirlineDto>> GetAirlinesAsync(
        CancellationToken ct)
    {
        var rows = await db.Set<AirlineDB>()
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .Take(500)
            .ToListAsync(ct);

        return rows.Select(x => new AirlineDto(
            x.Id,
            x.Name,
            x.IataCode,
            x.IcaoCode
        )).ToList();
    }

    public async Task<IReadOnlyList<AircraftDto>> GetAircraftAsync(
        CancellationToken ct)
    {
        var rows = await db.Set<AircraftDB>()
            .AsNoTracking()
            .OrderByDescending(x => x.Id)
            .Take(100)
            .ToListAsync(ct);

        return rows.Select(x => new AircraftDto(
            x.Id,
            x.Registration,
            x.Manufacturer,
            x.Model
        )).ToList();
    }

    public async Task<IReadOnlyList<AirportFactDto>> GetFactsAsync(
        string airportCode, CancellationToken ct)
    {
        var rows = await db.Set<AirportFactDB>()
            .AsNoTracking()
            .ToListAsync(ct);

        return rows
            .Where(x => string.Equals(
                x.AirportCode.ToString(),
                airportCode,
                StringComparison.OrdinalIgnoreCase))
            .Select(x => new AirportFactDto(
                x.Key,
                x.AirportCode.ToString(),
                x.Stage.ToString(),
                x.ValueJson
            ))
            .ToList();
    }
}
