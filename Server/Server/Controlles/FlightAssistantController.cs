using System.Text.RegularExpressions;
using Core.Enums;
using GateGuide.Assistant;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Server.Controlles;

[ApiController]
[EnableRateLimiting(AssistantRegistration.RatePolicy)]
[Route("api/assistant")]
public sealed partial class FlightAssistantController(FlightEvidenceStore evidence, FlightAssistant assistant,
    IWebHostEnvironment environment) : ControllerBase
{
    [HttpGet("flights")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<ActionResult<IReadOnlyList<FlightMatch>>> Find(
        [FromQuery] string? number, [FromQuery] string? airport, [FromQuery] string? stage,
        [FromQuery] DateOnly date, CancellationToken ct)
    {
        var prefix = number?.Trim().Replace(" ", "").ToUpperInvariant() ?? "";
        var code = airport?.Trim().ToUpperInvariant() switch
        {
            "BTS" => AirportCode.BTS,
            "KSC" => AirportCode.KSC,
            _ => (AirportCode?)null
        };
        var journeyStage = stage?.Trim().ToUpperInvariant() switch
        {
            "DEPARTURE" => PassengerStage.Departure,
            "ARRIVAL" => PassengerStage.Arrival,
            _ => (PassengerStage?)null
        };
        if (code is null || journeyStage is null || date == default || !FlightPrefix().IsMatch(prefix))
            return BadRequest(new { error = "Provide BTS or KSC, Departure or Arrival, a date and 4–12 flight-number characters." });

        return Ok(await evidence.FindAsync(prefix, code.Value, journeyStage.Value, date, ct));
    }

    /// <summary>
    /// Waiting places and steps for a delayed, rescheduled or cancelled departure. Backs the demo status switch:
    /// the client renders this block FIRST, above flight cards. kind: delayed | rescheduled | cancelled (optional).
    /// </summary>
    [HttpGet("delay-plan")]
    public ActionResult<DelayPlan> GetDelayPlan([FromQuery] string? airport, [FromQuery] string? kind)
    {
        var code = airport?.Trim().ToUpperInvariant() switch
        {
            "BTS" => AirportCode.BTS,
            "KSC" => AirportCode.KSC,
            _ => (AirportCode?)null
        };
        if (code is null)
            return BadRequest(new { error = "Provide airport BTS or KSC." });

        Response.Headers.CacheControl = "no-store";
        return Ok(FlightAssistant.GetDelayPlan(code.Value, kind?.Trim().ToLowerInvariant()));
    }

    /// <summary>Route + three stays + bus/taxi per stay. trigger: next_day | arrival. Nothing is booked here.</summary>
    [HttpGet("stay-plan")]
    public ActionResult<StayPlan> GetStayPlan([FromQuery] string? airport, [FromQuery] string? trigger)
    {
        var code = airport?.Trim().ToUpperInvariant() switch
        {
            "BTS" => AirportCode.BTS,
            "KSC" => AirportCode.KSC,
            _ => (AirportCode?)null
        };
        if (code is null)
            return BadRequest(new { error = "Provide airport BTS or KSC." });

        Response.Headers.CacheControl = "no-store";
        return Ok(FlightAssistant.GetStayPlan(code.Value, trigger?.Trim().ToLowerInvariant()));
    }

    /// <summary>Development only: checks the AI gateway (key present, models available, test call). Never returns the key.</summary>
    [HttpGet("health")]
    public async Task<IActionResult> Health(CancellationToken ct)
    {
        if (!environment.IsDevelopment())
            return NotFound();

        Response.Headers.CacheControl = "no-store";
        return Ok(await assistant.DiagnoseAsync(ct));
    }

    [HttpPost("ask")]
    [RequestSizeLimit(8192)]
    public async Task<ActionResult<AssistantAnswer>> Ask(AssistantQuestion question, CancellationToken ct)
    {
        Response.Headers.CacheControl = "no-store";
        if (question.History?.Any(message => string.IsNullOrWhiteSpace(message) || message.Length > 1000) == true)
            return BadRequest(new { error = "History entries must contain between 1 and 1000 characters." });

        var answer = await assistant.AskAsync(question, ct);
        if (answer.State == "assistantUnavailable")
            return StatusCode(StatusCodes.Status503ServiceUnavailable, answer);

        return Ok(answer);
    }

    [GeneratedRegex(@"\A[A-Z0-9]{2,3}[0-9][A-Z0-9]{1,9}\z", RegexOptions.CultureInvariant)]
    private static partial Regex FlightPrefix();
}
