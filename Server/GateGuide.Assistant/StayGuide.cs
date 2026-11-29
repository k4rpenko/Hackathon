using System.Text.RegularExpressions;
using Core.Enums;

namespace GateGuide.Assistant;

/// <param name="Type">hotel | hostel</param>
/// <param name="Lat">Null until verified. The client draws a route schematic when coordinates are missing.</param>
/// <param name="Status">reference | needs_verification</param>
public sealed record StayOption(string Id, string Name, string Type, double? Lat, double? Lon, string? PhotoUrl,
    string? PhotoCredit, string BookingUrl, string Status, IReadOnlyList<SourceCard> Sources);

/// <param name="Mode">bus | taxi</param>
/// <param name="ActionUrl">Timetable (bus) or Bolt (taxi). Opened by the client in a new tab; nothing is bought in chat.</param>
/// <param name="DirectionsUrl">Maps route from the airport to the stay.</param>
public sealed record TransportChoice(string Mode, string Label, string? Route, string? Stop, string ActionUrl,
    string DirectionsUrl, string? Note, string Status, IReadOnlyList<SourceCard> Sources);

/// <param name="Trigger">next_day | arrival</param>
public sealed record StayPlan(string Airport, string AirportName, string Trigger, IReadOnlyList<StayOption> Stays,
    IReadOnlyDictionary<string, IReadOnlyList<TransportChoice>> TransportByStay, DateTimeOffset? LandingEtaUtc,
    string? EtaSource, string Disclaimer);

internal static partial class StayGuide
{
    private static readonly DateOnly CheckedOn = new(2026, 11, 29);

    // Display images only: externally hosted by the original publisher.
    // Credits are shown in the UI; never imply room availability or partnership.
    // For production, use property-approved photos / Booking's licensed API.
    private static readonly IReadOnlyDictionary<string, (string Url, string Credit)> HotelPhotos =
        new Dictionary<string, (string, string)>(StringComparer.OrdinalIgnoreCase)
        {
            ["AC Hotel by Marriott Bratislava Old Town"] =
                ("https://cache.marriott.com/content/dam/marriott-digital/ar/emea/hws/b/btsar/en_us/photo/unlimited/assets/ar-btsar-hotel-entrance-29469-24416.jpg", "Photo: Marriott"),
            ["Hotel Saffron"] =
                ("https://cf.bstatic.com/xdata/images/hotel/max1024x768/7456802.jpg?k=a7bd5d8a723e6d83912fd090eac98f1f9b1fbd69926ea5245c8016f7359a6f9e&o=", "Photo: Booking.com"),
            ["Radisson Blu Carlton Hotel"] =
                ("https://cf.bstatic.com/xdata/images/hotel/max1024x768/232797742.jpg?k=ee074859749985532edf157f46291da58966daa2dea515d9f7f4a5a4f4181ae1&o=", "Photo: Booking.com"),
            ["DoubleTree by Hilton Košice"] =
                ("https://visitkosice.org/_ipx/f_webp/https%3A/storage.googleapis.com/deeply-flowing-wolf/Sn%25C3%25ADmka_obrazovky_2022-05-23_o_17.21.44.png", "Photo: Visit Košice"),
            ["Hotel Yasmin Košice"] =
                ("https://cf.bstatic.com/xdata/images/hotel/max1024x768/73151463.jpg?hp=1&k=dfcc4906ccf11dd89fcf4700f73877e82ca620db71872ff522692d2ace91d8ea&o=", "Photo: Booking.com"),
            ["Boutique Hotel Bristol"] =
                ("https://cf.bstatic.com/xdata/images/hotel/max1024x768/303034711.jpg?k=e31ce15351b20ab5d80de87e3b2fd715c002c0dedf3326e7e9347a7da25fff9c&o=", "Photo: Booking.com")
        };

    internal static StayPlan For(AirportCode airport, string trigger, DateTimeOffset? landingEtaUtc = null, string? etaSource = null)
    {
        var plan = ArrivalGuide.For(airport, "");
        var stays = plan.Hotels.Select((hotel, i) =>
        {
            // Only Hotel Saffron's Booking page was re-checked. The other links come from the existing arrival data.
            var verified = hotel.Url.EndsWith("/saffron.html", StringComparison.Ordinal);
            var status = verified ? "reference" : "needs_verification";
            HotelPhotos.TryGetValue(hotel.Name, out var photo);
            return new StayOption($"s{i + 1}", hotel.Name, "hotel", null, null,
                photo.Url, photo.Credit, hotel.Url, status,
                [new SourceCard("Booking.com", hotel.Name, hotel.Url, "Property page", status, CheckedOn: CheckedOn,
                    ReviewAfter: CheckedOn.AddDays(30))]);
        }).ToArray();

        static bool IsTaxi(SourceCard s) => s.Publisher.Contains("Bolt") || s.Title.Contains("Bolt") ||
                                            s.Title.Contains("taxi", StringComparison.OrdinalIgnoreCase);
        var busSources = plan.Sources.Where(s => !IsTaxi(s)).ToArray();
        var taxiSources = plan.Sources.Where(IsTaxi).ToArray();

        string Directions(StayOption stay, string mode) =>
            "https://www.google.com/maps/dir/?api=1&origin=" + Uri.EscapeDataString(plan.Origin) +
            "&destination=" + Uri.EscapeDataString($"{stay.Name}, {plan.City}") + "&travelmode=" + mode;

        var transport = stays.ToDictionary(stay => stay.Id, stay => (IReadOnlyList<TransportChoice>)
        [
            new TransportChoice("bus", $"Bus {plan.Route} to {plan.Station}", plan.Route, plan.Station, plan.TimetableUrl,
                Directions(stay, "transit"),
                $"The bus goes to {plan.Station}. Continue to the hotel by public transport. {plan.Ticket}" +
                (plan.NightTimetableUrl is null ? "" : " A night line is listed in the timetable link."),
                "reference", busSources),
            new TransportChoice("taxi", "Bolt", null, plan.Pickup, plan.BoltUrl, Directions(stay, "driving"),
                (plan.Pickup is null ? "No pickup point is published for this airport. " : $"Pickup: {plan.Pickup}. ") +
                "Fare and driver availability are shown in the Bolt app.",
                "reference", taxiSources)
        ]);

        return new(airport.ToString(), plan.Origin, trigger, stays, transport, landingEtaUtc, etaSource,
            "Prices and availability are checked on Booking.com. Nothing is booked or bought in this chat.");
    }

    internal static bool IsStayRequest(string text) => StayPattern().IsMatch(text);
    internal static bool IsOtherOptions(string text) => OtherPattern().IsMatch(text);

    [GeneratedRegex(@"\b(hotel\w*|hostel\w*|accommodation|where\s+to\s+(stay|sleep)|place\s+to\s+stay|overnight|ubytovanie|nocľah\w*|" +
        @"готел\w*|хостел\w*|житл\w*|переночува\w*|ночівл\w*|ночлег\w*|гостиниц\w*|отел\w*)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex StayPattern();

    [GeneratedRegex(@"\b(other\s+(options|variants)|інші\s+варіант\w*|другие\s+вариант\w*|iné\s+možnosti)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex OtherPattern();
}
