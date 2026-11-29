using System.Text.Json;
using Core.Entities;
using Core.Enums;
using Microsoft.EntityFrameworkCore;

namespace GateGuide.Assistant;

public sealed class FlightEvidenceStore(DbContext db)
{
    private static readonly SourceCard PassengerRights = new(
        "EUR-Lex", "Regulation (EC) No 261/2004",
        "https://eur-lex.europa.eu/eli/reg/2004/261/oj/eng", "Articles 3 and 5–9", "reference");

    public Task<List<FlightMatch>> FindAsync(string prefix, AirportCode airport, PassengerStage stage,
        DateOnly date, CancellationToken ct)
    {
        // Keep flight matching case-insensitive without depending on Npgsql's ILike
        // extension in this project. PostgreSQL/EF Core translates these string operations.
        var normalizedPrefix = prefix.Replace(" ", "").ToUpperInvariant();
        return db.Set<FlightDB>().AsNoTracking()
            .Where(f => f.AirportCode == airport && f.Stage == stage && f.ServiceDateLocal == date &&
                        f.FlightNumber.Replace(" ", "").ToUpper().StartsWith(normalizedPrefix))
            .OrderByDescending(f => f.FlightNumber.Replace(" ", "").ToUpper() == normalizedPrefix)
            .ThenBy(f => f.ScheduledAtUtc).ThenBy(f => f.Id)
            .Take(5)
            .Select(f => new FlightMatch(f.Id, f.FlightNumber, airport.ToString(), stage.ToString(),
                f.OtherAirportIataCode, f.ServiceDateLocal, f.ScheduledAtUtc))
            .ToListAsync(ct);
    }

    internal Task<List<FlightMatch>> FindExactAsync(string number, AirportCode? airport,
        PassengerStage? stage, DateOnly from, DateOnly to, CancellationToken ct)
    {
        var normalizedNumber = number.Replace(" ", "").ToUpperInvariant();
        return db.Set<FlightDB>().AsNoTracking()
            .Where(f => f.FlightNumber.Replace(" ", "").ToUpper() == normalizedNumber &&
                        f.ServiceDateLocal >= from && f.ServiceDateLocal <= to &&
                        (f.AirportCode == AirportCode.BTS || f.AirportCode == AirportCode.KSC) &&
                        (!airport.HasValue || f.AirportCode == airport) &&
                        (!stage.HasValue || f.Stage == stage))
            .OrderBy(f => f.ScheduledAtUtc).ThenBy(f => f.Id)
            .Take(5)
            .Select(f => new FlightMatch(f.Id, f.FlightNumber, f.AirportCode.ToString(), f.Stage.ToString(),
                f.OtherAirportIataCode, f.ServiceDateLocal, f.ScheduledAtUtc))
            .ToListAsync(ct);
    }

    internal async Task<EvidenceContext?> LoadAsync(long flightId, CancellationToken ct)
    {
        var flight = await db.Set<FlightDB>().AsNoTracking()
            .SingleOrDefaultAsync(f => f.Id == flightId && (f.AirportCode == AirportCode.BTS ||
                                                         f.AirportCode == AirportCode.KSC), ct);
        if (flight is null)
            return null;

        var now = DateTimeOffset.UtcNow;
        var localToday = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeBySystemTimeZoneId(now, "Europe/Bratislava").Date);
        var observations = await db.Set<FlightObservationDB>().AsNoTracking()
            .Where(o => o.FlightId == flight.Id)
            .GroupBy(o => o.SourceKey)
            .Select(g => g.OrderByDescending(o => o.RetrievedAtUtc).ThenByDescending(o => o.Id).First())
            .ToListAsync(ct);
        var recent = observations.OrderByDescending(o => o.RetrievedAtUtc).ThenByDescending(o => o.Id).Take(4).ToArray();
        var facts = await db.Set<AirportFactDB>().AsNoTracking()
            .Where(f => f.AirportCode == flight.AirportCode && f.Stage == flight.Stage &&
                        !f.Key.Contains("weather") && !f.Key.Contains("disruption") &&
                        !f.Key.Contains("contact") && !f.Key.Contains("pets"))
            .OrderBy(f => f.Key).ThenBy(f => f.SourceKey).Take(24).ToListAsync(ct);
        var fresh = recent.Where(o => o.RefreshAfterUtc > now).ToArray();
        // KSC calendar schedule is not a live status source; prefer actual observations.
        var liveFresh = fresh.Where(o => o.SourceKey != "airportkosice.schedule").ToArray();
        var latest = liveFresh.FirstOrDefault() ?? fresh.FirstOrDefault() ?? recent.FirstOrDefault();
        var aircraftId = latest?.AircraftId;
        var aircraft = aircraftId is null ? null : await db.Set<AircraftDB>().AsNoTracking()
            .SingleOrDefaultAsync(a => a.Id == aircraftId, ct);
        var factDocuments = facts.Where(f => f.ValueJson.Length <= 6000)
            .Select(f => (Fact: f, Value: JsonSerializer.Deserialize<JsonElement>(f.ValueJson))).ToArray();
        var sourceKeys = factDocuments.Select(f => f.Fact.SourceKey)
            .Concat(factDocuments.SelectMany(f => Claims(f.Value).Select(claim => Read(claim, "sourceKey"))))
            .Concat(recent.Select(o => o.SourceKey)).Append(flight.ScheduleSourceKey).Append(aircraft?.SourceKey)
            .Where(k => k is not null).Distinct().ToArray();
        var sources = await db.Set<DataSourceDB>().AsNoTracking().Where(s => sourceKeys.Contains(s.Key))
            .ToDictionaryAsync(s => s.Key, ct);

