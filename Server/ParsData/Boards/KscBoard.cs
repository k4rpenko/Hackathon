using System.Globalization;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using Core.Enums;
using Microsoft.Extensions.Options;
using ParsData.Infrastructure;

namespace ParsData.Boards;

/// <summary>
/// Official Košice Airport website. Two separate feeds:
///  - airport home page: actual departures/arrivals, when the HTML contains flight rows;
///  - flight schedule: planned flights only (NEVER evidence of departure, arrival or gate).
/// Neither feed invents flights when the site loads the board dynamically or its layout changes.
/// </summary>
public sealed class KscBoard(IHttpClientFactory clients, IOptions<ParserOptions> options,
    ReferenceData references, ILogger<KscBoard> logger)
{
    private static readonly AirportInfo Airport = AirportCatalog.Get(AirportCode.KSC);

    public async Task<IReadOnlyList<BoardRow>> FetchLiveAsync(PassengerStage stage, CancellationToken ct)
    {
        var tab = stage == PassengerStage.Departure ? "departures" : "arrivals";
        var url = $"{options.Value.KscLiveUrl}?offset=0&tab={tab}";
        var html = await clients.CreateClient("default").GetStringAsync(url, ct);
        return ParseLive(html, stage, Tz.TodayLocal, Resolve);
    }

    public async Task<IReadOnlyList<BoardRow>> FetchScheduleAsync(PassengerStage stage, CancellationToken ct)
    {
        var tab = stage == PassengerStage.Departure ? "departures" : "arrivals";
        var url = $"{options.Value.KscScheduleUrl}?tab={tab}";
        var html = await clients.CreateClient("default").GetStringAsync(url, ct);
        var today = Tz.TodayLocal;
        var parsed = ParseSchedule(html, stage, today, Resolve);
        if (parsed.Count == 0)
            logger.LogWarning("KSC schedule returned no reliably dated rows for {Stage}; check date selection / HTML", stage);
        return parsed;
    }

    private string? Resolve(string city)
    {
        // Official timetable has no destination IATA. Resolve common *unambiguous* destinations
        // without requiring the optional OurAirports download (which can be unavailable).
        // Ambiguous names like 'Rome' deliberately depend on the airport reference list.
        var n = Text.Fold(city);
        return n switch
        {
            "bratislava" => "BTS", "vienna" => "VIE", "wien" => "VIE",
            "prague" => "PRG", "praha" => "PRG", "dublin" => "DUB",
            "malaga" => "AGP", "liverpool" => "LPL", "zadar" => "ZAD",
            "zurich" or "zurich airport" => "ZRH", "warsaw - chopin" or "warsaw-chopin" => "WAW",
            "london - stansted" or "london-stansted" => "STN",
            "london - luton" or "london-luton" => "LTN",
            "rome-fiumicino" or "rome - fiumicino" => "FCO",
            "warsaw" or "warsaw-chopin airport" => "WAW",
            _ => references.ResolveIata(city)
        };
    }

    public static IReadOnlyList<BoardRow> ParseLive(string html, PassengerStage stage, DateOnly today,
        Func<string, string?> iata)
    {
        var doc = new HtmlParser().ParseDocument(html);
        var selectedDate = GetActiveDate(doc);
        var result = new List<BoardRow>();
        foreach (var table in doc.QuerySelectorAll("table"))
        {
            var header = table.QuerySelectorAll("th").Select(x => Text.Collapse(x.TextContent).ToLowerInvariant()).ToArray();
            if (!header.Any(x => x.Contains("scheduled") || x.Contains("plánovan"))) continue;
            if (!header.Any(x => x.Contains("status") || x.Contains("stav"))) continue;
            int Number(string key) => Array.FindIndex(header, x => x.Contains(key));
            var destCol = Number("to");
            if (destCol < 0) destCol = Number("from");
            if (destCol < 0) destCol = Number("destination");
            if (destCol < 0) destCol = Number("arrival");
            if (destCol < 0) destCol = Number("prílet");
            var airlineCol = Number("airline");
            var flightCol = Number("flight");
            var timeCol = Number("scheduled");
            var estimatedCol = Number("estimated");
            var statusCol = Number("status");
            var gateCol = Number("gate");
            if (flightCol < 0 || timeCol < 0 || statusCol < 0 || destCol < 0) continue;
            // Do not label a departure board as arrivals (or vice versa) if the site ignores the tab query.
            if (stage == PassengerStage.Departure && header.Any(x => x == "from") && !header.Any(x => x == "to")) continue;
            if (stage == PassengerStage.Arrival && header.Any(x => x == "to") && !header.Any(x => x == "from")) continue;
            foreach (var tr in table.QuerySelectorAll("tr"))
            {
                var cells = tr.Children.Where(x => x.LocalName == "td").Select(x => Text.Collapse(x.TextContent)).ToArray();
                if (cells.Length <= new[] { flightCol, timeCol, statusCol, destCol }.Max()) continue;
                var flight = Text.FlightNo(cells[flightCol]);
                // The official board also displays yesterday/tomorrow. Never assign every
                // row to today: "28. 11.14:55" on 29 Nov belongs to 28 Nov.
                if (!FlightRegex.IsMatch(flight) ||
                    !TryScheduledDateAndTime(cells[timeCol], today, selectedDate, out var serviceDate, out var planned))
                    continue;
                var city = cells[destCol];
                var dest = iata(city);
                if (string.IsNullOrEmpty(dest)) continue;
                var scheduled = Tz.LocalToUtc(serviceDate, planned);
                TimeOnly? estimate = estimatedCol >= 0 && estimatedCol < cells.Length && TryTime(cells[estimatedCol], out var est) ? est : null;
                var raw = cells[statusCol];
                var (status, estimated, actual) = StatusMapper.Apply(raw, scheduled, estimate);
                result.Add(new BoardRow(Airport.Code, stage, flight,
                    airlineCol >= 0 && airlineCol < cells.Length ? cells[airlineCol] : flight[..2],
                    dest, city, serviceDate, scheduled, status, raw,
                    gateCol >= 0 && gateCol < cells.Length && cells[gateCol].Length < 12 ? cells[gateCol] : null,
                    estimated, actual, SourceCatalog.KscLive));
            }
        }
        return result.DistinctBy(r => (r.ServiceDateLocal, r.Stage, r.FlightNumber)).ToArray();
    }

    public static IReadOnlyList<BoardRow> ParseSchedule(string html, PassengerStage stage, DateOnly today,
        Func<string, string?> iata)
    {
        var doc = new HtmlParser().ParseDocument(html);
        // The site displays a date chooser with up to 14 dates; using 'today' without verifying
        // the ACTIVE date could silently assign the wrong day to all flights.
        DateOnly? activeDate = GetActiveDate(doc);
        if (activeDate is null || Math.Abs(activeDate.Value.DayNumber - today.DayNumber) > 14) return [];
        var result = new List<BoardRow>();
        foreach (var table in doc.QuerySelectorAll("table"))
        {
            var header = table.QuerySelectorAll("th").Select(x => Text.Fold(Text.Collapse(x.TextContent))).ToArray();
            var numberCol = Array.FindIndex(header, x => x.Contains("flight number") || x.Contains("linka") || x == "flight");
            var cityCol = Array.FindIndex(header, x => x.Contains("destination") || x.Contains("smer") || x.Contains("origin") || x.Contains("from"));
            var timeCol = Array.FindIndex(header, x => x.Contains("departure") || x.Contains("arrival") || x.Contains("odlet") || x.Contains("prilet"));
            var carrierCol = Array.FindIndex(header, x => x.Contains("company") || x.Contains("dopravca") || x.Contains("airline"));
            if (numberCol < 0 || cityCol < 0 || timeCol < 0) continue;
            // A query parameter is not proof that the website switched tabs.
            var timeHeader = header[timeCol];
            if (stage == PassengerStage.Departure && !timeHeader.Contains("departure") && !timeHeader.Contains("odlet")) continue;
            if (stage == PassengerStage.Arrival && !timeHeader.Contains("arrival") && !timeHeader.Contains("prilet")) continue;
            foreach (var tr in table.QuerySelectorAll("tr"))
            {
                var cells = tr.Children.Where(x => x.LocalName == "td").Select(x => Text.Collapse(x.TextContent)).ToArray();
                if (cells.Length <= new[] { numberCol, cityCol, timeCol }.Max()) continue;
                var flight = Text.FlightNo(cells[numberCol]);
                if (!FlightRegex.IsMatch(flight) || !TryTime(cells[timeCol], out var planned)) continue;
                var city = cells[cityCol];
                var dest = iata(city);
                if (string.IsNullOrEmpty(dest)) continue;
                var scheduled = Tz.LocalToUtc(activeDate.Value, planned);
                result.Add(new BoardRow(Airport.Code, stage, flight,
                    carrierCol >= 0 && carrierCol < cells.Length ? cells[carrierCol] : flight[..2],
                    dest, city, activeDate.Value, scheduled, FlightStatus.Scheduled,
                    null, null, null, null, SourceCatalog.KscSchedule));
            }
        }
        return result.DistinctBy(r => (r.ServiceDateLocal, r.Stage, r.FlightNumber)).ToArray();
    }

    private static DateOnly? GetActiveDate(IDocument doc)
    {
        // ISO date attributes are the least ambiguous source.
        foreach (var node in doc.QuerySelectorAll("[aria-selected='true'], [aria-current='date'], .active, .is-active, .selected, .current"))
        {
            var value = node.GetAttribute("data-date") ?? node.GetAttribute("data-day") ??
                        node.GetAttribute("datetime") ?? node.GetAttribute("value");
            if (DateOnly.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out var iso)) return iso;
            var text = Text.Collapse(node.TextContent);
            if (text.Length > 48) continue; // a selected container may include the entire calendar
            // "sun 29 November 2026" or "29 November 2026".
            var m = DateRegex.Match(text);
            if (m.Success && DateOnly.TryParseExact(m.Value, new[] { "d MMMM yyyy", "dd MMMM yyyy", "d MMM yyyy" },
                CultureInfo.GetCultureInfo("en-US"), DateTimeStyles.None, out var date)) return date;
        }
        return null;
    }

    /// <summary>
    /// KSC live schedule cells use "28. 11.14:55" or "28. 11. 2026 14:55".
    /// A clock alone is safe only when the page has a verifiably selected date.
    /// </summary>
    private static bool TryScheduledDateAndTime(string cell, DateOnly today, DateOnly? selectedDate,
        out DateOnly serviceDate, out TimeOnly time)
    {
        serviceDate = default;
        time = default;
        var match = DatedTimeRegex.Match(cell);
        if (match.Success)
        {
            var day = int.Parse(match.Groups["day"].Value, CultureInfo.InvariantCulture);
            var month = int.Parse(match.Groups["month"].Value, CultureInfo.InvariantCulture);
            var year = match.Groups["year"].Success
                ? int.Parse(match.Groups["year"].Value, CultureInfo.InvariantCulture)
                : today.Year;
            if (!DateOnly.TryParseExact($"{year:D4}-{month:D2}-{day:D2}", "yyyy-MM-dd",
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out serviceDate) ||
                !TryTime(match.Groups["time"].Value, out time))
                return false;
            if (!match.Groups["year"].Success)
            {
                // At New Year the site's dd.MM schedule can be in the adjacent year.
                if (serviceDate.DayNumber - today.DayNumber > 180) serviceDate = serviceDate.AddYears(-1);
                if (today.DayNumber - serviceDate.DayNumber > 180) serviceDate = serviceDate.AddYears(1);
            }
        }
        else
        {
            if (selectedDate is null || !TryTime(cell, out time)) return false;
            serviceDate = selectedDate.Value;
        }
        // Prevent importing historical or far-future rows as current flights.
        return Math.Abs(serviceDate.DayNumber - today.DayNumber) <= 14;
    }

    private static bool TryTime(string s, out TimeOnly value)
    {
        // An out parameter must be assigned even if the regex does not match.
        value = default;
        var m = TimeRegex.Match(s);
        if (!m.Success) return false;

        return TimeOnly.TryParseExact(m.Value, "H:mm", CultureInfo.InvariantCulture,
            DateTimeStyles.None, out value);
    }

    private static readonly Regex FlightRegex = new(@"^[A-Z0-9]{2,3}\d{1,4}[A-Z]?$", RegexOptions.Compiled);
    private static readonly Regex DatedTimeRegex = new(
        @"\b(?<day>\d{1,2})\.\s*(?<month>\d{1,2})\.\s*(?:(?<year>20\d{2})\s*)?(?<time>(?:[01]?\d|2[0-3]):[0-5]\d)\b",
        RegexOptions.Compiled);
    private static readonly Regex TimeRegex = new(@"\b(?:[01]?\d|2[0-3]):[0-5]\d\b", RegexOptions.Compiled);
    private static readonly Regex DateRegex = new(@"\b\d{1,2}\s+[A-Za-z]+\s+\d{4}\b", RegexOptions.Compiled);
}
