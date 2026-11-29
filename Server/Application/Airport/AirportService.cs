
using Core.DTO;
using Core.Entities;
using Core.Enums;
using Core.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Application.Airport;

public sealed class AirportService : IAirportService
{
    private readonly DbContext _db;

    public AirportService(DbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<FlightDto>> SearchFlightsAsync(FlightSearchFilterDto filter, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(filter);

        if (filter.Page < 1 || filter.PageSize is < 1 or > 100) throw new ArgumentException("Invalid pagination parameters.");
        if (string.IsNullOrWhiteSpace(filter.Airport)) throw new ArgumentException("Airport code is required.");

        if (!Enum.TryParse<AirportCode>(filter.Airport.Trim(), true, out var airportCode) ||
            !Enum.IsDefined(airportCode))
            throw new ArgumentException("Airport must be BTS or KSC.");

        var query = _db.Set<FlightDB>().AsNoTracking().Where(x => x.AirportCode == airportCode);

        if (!string.IsNullOrWhiteSpace(filter.Stage))
        {
            if (!Enum.TryParse<PassengerStage>(filter.Stage.Trim(), true, out var stage) ||
                !Enum.IsDefined(stage))
                throw new ArgumentException("Invalid arrival/departure stage.");
            query = query.Where(x => x.Stage == stage);
        }

        if (filter.Date.HasValue) query = query.Where(x => x.ServiceDateLocal == filter.Date.Value);

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var search = $"%{filter.Search.Trim()}%";
            var normalized = $"%{filter.Search.Trim().Replace(" ", "").ToUpperInvariant()}%";

            query = query.Where(x => EF.Functions.ILike(x.FlightNumber, search) ||
                                     EF.Functions.ILike(x.FlightNumber.Replace(" ", ""), normalized) ||
                                     EF.Functions.ILike(x.OperatingCarrier ?? "", search) ||
                                     EF.Functions.ILike(x.OtherAirportIataCode ?? "", search));
        }

        if (!string.IsNullOrWhiteSpace(filter.Airline))
        {
            var airline = $"%{filter.Airline.Trim()}%";
            query = query.Where(x => EF.Functions.ILike(x.OperatingCarrier ?? "", airline));
        }

        if (!string.IsNullOrWhiteSpace(filter.Destination))
        {
            var destination = filter.Destination.Trim();
            query = query.Where(x => x.OtherAirportIataCode != null && EF.Functions.ILike(x.OtherAirportIataCode, destination));
        }

        var flights = await query.OrderBy(x => x.ScheduledAtUtc).ToListAsync(ct);

        var mapped = await MapFlightsAsync(flights, ct);

        IEnumerable<FlightDto> result = mapped;

        if (!string.IsNullOrWhiteSpace(filter.Status)) result = result.Where(x => string.Equals(x.Status, filter.Status.Trim(), StringComparison.OrdinalIgnoreCase));

        return result.Skip((filter.Page - 1) * filter.PageSize).Take(filter.PageSize).ToList();
    }

    public async Task<IReadOnlyList<FlightDto>> GetFlightsAsync(string airportCode, CancellationToken ct)
    {
        if (!Enum.TryParse<AirportCode>(airportCode.Trim(), true, out var airport) || !Enum.IsDefined(airport))
            throw new ArgumentException("Airport must be BTS or KSC.");

        // Filter in SQL before limiting. Otherwise 1000 newer BTS flights could
        // hide all KSC flights and the API would incorrectly appear empty.
        var flights = await _db.Set<FlightDB>().AsNoTracking()
            .Where(x => x.AirportCode == airport)
            .OrderByDescending(x => x.ScheduledAtUtc)
            .Take(100).ToListAsync(ct);

        return await MapFlightsAsync(flights, ct);
    }

    public async Task<FlightDto?> GetFlightAsync(long id, CancellationToken ct)
    {
        var flight = await _db.Set<FlightDB>().AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);

        if (flight == null) return null;

        var results = await MapFlightsAsync([flight], ct);

        return results.FirstOrDefault();
    }

    private async Task<IReadOnlyList<FlightDto>> MapFlightsAsync(List<FlightDB> flights, CancellationToken ct)
    {
        if (flights.Count == 0) return [];

        var ids = flights.Select(x => x.Id).ToArray();

        var observations = await _db.Set<FlightObservationDB>().AsNoTracking().Where(x => ids.Contains(x.FlightId)).ToListAsync(ct);

        var latest = observations.GroupBy(x => x.FlightId).ToDictionary(x => x.Key, x => x.OrderByDescending(o => o.SourceKey == "airportkosice.schedule" ? 0 : 1)
            .ThenByDescending(o => o.RetrievedAtUtc).First());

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

    public async Task<IReadOnlyList<AirportDto>> GetAirportsAsync(CancellationToken ct)
    {
        var rows = await _db.Set<AirportDB>().AsNoTracking().ToListAsync(ct);

        return rows.Select(x => new AirportDto(x.Code.ToString(), x.Name, x.City, x.TimeZoneId)).ToList();
    }

    public async Task<IReadOnlyList<AirlineDto>> GetAirlinesAsync(CancellationToken ct)
    {
        var rows = await _db.Set<AirlineDB>().AsNoTracking().OrderBy(x => x.Name).Take(500).ToListAsync(ct);

        return rows.Select(x => new AirlineDto(x.Id, x.Name, x.IataCode, x.IcaoCode)).ToList();
    }

    public async Task<IReadOnlyList<AircraftDto>> GetAircraftAsync(CancellationToken ct)
    {
        var rows = await _db.Set<AircraftDB>().AsNoTracking().OrderByDescending(x => x.Id).Take(100).ToListAsync(ct);

        return rows.Select(x => new AircraftDto(x.Id, x.Registration, x.Manufacturer, x.Model)).ToList();
    }

    public async Task<IReadOnlyList<AirportFactDto>> GetFactsAsync(string airportCode, CancellationToken ct)
    {
        var rows = await _db.Set<AirportFactDB>().AsNoTracking().ToListAsync(ct);

        return rows.Where(x => string.Equals(x.AirportCode.ToString(), airportCode, StringComparison.OrdinalIgnoreCase))
                   .Select(x => new AirportFactDto(x.Key, x.AirportCode.ToString(), x.Stage.ToString(), x.ValueJson))
                   .ToList();
    }
    
}
