using Core.Enums;

namespace ParsData.Parsers;

public sealed record FactSeed(string Key, AirportCode Airport, PassengerStage[] Stages, string SourceKey, int ReviewDays, object Value)
{
    /// <summary>Якщо факт стосується обох етапів — створюємо два рядки з суфіксами .dep / .arr.</summary>
    public IEnumerable<(string Key, PassengerStage Stage)> Expand() =>
        Stages.Length == 1
            ? new[] { (Key, Stages[0]) }
            : Stages.Select(s => ($"{Key}.{(s == PassengerStage.Departure ? "dep" : "arr")}", s));
}

/// <summary>
/// Факти, зібрані з ОФІЦІЙНИХ сторінок аеропортів/перевізників (перевірено 2026-11-28).
/// Кожен факт має SourceKey -> DataSources (картка джерела). Щогодини парсер перевіряє, що джерело
/// досі відповідає (HTTP 2xx); якщо ні — CheckedOn не оновлюється і факт "старіє".
/// Свідомо залишено 2 факти з прапорцем невизначеності — це матеріал для "режиму чесної невпевненості".
/// </summary>
public static class FactCatalog
{
    static readonly PassengerStage[] Dep = [PassengerStage.Departure];
    static readonly PassengerStage[] Both = [PassengerStage.Departure, PassengerStage.Arrival];

    public static readonly FactSeed[] All =
    [
        // ---------- KOŠICE (KSC) ----------
        new("ksc.hours", AirportCode.KSC, Dep, "kosice.airport.faq", 14, new
        {
            title = "Opening hours",
            text = "The airport is open non-stop, 24 hours a day, 7 days a week. For an early-morning or delayed flight you can wait inside the airport building.",
            alwaysOpen = true
        }),
        new("ksc.arrive.before", AirportCode.KSC, Dep, "kosice.airport.faq", 14, new
        {
            title = "When to arrive",
            text = "Recommended arrival is 2 hours before any departure: baggage drop, security check and finding the gate, which closes some minutes before departure.",
            minutesBefore = 120
        }),
        new("ksc.security.medicines", AirportCode.KSC, Dep, "kosice.airport.faq", 14, new
        {
            title = "Medicines and medical aids",
            text = "Tell security staff before screening if you carry medical aids, insulin pens or injections. A note from your doctor is appreciated."
        }),
        new("ksc.parking.p3", AirportCode.KSC, Dep, "kosice.airport.faq", 14, new
        {
            title = "Parking P3",
            text = "No pre-booking needed at P3: park and pay when leaving. If P3 is full, use P2."
        }),
        new("ksc.pets", AirportCode.KSC, Dep, "kosice.airport.faq", 14, new
        {
            title = "Travelling with pets",
            text = "Depends on the airline and must be notified in advance. Per the airport FAQ: accepted by Austrian Airlines, LOT, Swiss; not accepted by Wizz Air and Ryanair.",
            accepted = new[] { "Austrian Airlines", "LOT", "Swiss" },
            notAccepted = new[] { "Wizz Air", "Ryanair" }
        }),
        new("ksc.disruption.eu261", AirportCode.KSC, Dep, "kosice.airport.faq", 14, new
        {
            title = "Delayed or cancelled flight",
            text = "Regulation (EC) No 261/2004 sets common rules on compensation and assistance for denied boarding, cancellation and long delays; it applies regardless of the airline's own terms.",
            alsoSee = new[] { "eu.reg261" }
        }),
        new("ksc.transit.bus23", AirportCode.KSC, Both, "kosice.airport.transport", 14, new
        {
            title = "Bus 23 – airport ⇄ city",
            route = "23",
            terminalStop = "Letisko",
            text = "Bus 23 connects the airport with the city centre, the railway station and the bus station (Staničné námestie). The journey takes about 20 minutes; the final stop is called \"Letisko\".",
            durationMinutes = 20
        }),

        // ---------- BRATISLAVA (BTS) ----------
        new("bts.transit.bus61", AirportCode.BTS, Both, "bts.airport.transport.from", 14, new
        {
            title = "Bus 61 – airport ⇄ main railway station",
            route = "61",
            terminalStop = "Letisko",
            text = "Bus No. 61 connects the airport with the city centre, running from the Main Railway Station (Hlavná železničná stanica)."
        }),
        new("bts.transit.bus61.stop_location", AirportCode.BTS, Both, "bts.airport.transport.from", 0, new
        {
            title = "Where is the bus 61 stop?",
            status = "conflicting",
            claims = new[]
            {
                new { sourceKey = "bts.airport.transport.from", text = "The bus terminates at a stop on the access road in front of the Departures terminal." },
                new { sourceKey = "bts.airport.transport.to", text = "The bus stop is located in front of the Arrivals terminal." }
            },
            advice = "Two official pages of the airport disagree. Follow the on-site signage or ask at the information desk."
        }),
        new("bts.transit.n61", AirportCode.BTS, Both, "imhd.sk.ba.airport", 14, new
        {
            title = "Night bus N61",
            route = "N61",
            text = "At night, route N61 connects the airport (stop Letisko) with the Hlavná stanica terminus and with the Kollárovo nám. / Hodžovo nám. stops."
        }),
        new("bts.tickets.bus", AirportCode.BTS, Both, "bts.airport.transport.to", 0, new
        {
            title = "Buying a bus ticket",
            text = "The airport page says tickets can be bought from the bus driver, and mentions the DPB mobile app and the Ubian transport-card app.",
            status = "needs_verification",
            advice = "Third-party guides claim that drivers in Bratislava do not sell tickets. Use the DPB app or a ticket machine to be safe."
        }),
        new("bts.terminal.layout", AirportCode.BTS, Dep, "bts.airport.about", 14, new
        {
            title = "Terminal layout",
            text = "The passenger terminal consists of the new terminal building, Terminal B (non-Schengen arrivals and departures) and the General Aviation Terminal."
        }),
        new("bts.disruption.eu261", AirportCode.BTS, Dep, "eu.reg261", 30, new
        {
            title = "Delayed or cancelled flight",
            text = "Under Regulation (EC) No 261/2004 you are entitled to assistance (meals, communication, accommodation if needed) and, in many cases, compensation or re-routing / refund when a flight is cancelled or heavily delayed.",
            alsoSee = new[] { "eu.reg261" }
        }),
    ];
}
