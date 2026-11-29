using System.Text.RegularExpressions;
using Core.Enums;

namespace GateGuide.Assistant;

/// <param name="Kind">lounge | waiting_area | refreshments | water</param>
/// <param name="OpenNow">Computed from published opening hours in airport local time; null when hours are unknown.</param>
/// <param name="Status">reference | needs_verification (shown as a yellow badge by the client)</param>
public sealed record WaitingOption(string Name, string Kind, string Location, string Access, string? Hours,
    bool? OpenNow, string? Note, string Status, IReadOnlyList<SourceCard> Sources);

public sealed record PlanStep(string Text, SourceCard Source);

/// <param name="Trigger">delayed | rescheduled | cancelled | possible | requested</param>
/// <param name="Confirmed">false when flight-status data is stale or conflicting, or when the passenger only asked.</param>
/// <param name="Caveat">Honest-uncertainty line the client shows next to the plan when Confirmed is false.</param>
public sealed record DelayPlan(string Airport, string Trigger, bool Confirmed, int? DelayMinutes, string? Caveat,
    IReadOnlyList<WaitingOption> Places, IReadOnlyList<PlanStep> Steps);

internal static partial class DelayGuide
{
    private static readonly TimeZoneInfo AirportZone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Bratislava");
    private static readonly DateOnly CheckedOn = new(2026, 11, 29);

    private const string BtsDelayPage = "https://www.bts.aero/en/information/practical-information/flight-delay/";
    private const string BtsNews = "https://www.bts.aero/en/airport/press/latest-news/bratislava-airport-introduces-new-passenger-services-ahead-of-the-summer-peak/";
    private const string BtsNonPublic = "https://bts.aero/en/services/food-shopping/non-public-area/";
    private const string KscLounge = "https://www.airportkosice.sk/en/passengers/business-lounge";
    private const string KscFaq = "https://www.airportkosice.sk/en/passengers/frequently-asked-questions";
    private const string KscRights = "https://www.airportkosice.sk/en/passengers/passenger-rights";
    private const string KscSleeping = "https://www.sleepinginairports.net/europe/kosice-airport.htm";
    private const string Eu261 = "https://eur-lex.europa.eu/eli/reg/2004/261/oj/eng";

    // Published opening hours of the Košice business lounge (airport website).
    private static readonly Dictionary<DayOfWeek, (TimeOnly Open, TimeOnly Close)> KscLoungeHours = new()
    {
        [DayOfWeek.Monday] = (new TimeOnly(3, 0), new TimeOnly(23, 0)),
        [DayOfWeek.Tuesday] = (new TimeOnly(3, 0), new TimeOnly(21, 0)),
        [DayOfWeek.Wednesday] = (new TimeOnly(3, 0), new TimeOnly(21, 0)),
        [DayOfWeek.Thursday] = (new TimeOnly(3, 0), new TimeOnly(23, 0)),
        [DayOfWeek.Friday] = (new TimeOnly(3, 0), new TimeOnly(23, 0)),
        [DayOfWeek.Saturday] = (new TimeOnly(3, 0), new TimeOnly(22, 0)),
        [DayOfWeek.Sunday] = (new TimeOnly(3, 0), new TimeOnly(18, 0)),
    };

    private const string KscLoungeHoursText =
        "Mon 03:00–23:00 · Tue 03:00–21:00 · Wed 03:00–21:00 · Thu 03:00–23:00 · Fri 03:00–23:00 · Sat 03:00–22:00 · Sun 03:00–18:00";

    internal static DelayPlan For(AirportCode airport, DisruptionInfo? disruption, DateTimeOffset nowUtc)
    {
        var local = TimeZoneInfo.ConvertTime(nowUtc, AirportZone);
        var trigger = disruption?.Kind ?? "requested";
        var confirmed = disruption?.Confirmed ?? false;
        var places = airport == AirportCode.BTS ? BratislavaPlaces() : KosicePlaces(local);
        var steps = airport == AirportCode.BTS ? BratislavaSteps() : KosiceSteps();

        if (trigger == "cancelled")
            steps.Insert(0, new("Contact the operating airline first for rerouting or a refund. If EU261 applies, it must also offer " +
                                "meals and refreshments, communication, and accommodation with transport if an overnight stay is needed.",
                Source("EUR-Lex", "Regulation (EC) No 261/2004", Eu261, "Articles 5, 8 and 9")));

        // Places that are open right now go first; places that are closed by their published hours go last.
        var ordered = places.OrderBy(place => place.OpenNow == false ? 1 : 0).ToArray();

        return new(airport.ToString(), trigger, confirmed, disruption?.DelayMinutes, Caveat(trigger, confirmed),
            ordered, steps);
    }

    private static string? Caveat(string trigger, bool confirmed) => (trigger, confirmed) switch
    {
        ("requested", _) =>
            "Shown because you asked. We have not confirmed a delay for a specific flight, so check your flight status.",
        (_, false) =>
            "Flight status data is stale or conflicting. Confirm the new time at the airline desk or the airport Information desk.",
        _ => null
    };

    internal static bool IsDelayRequest(string question) => DelayPattern().IsMatch(question);

