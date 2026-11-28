using System.Text.RegularExpressions;
using Core.Enums;
using ParsData.Infrastructure;

namespace ParsData.Boards;

/// <summary>Один рядок табло рейсів з будь-якого джерела (уніфікований вигляд).</summary>
public sealed record BoardRow(
    AirportCode Airport,
    PassengerStage Stage,
    string FlightNumber,
    string Carrier,
    string? OtherIata,
    string? OtherName,
    DateOnly ServiceDateLocal,
    DateTimeOffset ScheduledUtc,
    FlightStatus Status,
    string? RawStatus,
    string? Gate,
    DateTimeOffset? EstimatedUtc,
    DateTimeOffset? ActualUtc,
    string SourceKey);

public static partial class StatusMapper
{
    public static (FlightStatus Status, DateTimeOffset? Estimated, DateTimeOffset? Actual) Apply(
        string? raw, DateTimeOffset scheduledUtc, TimeOnly? expectedTime)
    {
        var s = (raw ?? "").Trim().ToLowerInvariant();
        TimeOnly? t = null;
        var m = HHmm().Match(s);
        if (m.Success && TimeOnly.TryParse(m.Value, out var parsed)) t = parsed;

        FlightStatus status;
        var isActual = false;

        if (s.Length == 0 || s.Contains("scheduled") || s.Contains("on time") || s.Contains("check-in") || s.Contains("check in"))
            status = FlightStatus.Scheduled;
        else if (s.Contains("cancel")) status = FlightStatus.Cancelled;
        else if (s.Contains("divert")) status = FlightStatus.Diverted;
        else if (s.StartsWith("dep") || s.Contains("took off") || s.Contains("airborne") || s.Contains("en-route") || s.Contains("en route"))
        { status = FlightStatus.Departed; isActual = true; }
        else if (s.StartsWith("land") || s.StartsWith("arr"))
        { status = FlightStatus.Landed; isActual = true; }
        else if (s.Contains("board") || s.Contains("gate") || s.Contains("final call"))
            status = FlightStatus.Boarding;
        else if (s.Contains("delay")) status = FlightStatus.Delayed;
        else if (s.Contains("estimat") || s.Contains("expect")) status = FlightStatus.Scheduled;
        else status = FlightStatus.Unknown;

        DateTimeOffset? est = null, act = null;
        if (t is { } tt)
        {
            var dt = Tz.NearUtc(scheduledUtc, tt);
            if (isActual) act = dt; else est = dt;
        }
        if (est is null && expectedTime is { } e) est = Tz.NearUtc(scheduledUtc, e);

        // Евристика "затримано": очікуваний час >= +15 хв від планового
        if (status == FlightStatus.Scheduled && est is { } x && x - scheduledUtc >= TimeSpan.FromMinutes(15))
            status = FlightStatus.Delayed;

        return (status, est, act);
    }

    [GeneratedRegex(@"\b([01]?\d|2[0-3]):[0-5]\d\b")]
    private static partial Regex HHmm();
}
