
using Application.Airport;
using Core.DTO;
using Core.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Server.Controlles;

[ApiController]
[Route("api/airport")]
public sealed class AirportController : ControllerBase
{
    private readonly IAirportService _airportService;
    private readonly ILogger<AirportController> _logger;

    public AirportController(IAirportService airportService, ILogger<AirportController> logger)
    {
        _airportService = airportService;
        _logger = logger;
    }

    [HttpGet("flights")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<ActionResult<IReadOnlyList<FlightDto>>> GetFlights([FromQuery] FlightSearchFilterDto filter, CancellationToken ct)
    {
        try
        {
            if (filter == null) return BadRequest(new { error = "Invalid filters" });
            if (string.IsNullOrWhiteSpace(filter.Airport)) return BadRequest(new { error = "Airport is required" });
            if (filter.Page < 1 || filter.PageSize < 1 || filter.PageSize > 100) return BadRequest(new { error = "Invalid pagination" });

            _logger.LogInformation("Searching flights. Airport={Airport}, Search={Search}, Stage={Stage}", filter.Airport, filter.Search, filter.Stage);

            var res = await _airportService.SearchFlightsAsync(filter, ct);

            _logger.LogInformation("Found {Count} flights", res.Count);

            return Ok(res);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            _logger.LogInformation("SearchFlights request canceled");
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while searching flights");
            throw;
        }
    }


    [HttpGet("flights/{id:long}")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<ActionResult<FlightDto>> GetFlight([FromRoute] long id, CancellationToken ct)
    {
        try
        {
            if (id <= 0) return BadRequest(new { error = "Invalid flight ID" });

            _logger.LogInformation("Getting flight with ID {FlightId}", id);

            var res = await _airportService.GetFlightAsync(id, ct);

            if (res == null)
            {
                _logger.LogWarning("Flight {FlightId} not found", id);
                return NotFound(new { error = "Flight not found" });
            }

            return Ok(res);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            _logger.LogInformation("GetFlight request canceled. FlightId={FlightId}", id);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while getting flight {FlightId}", id);
            throw;
        }
    }

    [HttpGet("airports")]
    public async Task<ActionResult<IReadOnlyList<AirportDto>>> GetAirports(CancellationToken ct)
    {
        try
        {
            _logger.LogInformation("Getting all airports");

            var res = await _airportService.GetAirportsAsync(ct);

            _logger.LogInformation("Retrieved {Count} airports", res.Count);

            return Ok(res);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            _logger.LogInformation("GetAirports request canceled");
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while getting airports");
            throw;
        }
    }

    [HttpGet("airlines")]
    public async Task<ActionResult<IReadOnlyList<AirlineDto>>> GetAirlines(CancellationToken ct)
    {
        try
        {
            _logger.LogInformation("Getting all airlines");

            var res = await _airportService.GetAirlinesAsync(ct);

            _logger.LogInformation("Retrieved {Count} airlines", res.Count);

            return Ok(res);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            _logger.LogInformation("GetAirlines request canceled");
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while getting airlines");
            throw;
        }
    }

    [HttpGet("aircraft")]
    public async Task<ActionResult<IReadOnlyList<AircraftDto>>> GetAircraft(CancellationToken ct)
    {
        try
        {
            _logger.LogInformation("Getting all aircraft");

            var res = await _airportService.GetAircraftAsync(ct);

            _logger.LogInformation("Retrieved {Count} aircraft", res.Count);

            return Ok(res);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            _logger.LogInformation("GetAircraft request canceled");
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while getting aircraft");
            throw;
        }
    }

    [HttpGet("facts")]
    public async Task<ActionResult<IReadOnlyList<AirportFactDto>>> GetFacts([FromQuery] string airport = "BTS", CancellationToken ct = default)
    {
        try
        {
            if (!TryNormalizeAirport(airport, out var code)) return BadRequest(new { error = "Invalid airport code" });

            _logger.LogInformation("Getting facts for airport {Airport}", code);

            var res = await _airportService.GetFactsAsync(code, ct);

            _logger.LogInformation("Retrieved {Count} facts for airport {Airport}", res.Count, code);

            return Ok(res);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            _logger.LogInformation("GetFacts request canceled");
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while getting facts for airport {Airport}", airport);
            throw;
        }
    }

    private static bool TryNormalizeAirport(string? input, out string code)
    {
        code = input?.Trim().ToUpperInvariant() ?? string.Empty;
        return code.Length == 3 && code.All(c => c is >= 'A' and <= 'Z');
    }
}
