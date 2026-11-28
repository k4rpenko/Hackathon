using System.Globalization;
using System.Text.RegularExpressions;
using AngleSharp.Html.Parser;
using Core.Enums;
using Microsoft.Extensions.Options;
using ParsData.Infrastructure;

namespace ParsData.Boards;

/// <summary>
/// Офіційне табло bts.aero (статичний HTML): "Flight | Carrier | Destination | Planned | Expected | Status".
/// Парсер толерантний до розмітки: шукає рядки за змістом комірок (регулярки), а не за CSS-класами.
/// Напрямок міста подано назвою (THESSALONIKI) -> IATA визначаємо через OurAirports (ReferenceData).
/// </summary>
public sealed partial class BtsBoard(IHttpClientFactory http, IOptions<ParserOptions> opt, ReferenceData refs)
{
    public async Task<IReadOnlyList<BoardRow>> FetchAsync(PassengerStage stage, CancellationToken ct)
    {
        var url = stage == PassengerStage.Departure ? opt.Value.BtsDeparturesUrl : opt.Value.BtsArrivalsUrl;
        var html = await http.CreateClient("default").GetStringAsync(url, ct);
        await refs.EnsureAsync(ct);
        return Parse(html, stage, Tz.NowLocal, refs.ResolveIata);
    }

    public static IReadOnlyList<BoardRow> Parse(string html, PassengerStage stage, DateTime nowLocal, Func<string, string?> resolveIata)
    {
        var doc = new HtmlParser().ParseDocument(html);
        var ap = AirportCatalog.Get(AirportCode.BTS);
        var rows = new List<BoardRow>();
        DateOnly? current = null;
        int gateIdx = -1;

        foreach (var tr in doc.QuerySelectorAll("tr"))
        {
            var cells = tr.Children.Where(c => c.LocalName is "td" or "th").Select(c => Text.Collapse(c.TextContent)).ToArray();
            if (cells.Length == 0) continue;

            // заголовок: шукаємо колонку Gate (якщо сайт її показує)
            var g = Array.FindIndex(cells, c => c.Equals("Gate", StringComparison.OrdinalIgnoreCase));
            if (g >= 0) gateIdx = g;

            // рядок-дата "24. 04. 2024"
            var joined = string.Join("", cells);
            if (DateRx().IsMatch(joined) && DateOnly.TryParseExact(Regex.Replace(joined, @"\s+", ""), "d.M.yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d))
            { current = d; continue; }

            if (current is null || cells.Length < 6) continue;
            var flight = Text.FlightNo(cells[0]);
            if (!FlightRx().IsMatch(flight) || !TimeRx().IsMatch(cells[3])) continue;
            if (!TimeOnly.TryParse(cells[3], CultureInfo.InvariantCulture, out var planned)) continue;

            TimeOnly? expected = null;
            if (TimeRx().IsMatch(cells[4]) && TimeOnly.TryParse(cells[4], CultureInfo.InvariantCulture, out var e)) expected = e;

            var sched = Tz.LocalToUtc(current.Value, planned);
            var raw = cells[5];
            var (status, est, act) = StatusMapper.Apply(raw, sched, expected);
            var gate = gateIdx >= 0 && gateIdx < cells.Length && cells[gateIdx].Length is > 0 and < 6 ? cells[gateIdx] : null;

            rows.Add(new BoardRow(ap.Code, stage, flight, cells[1], resolveIata(cells[2]), cells[2],
                current.Value, sched, status, raw.Length == 0 ? null : raw, gate, est, act, SourceCatalog.BtsBoard));
        }
        return rows;
    }

    [GeneratedRegex(@"^\d{1,2}\.\s*\d{1,2}\.\s*\d{4}$")] private static partial Regex DateRx();
    [GeneratedRegex(@"^\d{1,2}:\d{2}$")] private static partial Regex TimeRx();
    [GeneratedRegex(@"^[A-Z0-9]{2}\d{1,4}[A-Z]?$")] private static partial Regex FlightRx();
}