        SourceCard? Source(string? key, string freshness, DateTimeOffset? retrieved = null,
            DateTimeOffset? refresh = null, DateOnly? checkedOn = null, DateOnly? review = null)
        {
            if (key is null || !sources.TryGetValue(key, out var src) ||
                !Uri.TryCreate(src.Url, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps ||
                !string.IsNullOrEmpty(uri.UserInfo))
                return null;

            return new(src.Publisher, src.Title, uri.AbsoluteUri, src.Section, freshness, retrieved, refresh,
                checkedOn, review);
        }

        var cards = new List<EvidenceCard>();
        void Add(string topic, string value, params SourceCard?[] citations)
        {
            var valid = citations.OfType<SourceCard>().Distinct().ToArray();
            if (valid.Length > 0)
                cards.Add(new($"e{cards.Count + 1}", topic, value, valid));
        }

        var from = flight.Stage == PassengerStage.Departure ? flight.AirportCode.ToString() : flight.OtherAirportIataCode;
        var to = flight.Stage == PassengerStage.Departure ? flight.OtherAirportIataCode : flight.AirportCode.ToString();
        Add("schedule", $"{flight.FlightNumber} · {from} → {to} · {flight.OperatingCarrier} · {flight.ScheduledAtUtc:yyyy-MM-dd HH:mm} UTC",
            Source(flight.ScheduleSourceKey, "scheduled", flight.ScheduleCheckedAtUtc));

        var statuses = liveFresh.Where(o => o.Status != FlightStatus.Unknown).ToArray();
        var statusConflict = statuses.Select(o => o.Status).Distinct().Count() > 1;
        SourceCard? ObservationSource(FlightObservationDB o, string? label = null) =>
            Source(o.SourceKey, label ?? (o.SourceKey == "airportkosice.schedule" ? "scheduled" :
                o.RefreshAfterUtc > now ? "current" : "stale"), o.RetrievedAtUtc,
                o.RefreshAfterUtc);

        if (statusConflict)
            foreach (var o in statuses)
                Add("status", o.Status.ToString(), ObservationSource(o, "conflicting"));
        else if (latest is not null && latest.Status != FlightStatus.Unknown)
            Add("status", latest.Status.ToString(), ObservationSource(latest));

        if (latest?.Status != FlightStatus.Cancelled && !statusConflict && latest is not null)
        {
            var gates = fresh.Where(o => !string.IsNullOrWhiteSpace(o.Gate)).ToArray();
            if (flight.Stage == PassengerStage.Departure && gates.Select(o => o.Gate).Distinct().Count() > 1)
                foreach (var o in gates)
                    Add("gate", o.Gate!, ObservationSource(o, "conflicting"));
            else if (flight.Stage == PassengerStage.Departure && latest.Gate is { Length: > 0 } gate)
                Add("gate", gate, ObservationSource(latest));
            if (latest.EstimatedAtUtc is { } estimated)
                Add("estimatedTime", $"{estimated:yyyy-MM-dd HH:mm} UTC", ObservationSource(latest));
            if (latest.ActualAtUtc is { } actual)
                Add("actualTime", $"{actual:yyyy-MM-dd HH:mm} UTC", ObservationSource(latest));
        }

        if (latest is not null && latest.Status != FlightStatus.Cancelled && !statusConflict)
        {
            if (latest.ReportedAircraftTypeCode is { Length: > 0 } type)
                Add("aircraftType", type, ObservationSource(latest));
            if (aircraft is not null && ObservationSource(latest) is { } assignment &&
                Source(aircraft.SourceKey, "reference", aircraft.CheckedAtUtc) is { } registry)
                Add("aircraft", string.Join(" · ", new[] { aircraft.Registration, aircraft.Manufacturer, aircraft.Model }
                    .Where(s => !string.IsNullOrWhiteSpace(s))), assignment, registry);
        }

        foreach (var (fact, value) in factDocuments)
        {
            var parts = fact.Key.Split('.');
            if (parts.Length < 2 || parts[1] is not
                ("hours" or "arrive" or "security" or "parking" or "transit" or "transport" or "tickets" or "terminal" or "service"))
                continue;

            var flag = Read(value, "status") switch
            {
                "conflicting" => "conflicting",
                "needs_verification" => "needs_verification",
                _ => fact.ReviewAfter < localToday ? "stale" : "reference"
            };
            var checkedSource = Source(fact.SourceKey, flag, checkedOn: fact.CheckedOn, review: fact.ReviewAfter);
            if (Read(value, "text") is { Length: > 0 } content)
                Add(fact.Key, content, checkedSource);
            else if (Read(value, "available") == "false" && parts[1] == "service")
                Add(fact.Key, $"{parts[^1].Replace('_', ' ')}: listed as unavailable", checkedSource);

            foreach (var claim in Claims(value).Take(4))
                if (Read(claim, "text") is { Length: > 0 } claimText)
                    Add(fact.Key, claimText, Source(Read(claim, "sourceKey"), "conflicting"));

            if (Read(value, "advice") is { Length: > 0 } advice)
                Add(fact.Key, advice, checkedSource);
        }

        if (flight.Stage == PassengerStage.Departure && !statusConflict &&
            latest is { Status: FlightStatus.Cancelled or FlightStatus.Delayed } && latest.RefreshAfterUtc > now)
        {
            var cancelled = latest.Status == FlightStatus.Cancelled;
            Add("disruption", cancelled
                ? "1. Contact the operating airline to confirm the cancellation and ask for the written notice on your rights. 2. If EU261 applies, ask about reimbursement or rerouting. 3. Ask about meals, refreshments and, if an overnight wait is required, accommodation and transport. 4. Keep receipts and check compensation eligibility separately."
                : "1. Confirm the updated departure time with the operating airline. 2. Ask what assistance is available under EU261 for this route and delay. 3. If the departure delay reaches five hours, ask whether reimbursement applies. 4. Keep receipts and check compensation eligibility separately.",
                PassengerRights);
        }

        var disruption = DisruptionDetector.Detect(flight, latest, statuses, statusConflict, now);
        DateTimeOffset? landing = flight.Stage == PassengerStage.Arrival && latest is not null
            ? latest.ActualAtUtc ?? latest.EstimatedAtUtc
            : null;
        var etaSource = landing is not null && ObservationSource(latest!) is { } etaCard
            ? $"{etaCard.Publisher} ({etaCard.Freshness})"
            : null;
        return new(flight.FlightNumber, cards, disruption, landing, etaSource);
    }

    private static IEnumerable<JsonElement> Claims(JsonElement value) =>
        value.ValueKind == JsonValueKind.Object && value.TryGetProperty("claims", out var list) &&
        list.ValueKind == JsonValueKind.Array ? list.EnumerateArray() : [];

    private static string? Read(JsonElement value, string name) =>
        value.ValueKind == JsonValueKind.Object && value.TryGetProperty(name, out var field)
            ? field.ValueKind switch
            {
                JsonValueKind.String => field.GetString(),
                JsonValueKind.False => "false",
                _ => null
            }
            : null;
}
