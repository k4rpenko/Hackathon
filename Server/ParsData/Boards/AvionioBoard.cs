using System.Globalization;
using System.Text.RegularExpressions;
using AngleSharp.Html.Parser;
using Core.Enums;
using Microsoft.Extensions.Options;
using ParsData.Infrastructure;

namespace ParsData.Boards;

/// <summary>
/// Avionio: статична HTML-таблиця "Time | Date | IATA | Destination | Flight | Airline | Status".
/// Є і для BTS, і для KSC, містить IATA іншого аеропорту (потрібно для FlightDB.OtherAirportIataCode).
/// </summary>
public sealed partial class AvionioBoard(IHttpClientFactory http, IOptions<ParserOptions> opt)
{
    public async Task<IReadOnlyList<BoardRow>> FetchAsync(AirportInfo ap, PassengerStage stage, CancellationToken ct)
    {
        var kind = stage == PassengerStage.Departure ? "departures" : "arrivals";
        var url = $"{opt.Value.AvionioBase.TrimEnd('/')}/en/airport/{ap.Slug}/{kind}";
        var html = await http.CreateClient("default").GetStringAsync(url, ct);
        return Parse(html, ap, stage, Tz.NowLocal);
    }

    sealed record Raw(DateOnly Date, TimeOnly Time, string Iata, string City, string Flight, string Carrier, int Marker, string Status);

    public static IReadOnlyList<BoardRow> Parse(string html, AirportInfo ap, PassengerStage stage, DateTime nowLocal)
    {
        var doc = new HtmlParser().ParseDocument(html);
        var raws = new List<Raw>();

        foreach (var tr in doc.QuerySelectorAll("tr"))
        {
            var cells = tr.Children.Where(c => c.LocalName == "td").Select(c => Text.Collapse(c.TextContent)).ToArray();
            if (cells.Length < 7) continue;
            if (!TimeRx().IsMatch(cells[0]) || !DateRx().IsMatch(cells[1])) continue;
            if (!TimeOnly.TryParse(cells[0], CultureInfo.InvariantCulture, out var time)) continue;
            if (!TryDate(cells[1], nowLocal, out var date)) continue;

            var iata = cells[2].ToUpperInvariant();
            if (iata.Length != 3) iata = "";
            var flight = Text.FlightNo(cells[4]);
            if (!FlightRx().IsMatch(flight)) continue;

            // "Austrian 1" -> перевізник + кількість codeshare-партнерів
            var carrier = cells[5];
            var marker = 0;
            var mm = MarkerRx().Match(carrier);
            if (mm.Success) { carrier = mm.Groups["n"].Value; marker = int.Parse(mm.Groups["c"].Value); }

            raws.Add(new Raw(date, time, iata, cells[3], flight, carrier, marker, cells[6]));
        }

        // Codeshare-рядки (той самий час+напрямок, але без маркера) — це не окремі рейси
        var keep = new List<Raw>();
        foreach (var g in raws.GroupBy(r => (r.Date, r.Time, r.Iata)))
        {
            var withMarker = g.Where(r => r.Marker > 0).ToList();
            var without = g.Where(r => r.Marker == 0).ToList();
            keep.AddRange(withMarker);
            if (withMarker.Count == 0 || without.Count > withMarker.Sum(r => r.Marker)) keep.AddRange(without);
        }

        var rows = new List<BoardRow>();
        foreach (var r in keep)
        {
            var sched = Tz.LocalToUtc(r.Date, r.Time);
            var (status, est, act) = StatusMapper.Apply(r.Status, sched, null);
            rows.Add(new BoardRow(ap.Code, stage, r.Flight, r.Carrier, r.Iata.Length == 3 ? r.Iata : null, r.City,
                r.Date, sched, status, r.Status, null, est, act, SourceCatalog.Avionio));
        }
        return rows;
    }

    static bool TryDate(string s, DateTime nowLocal, out DateOnly date)
    {
        date = default;
        if (!DateTime.TryParseExact($"{s} {nowLocal.Year}", "d MMM yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt))
            return false;
        // на межі року: "02 Jan" у грудні = наступний рік, "30 Dec" у січні = попередній
        if ((dt - nowLocal).TotalDays > 200) dt = dt.AddYears(-1);
        else if ((nowLocal - dt).TotalDays > 200) dt = dt.AddYears(1);
        date = DateOnly.FromDateTime(dt);
        return true;
    }

    [GeneratedRegex(@"^\d{1,2}:\d{2}$")] private static partial Regex TimeRx();
    [GeneratedRegex(@"^\d{1,2} [A-Za-z]{3}$")] private static partial Regex DateRx();
    [GeneratedRegex(@"^[A-Z0-9]{2}\d{1,4}[A-Z]?$")] private static partial Regex FlightRx();
    [GeneratedRegex(@"^(?<n>.*\D)\s+(?<c>\d{1,2})$")] private static partial Regex MarkerRx();
}
