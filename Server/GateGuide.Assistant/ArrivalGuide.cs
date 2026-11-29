using System.Text.RegularExpressions;
using Core.Enums;

namespace GateGuide.Assistant;

public sealed record ArrivalHotel(string Name, string Url);

public sealed record ArrivalPlan(string Airport, string City, string Route, string Station, string Origin,
    string? Duration, string Ticket, string TimetableUrl, string? NightTimetableUrl, string BoltUrl, string? Pickup, string? AirportTaxiUrl,
    IReadOnlyList<SourceCard> Sources, IReadOnlyList<ArrivalHotel> Hotels, bool ShowHotels = false);

internal static class ArrivalGuide
{
    private const string BratislavaAirport = "https://www.bts.aero/en/parking-and-transport/transport-from-the-airport/";
    private const string KosiceAirport = "https://www.airportkosice.sk/en/for-passengers/mass-transport";
    private const string BratislavaTickets = "https://dpb.sk/sk/ako-cestovat";
    private const string KosiceTickets = "https://www.dpmk.sk/prepravny-poriadok/virtualny-cestovny-listok";
    private const string BratislavaNews = "https://www.bts.aero/en/airport/press/latest-news/bratislava-airport-introduces-new-passenger-services-ahead-of-the-summer-peak/";
    private const string BratislavaBolt = "https://bolt.eu/en/cities/bratislava/";
    private const string KosiceBolt = "https://bolt.eu/en/cities/kosice/";
    private const string KosicePickup = "https://www.airportkosice.sk/en/for-passengers/mobility-partners";
    private static readonly DateOnly CheckedOn = new(2026, 11, 29);

    private static readonly ArrivalPlan Bratislava = new(
        "BTS", "Bratislava", "61 / N61", "Hlavná stanica", "Bratislava Airport", null,
        "DPB supports contactless tickets at validators marked TAPni sa. Check the current fare with DPB.",
        "https://imhd.sk/ba/route-line/61/bd807c807f847f85807c8580",
        "https://imhd.sk/ba/route-line/N61/bd807c807f848385807c9d8580", BratislavaBolt,
        "Bolt pick-up bays outside the Arrivals and Departures terminals; Bolt TapBox kiosk in the Arrivals Hall", BratislavaAirport,
        [Source("Bratislava Airport", "Day bus 61 and night bus N61", BratislavaAirport, "Public transport"),
         Source("DPB", "Buying a public transport ticket", BratislavaTickets, "TAPni sa"),
         Source("Bolt", "Rides in Bratislava", BratislavaBolt, "Bolt Rides"),
         Source("Bratislava Airport", "Official airport taxi", BratislavaAirport, "Taxi services"),
         Source("Bratislava Airport", "Bolt pick-up bays and TapBox kiosk", BratislavaNews, "BOLT Ride-Hailing Service")],
        [new("AC Hotel by Marriott Bratislava Old Town", "https://www.booking.com/hotel/sk/ac-bratislava-marriott-old-town.html"),
         new("Hotel Saffron", "https://www.booking.com/hotel/sk/saffron.html"),
         new("Radisson Blu Carlton Hotel", "https://www.booking.com/hotel/sk/radisson-sas-carlton.html")]);

    private static readonly ArrivalPlan Kosice = new(
        "KSC", "Košice", "23", "Staničné námestie", "Košice International Airport", "About 20 min",
        "DPMK lists mobile tickets in ANTIK SmartWay, HOPIN and UBIAN.",
        "https://www.dpmk.sk/cp/linka/40023", null, KosiceBolt, "P1 car park, in front of the terminal", null,
        [Source("Košice Airport", "Bus 23 to the city and railway station", KosiceAirport, "After arrival"),
         Source("DPMK", "Buying a mobile ticket", KosiceTickets, "Virtuálny cestovný lístok"),
         Source("Košice Airport", "Bolt pickup point", KosicePickup, "Bolt")],
        [new("DoubleTree by Hilton Košice", "https://www.booking.com/hotel/sk/doubletree-by-hilton.html"),
         new("Hotel Yasmin Košice", "https://www.booking.com/hotel/sk/yasmin-kosice.html"),
         new("Boutique Hotel Bristol", "https://www.booking.com/hotel/sk/bristol-kosice.html")]);

    internal static ArrivalPlan For(AirportCode airport, string question) =>
        (airport == AirportCode.BTS ? Bratislava : Kosice) with { ShowHotels = WantsHotel(question) };

    internal static bool IsArrivalRequest(string question) => Regex.IsMatch(question,
        @"\b(landed|landing|after arrival|arrival guide|arrived|bus|taxi|bolt|hotel\w*|booking|public transport|how do i get|to the city|як дістатися|як добратися|до міста|приз[еи]мл\w*|прилет\w*|приліт\w*|автобус\w*|таксі|готел\w*|житло|букинг|букингу|букінг\w*|prilet\w*|prílet\w*|autobus\w*|ubytovanie)\b", RegexOptions.IgnoreCase);

    private static bool WantsHotel(string question) => Regex.IsMatch(question,
        @"\b(no booking|no hotel|need (a )?(hotel|room)|find (a )?hotel|не маю (житла|броні)|немає (брон\w*|житла|готел\w*)|знайди (житло|готель)|потріб(ен|не) (готель|житло)|nemám ubytovanie)\b",
        RegexOptions.IgnoreCase);

    private static SourceCard Source(string publisher, string title, string url, string section) =>
        new(publisher, title, url, section, "reference", CheckedOn: CheckedOn, ReviewAfter: CheckedOn.AddDays(30));
}
