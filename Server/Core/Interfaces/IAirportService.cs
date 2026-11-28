using Core.DTO;

namespace Core.Interfaces;


public interface IAirportService
{
    
    Task<IReadOnlyList<FlightDto>> SearchFlightsAsync(FlightSearchFilterDto filter, CancellationToken ct);
    
    Task<IReadOnlyList<FlightDto>> GetFlightsAsync(string airportCode, CancellationToken ct);

    Task<FlightDto?> GetFlightAsync(long id, CancellationToken ct);

    Task<IReadOnlyList<AirportDto>> GetAirportsAsync(CancellationToken ct);

    Task<IReadOnlyList<AirlineDto>> GetAirlinesAsync(CancellationToken ct);

    Task<IReadOnlyList<AircraftDto>> GetAircraftAsync(CancellationToken ct);

    Task<IReadOnlyList<AirportFactDto>> GetFactsAsync(string airportCode, CancellationToken ct);

}
