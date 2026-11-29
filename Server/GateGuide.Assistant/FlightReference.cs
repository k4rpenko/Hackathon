using System.Globalization;
using System.Text.RegularExpressions;
using Core.Enums;

namespace GateGuide.Assistant;

internal sealed partial record FlightReference(string? Number, DateOnly? Date,
    AirportCode? Airport, PassengerStage? Stage, bool Ambiguous)
{
    internal static FlightReference Parse(string question, IReadOnlyList<string> history, DateOnly today)
    {
        string? number = null;
        DateOnly? date = null;
        AirportCode? airport = null;
        PassengerStage? stage = null;

        foreach (var message in (IsFollowUp(question) ? history : []).Append(question).Reverse())
        {
            var numbers = NumberPattern().Matches(message)
                .Where(match => !IsCommonWordBeforeNumber(match.Value))
                .Select(match => string.Concat(match.Value.Where(char.IsAsciiLetterOrDigit)).ToUpperInvariant())
                .Distinct().ToArray();
            if (numbers.Length > 1)
                return new(null, null, null, null, true);

            date ??= ParseDate(message, today);
            airport ??= ParseAirport(message);
            stage ??= ParseStage(message);

            if (numbers.Length == 1)
            {
                number = numbers[0];
                break;
            }
        }

        return new(number, date, airport, stage, false);
    }

    private static bool IsCommonWordBeforeNumber(string value) =>
        value.Length > 3 && char.IsWhiteSpace(value[2]) &&
        value[..2].ToUpperInvariant() is "AM" or "AS" or "AT" or "BY" or "IN" or "NO" or "ON" or "OR" or "PM" or "TO";

    private static bool IsFollowUp(string text) =>
        DatePattern().IsMatch(text) || ParseAirport(text) is not null || ParseStage(text) is not null ||
        Regex.IsMatch(text, @"\b(flight\w*|gate\w*|status\w*|delay\w*|boarding\w*|aircraft|plane|cancel\w*|when|where|today|tomorrow|yesterday|рейс\w*|статус\w*|гейт\w*|затрим\w*|посад\w*|літак\w*|скасу\w*|коли|звідки|куди|сьогодні|завтра|вчора|let|brán\w*|mešk\w*|dnes|zajtra|včera)\b", RegexOptions.IgnoreCase);

    private static DateOnly? ParseDate(string text, DateOnly today)
    {
        var date = DatePattern().Match(text);
        if (date.Success)
        {
            if (DateOnly.TryParseExact(date.Value, new[] { "yyyy-MM-dd", "d.M.yyyy" },
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out var value))
                return value;

            return DateOnly.MinValue;
        }

        if (Regex.IsMatch(text, @"\b(tomorrow|завтра|zajtra)\b", RegexOptions.IgnoreCase))
            return today.AddDays(1);
        if (Regex.IsMatch(text, @"\b(yesterday|вчора|вчера|včera)\b", RegexOptions.IgnoreCase))
            return today.AddDays(-1);

        return Regex.IsMatch(text, @"\b(today|сьогодні|сегодня|dnes)\b", RegexOptions.IgnoreCase) ? today : null;
    }

    internal static AirportCode? ParseAirport(string text)
    {
        var bts = Regex.IsMatch(text, @"\b(BTS|Bratislav\w*|Братислав\w*)\b", RegexOptions.IgnoreCase);
        var ksc = Regex.IsMatch(text, @"\b(KSC|Košic\w*|Kosic\w*|Кошиц\w*|Кошич\w*)\b", RegexOptions.IgnoreCase);
        return bts == ksc ? null : bts ? AirportCode.BTS : AirportCode.KSC;
    }

    private static PassengerStage? ParseStage(string text)
    {
        var departure = Regex.IsMatch(text, @"\b(departure|відліт\w*|виліт\w*|вылет\w*|odlet\w*)\b", RegexOptions.IgnoreCase);
        var arrival = Regex.IsMatch(text, @"\b(arrival|приліт\w*|прил[еі]т\w*|прибут\w*|prílet\w*)\b", RegexOptions.IgnoreCase);
        return departure == arrival ? null : departure ? PassengerStage.Departure : PassengerStage.Arrival;
    }

    [GeneratedRegex(@"(?<![\p{L}\p{N}])(?:[A-Z][A-Z0-9]|[0-9][A-Z])[ \t]?\d{1,4}[A-Z]?(?![\p{L}\p{N}]|[:.\-]\d)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex NumberPattern();

    [GeneratedRegex(@"(?<!\d)(?:\d{4}-\d{2}-\d{2}|\d{1,2}\.\d{1,2}\.\d{4})(?!\d)")]
    private static partial Regex DatePattern();
}