    private static List<WaitingOption> BratislavaPlaces() =>
    [
        new("Visa Pearl Lounge", "lounge", "Departures area, after security",
            "Visa Infinite cardholders have complimentary annual visits. Other passengers can pay for access.",
            null, null,
            "The airport's services page still lists this space as Mastercard Caproni Lounge, while a July 2026 airport news item " +
            "names the Visa Pearl Lounge, operated by Menzies Aviation. Hours and price are not published in these sources, so " +
            "confirm the name, price and hours at the Information desk.",
            "needs_verification",
            [Source("Bratislava Airport", "New passenger services ahead of the summer peak", BtsNews, "Visa Pearl Lounge"),
             Source("Bratislava Airport", "Non-public area", BtsNonPublic, "Mastercard Caproni Lounge", "conflicting")]),
        new("Apron Bar and FLIGHT BAR", "refreshments", "Departures hall, non-public area (after security)",
            "Paid. Accepts airline-issued delay vouchers.",
            null, null,
            "Vouchers are issued only on the airline's instruction.",
            "reference",
            [Source("Bratislava Airport", "Flight delay", BtsDelayPage, "Vouchers")]),
        new("Free drinking-water fountain", "water", "Schengen Departures, after security",
            "Free", null, null, "Refill a reusable bottle while you wait.", "reference",
            [Source("Bratislava Airport", "New passenger services ahead of the summer peak", BtsNews, "Drinking Water Fountain")])
    ];

    private static List<PlanStep> BratislavaSteps()
    {
        var delayPage = Source("Bratislava Airport", "Flight delay", BtsDelayPage, "Flight delay");
        return
        [
            new("Confirm the situation at your check-in desk or the airport Information desk as soon as possible. Check-in usually " +
                "opens and closes by the original departure time, and a closed counter does not reopen.", delayPage),
            new("If staff give you a new departure time you may leave the airport temporarily, but return in time for check-in, " +
                "security and passport control. If the length of the delay is unknown, stay at the airport.", delayPage),
            new("The airline must provide care for a delay: refreshments, accommodation if necessary, and access to communication. " +
                "Food packs and vouchers come only on the airline's instruction. Vouchers work at MEDIAPRESS stands, Apron Bar, " +
                "FLIGHT BAR and the DELIA Market.", delayPage),
            new("After security you may leave the restricted area only if you decide not to travel, rebook, are denied boarding, " +
                "or the flight is cancelled or moved to the next day and airport handling staff confirm it.", delayPage)
        ];
    }

    private static List<WaitingOption> KosicePlaces(DateTimeOffset local)
    {
        var hours = KscLoungeHours[local.DayOfWeek];
        var time = TimeOnly.FromDateTime(local.DateTime);
        var open = time >= hours.Open && time < hours.Close;
        var note = (open ? "Open now by the published hours" : "Closed right now by the published hours") +
                   $" (today {hours.Open:HH\\:mm}–{hours.Close:HH\\:mm}). Paid entry is limited to 2 hours and depends on free capacity.";

        return
        [
            new("Business Lounge", "lounge", "Airside. Ask airport staff for the entrance.",
                "Opens 2 hours before scheduled departure. Free with a Business class boarding pass, Priority Pass, Lounge Key or " +
                "Dragon Pass. Star Alliance Gold holders flying to Vienna, Warsaw or Zürich may bring 1 guest. Otherwise 29 € per " +
                "person for up to 2 hours, if there is free capacity.",
                KscLoungeHoursText, open, note, "reference",
                [Source("Košice Airport", "Business lounge", KscLounge, "Rules for entering the business lounge")]),
            new("Terminal waiting area", "waiting_area", "Inside the terminal",
                "No entry fee is mentioned in the source.", null, null,
                "A third-party guide quotes the airport website saying the airport is open 24 hours and passengers can wait inside " +
                "for early or delayed flights. This was not confirmed on the official site, so ask at the Information desk.",
                "needs_verification",
                [Source("Sleeping in Airports", "Košice Airport guide", KscSleeping, "Rest & relaxation zones", "needs_verification")])
        ];
    }

    private static List<PlanStep> KosiceSteps() =>
    [
        new("Check the new departure time with your airline. Regulation (EC) 261/2004 gives you rights after a long delay or a " +
            "cancellation, whatever the airline's own terms say.",
            Source("Košice Airport", "Delayed or cancelled flight", KscFaq, "Frequently asked questions")),
        new("After the delay passes 2 hours (flights up to 1,500 km), 3 hours (1,500 to 3,500 km) or 4 hours (longer flights), the " +
            "airline must offer meals and refreshments in reasonable relation to the wait, plus two phone calls, emails or faxes.",
            Source("EUR-Lex", "Regulation (EC) No 261/2004", Eu261, "Articles 6 and 9")),
        new("Ask the airline desk for the care it owes you before you spend money, and keep receipts. Compensation is a separate claim.",
            Source("Košice Airport", "Passenger rights", KscRights, "Regulation (EC) No 261/2004"))
    ];

    private static SourceCard Source(string publisher, string title, string url, string section, string freshness = "reference") =>
        new(publisher, title, url, section, freshness, CheckedOn: CheckedOn, ReviewAfter: CheckedOn.AddDays(30));

    [GeneratedRegex(
        @"\b(delay\w*|postpone\w*|reschedul\w*|waiting\s+(room|area|place)|where\s+(can|do|should)\s+i\s+wait|lounge\w*|" +
        @"затрим\w*|задерж\w*|відклад\w*|перенес\w*|де\s+(можна\s+)?(почекати|чекати)|кімнат\w*\s+(очікування|відпочинку)|" +
        @"зал\w*\s+очікування|місц\w*\s+(для\s+)?очікування|" +
        @"mešk\w*|zdrž\w*|odložen\w*|čakáre\w*|čakať)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex DelayPattern();
}
