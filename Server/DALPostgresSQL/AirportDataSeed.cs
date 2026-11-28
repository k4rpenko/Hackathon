using Core.Entities;
using Core.Enums;
using Microsoft.EntityFrameworkCore;

namespace DALPostgresSQL;

internal static class AirportDataSeed
{
    private static readonly DateOnly Verified = new(2026, 11, 28);

    public static void Configure(ModelBuilder model)
    {
        model.Entity<AirportDB>().HasData(
            new AirportDB { Code = AirportCode.BTS, Name = "Bratislava Airport", City = "Bratislava", TimeZoneId = "Europe/Bratislava" },
            new AirportDB { Code = AirportCode.KSC, Name = "Košice Airport", City = "Košice", TimeZoneId = "Europe/Bratislava" });

        model.Entity<DataSourceDB>().HasData(
            Source("bts.departures", "Bratislava Airport", "Current departures", "https://www.bts.aero/en/flights/arrivals-departures/current-departures/", "Departures"),
            Source("bts.gates", "Bratislava Airport", "Airport departure display", "https://www.bts.aero/en/services/vertical-boarding-display/departures/", "Departures"),
            Source("bts.arrivals", "Bratislava Airport", "Current arrivals", "https://www.bts.aero/en/flights/arrivals-departures/current-arrivals/", "Arrivals"),
            Source("bts.transport", "Bratislava Airport", "Transport from the airport", "https://www.bts.aero/en/parking-and-transport/transport-from-the-airport/", "Public transport and taxi services"),
            Source("idsbk.gtfs", "IDS BK", "Open data IDS BK", "https://www.idsbk.sk/en/about/open-data/", "Timetables of urban transport in Bratislava [GTFS]"),
            Source("dpb.tickets", "DPB", "How to travel by public transport", "https://dpb.sk/sk/ako-cestovat", "How to pay for the ticket"),
            Source("bts.security", "Bratislava Airport", "Security screening", "https://www.bts.aero/en/information/safety-regulations/general-information/", "Liquids"),
            Source("bts.faq", "Bratislava Airport", "Frequently asked questions", "https://www.bts.aero/en/information/practical-information/faq/", "Exchange office, pharmacy, ATM, left-luggage office"),
            Source("bts.airlines", "Bratislava Airport", "Air carriers", "https://www.bts.aero/en/contacts/for-passengers/air-carriers/", "Wizz Air"),
            Source("ksc.arrivals", "Košice Airport", "Airport flight board", "https://www.airportkosice.sk/en?offset=0&tab=arrivals", "Arrivals"),
            Source("ksc.departures", "Košice Airport", "Airport flight board", "https://www.airportkosice.sk/en?offset=0&tab=departures", "Departures"),
            Source("ksc.security", "Košice Airport", "Security control", "https://www.airportkosice.sk/en/for-passengers/security-control", "Security check"),
            Source("ksc.bus", "Košice Airport", "Public transportation", "https://www.airportkosice.sk/en/for-passengers/mass-transport", "After arrival"),
            Source("ksc.mobility", "Košice Airport", "Mobility partners", "https://www.airportkosice.sk/en/for-passengers/mobility-partners", "Bolt and BENZE Transfer"),
            Source("dpmk.23", "DPMK", "Route 23: Letisko to Staničné námestie", "https://www.dpmk.sk/cp/linka/40023/82/17/0", "Departures from Letisko"),
            Source("dpmk.tickets", "DPMK", "Virtual ticket", "https://www.dpmk.sk/prepravny-poriadok/virtualny-cestovny-listok", "ANTIK, HOPIN and UBIAN"),
            Source("hu.aircraft-register", "Hungarian transport authority", "Civil Aircraft Register of Hungary", "https://kozlekedesihatosag.kormany.hu/documents/66238/342548/Magyarorsz%C3%A1g%2BL%C3%A9gij%C3%A1rm%C5%B1%2BLajstromnyilv%C3%A1ntart%C3%A1s%C3%A1nak%2BJegyz%C3%A9ke%2B_%2BCivil%2BAircraft%2BRegister%2Bof%2BHungary.pdf/765eb23b-d4c4-6713-ca89-05c92024e2f3?download=true&version=148.0", "HA-LXA"),
            Source("eu.261", "EUR-Lex", "Regulation (EC) No 261/2004", "https://eur-lex.europa.eu/eli/reg/2004/261/oj/eng", "Articles 3 and 5–9"));

        model.Entity<AirportFactDB>().HasData(
            Fact(AirportCode.BTS, PassengerStage.Departure, "bts.security.liquids", "bts.security", """{"maximumContainerMl":100,"maximumBagMl":1000,"bagMustBeTransparentAndResealable":true,"exceptionsApply":true}"""),
            Fact(AirportCode.BTS, PassengerStage.Departure, "bts.service.pharmacy", "bts.faq", """{"available":false}"""),
            Fact(AirportCode.BTS, PassengerStage.Departure, "bts.service.luggage_storage", "bts.faq", """{"available":false}"""),
            Fact(AirportCode.BTS, PassengerStage.Departure, "bts.contact.wizz", "bts.airlines", """{"carrier":"Wizz Air","website":"https://wizzair.com/","deskLocation":null}"""),
            Fact(AirportCode.BTS, PassengerStage.Arrival, "bts.transport.bus", "bts.transport", """{"routes":["61","N61"],"stop":"In front of the departures terminal","dayRouteDestination":"Hlavná stanica"}"""),
            Fact(AirportCode.BTS, PassengerStage.Arrival, "bts.transport.taxi", "bts.transport", """{"operator":"AIRPORT SERVICE","pickup":"In front of the arrivals terminal","phone":"+421948966967","payment":["cash","card"]}"""),
            Fact(AirportCode.BTS, PassengerStage.Arrival, "bts.transport.bus.tickets", "dpb.tickets", """{"app":"IDS BK","contactlessPayment":"Use a validator marked TAPni sa and with the contactless-payment symbol"}"""),
            Fact(AirportCode.KSC, PassengerStage.Departure, "ksc.security.screening", "ksc.security", """{"screeningRequired":true,"guideSections":["Security check process","Forbidden items","Transportation of liquids"]}"""),
            Fact(AirportCode.KSC, PassengerStage.Arrival, "ksc.transport.bus.23", "ksc.bus", """{"route":"23","stop":"Letisko","destination":"Staničné námestie","approximateJourneyMinutes":20}"""),
            Fact(AirportCode.KSC, PassengerStage.Arrival, "ksc.transport.bus.tickets", "dpmk.tickets", """{"apps":["ANTIK SmartWay","HOPIN","UBIAN"]}"""),
            Fact(AirportCode.KSC, PassengerStage.Arrival, "ksc.transport.bolt", "ksc.mobility", """{"pickup":"P1 in front of the terminal","booking":"Bolt app","price":"Shown in app"}"""),
            Fact(AirportCode.KSC, PassengerStage.Arrival, "ksc.transport.benze", "ksc.mobility", """{"name":"BENZE Transfer"}"""),
            Fact(null, PassengerStage.Departure, "eu.261.cancellation.choices", "eu.261", """{"articles":[5,8],"choices":["reimbursement","rerouting at the earliest opportunity","rerouting later at the passenger's convenience subject to seat availability"]}"""),
            Fact(null, PassengerStage.Departure, "eu.261.cancellation.care", "eu.261", """{"articles":[5,9],"summary":"Ask the operating carrier about meals, refreshments and communications. If rerouting requires an overnight stay, accommodation and transport between the airport and accommodation may apply."}"""),
            Fact(null, PassengerStage.Departure, "eu.261.cancellation.compensation", "eu.261", """{"articles":[5,7],"requiresEligibilityCheck":true}"""));

        model.Entity<AirlineDB>().HasData(new AirlineDB
        {
            Id = 1,
            Name = "Wizz Air Hungary",
            IataCode = "W6",
            SourceKey = "bts.departures",
            CheckedOn = Verified
        });

        model.Entity<AircraftDB>().HasData(new AircraftDB
        {
            Id = 1,
            Registration = "HA-LXA",
            Manufacturer = "Airbus",
            Model = "A321-231",
            SerialNumber = "6848",
            ManufactureYear = 2015,
            OwnerName = "Wilmington Trust SP Services (Dublin) Limited as Trustee",
            OperatorAirlineId = 1,
            SourceKey = "hu.aircraft-register",
            CheckedAtUtc = new DateTimeOffset(2026, 11, 28, 14, 31, 0, TimeSpan.Zero)
        });

        model.Entity<FlightDB>().HasData(
            BratislavaDeparture(1, "W67001", "KSC", 5),
            BratislavaDeparture(2, "W67021", "BCN", 8));

        TimeOnly[] nonWorkingDayDepartures =
        [
            new(6, 17), new(7, 7), new(8, 7), new(9, 7), new(10, 7), new(11, 7), new(12, 7),
            new(13, 7), new(14, 17), new(15, 7), new(16, 7), new(17, 7), new(17, 47),
            new(18, 17), new(19, 7), new(20, 7), new(21, 7), new(22, 17)
        ];

        DateOnly[] serviceDates = [Verified, Verified.AddDays(1)];
        model.Entity<TransitDepartureDB>().HasData(
            from date in serviceDates
            from time in nonWorkingDayDepartures
            select new TransitDepartureDB
            {
                AirportCode = AirportCode.KSC,
                Route = "23",
                Stop = "Letisko",
                Direction = "Staničné námestie",
                ServiceDateLocal = date,
                DepartureTimeLocal = time,
                SourceKey = "dpmk.23",
                CheckedOn = Verified
            });
    }

