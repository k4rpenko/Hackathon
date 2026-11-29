using System.ComponentModel.DataAnnotations;

namespace GateGuide.Assistant;

public sealed class AssistantQuestion
{
    [Required, StringLength(2000)]
    public string Question { get; init; } = "";

    [MaxLength(6)]
    public string[]? History { get; init; }
}

public sealed record FlightMatch(long Id, string Number, string Airport, string Stage,
    string OtherAirport, DateOnly Date, DateTimeOffset ScheduledAtUtc);

public sealed record SourceCard(string Publisher, string Title, string Url, string Section,
    string Freshness, DateTimeOffset? RetrievedAtUtc = null, DateTimeOffset? RefreshAfterUtc = null,
    DateOnly? CheckedOn = null, DateOnly? ReviewAfter = null);

public sealed record EvidenceCard(string Id, string Topic, string Text, IReadOnlyList<SourceCard> Sources);

/// <summary>
/// Delay / reschedule / cancellation detected from flight observations.
/// Kind: delayed | rescheduled | next_day | cancelled | possible. next_day = new time falls on the next local day. Confirmed is false when the data is stale or conflicting.
/// </summary>
public sealed record DisruptionInfo(string Kind, bool Confirmed, int? DelayMinutes);

/// <summary>
/// Render order for the client: Delay (waiting places) FIRST, then Stay (route + stays), then Cards, then Arrival.
/// </summary>
public sealed record AssistantAnswer(string State, string? FlightNumber, IReadOnlyList<EvidenceCard> Cards,
    string? Message = null, IReadOnlyList<FlightMatch>? Matches = null, ArrivalPlan? Arrival = null,
    DelayPlan? Delay = null, StayPlan? Stay = null);

internal sealed record EvidenceContext(string FlightNumber, IReadOnlyList<EvidenceCard> Cards,
    DisruptionInfo? Disruption = null, DateTimeOffset? LandingEtaUtc = null, string? EtaSource = null);

internal sealed class AssistantOptions
{
    public string ApiKey { get; init; } = "";
    public string BaseUrl { get; init; } = "https://api.telit-hackathon2026.com/v1";
    public string Model { get; init; } = "gpt-4.1-mini";

    /// <summary>Comma-separated model ids tried in order when <see cref="Model"/> is rejected by the gateway.</summary>
    public string FallbackModels { get; init; } = "";
}