    private static FlightDB BratislavaDeparture(long id, string flight, string destination, int utcHour) =>
        new()
        {
            Id = id,
            FlightNumber = flight,
            OperatingCarrier = "Wizz Air Hungary",
            OperatingAirlineId = 1,
            AirportCode = AirportCode.BTS,
            Stage = PassengerStage.Departure,
            OtherAirportIataCode = destination,
            ServiceDateLocal = new DateOnly(2026, 11, 29),
            ScheduledAtUtc = new DateTimeOffset(2026, 11, 29, utcHour, 0, 0, TimeSpan.Zero),
            ScheduleSourceKey = "bts.gates",
            ScheduleCheckedAtUtc = new DateTimeOffset(2026, 11, 28, 14, 21, 0, TimeSpan.Zero)
        };

    private static DataSourceDB Source(string key, string publisher, string title, string url, string section) =>
        new() { Key = key, Publisher = publisher, Title = title, Url = url, Section = section };

    private static AirportFactDB Fact(
        AirportCode? airport, PassengerStage stage, string key, string source, string value) =>
        new()
        {
            AirportCode = airport,
            Stage = stage,
            Key = key,
            SourceKey = source,
            ValueJson = value,
            CheckedOn = Verified,
            ReviewAfter = Verified.AddDays(30)
        };
}
