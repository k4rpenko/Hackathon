using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using ParsData;
using ParsData.Boards;
using ParsData.Db;
using ParsData.Infrastructure;
using ParsData.Parsers;

// Без args у builder: підкоманди (probe ...) читаємо самі, щоб конфіг-провайдер не плутав їх з ключами.
var builder = Host.CreateApplicationBuilder();

builder.Services.Configure<ParserOptions>(builder.Configuration.GetSection("Parser"));

var cs = builder.Configuration["Npgsql:ConnectionString"]
         ?? throw new InvalidOperationException("Не задано Npgsql:ConnectionString (appsettings.json або змінна Npgsql__ConnectionString)");
builder.Services.AddDbContextFactory<ParsDbContext>(o => o.UseNpgsql(cs));

builder.Services.AddHttpClient("default", (sp, c) =>
{
    var o = sp.GetRequiredService<IOptions<ParserOptions>>().Value;
    c.Timeout = TimeSpan.FromSeconds(25);
    c.DefaultRequestHeaders.UserAgent.ParseAdd(o.UserAgent);
    c.DefaultRequestHeaders.AcceptLanguage.ParseAdd("en");
}).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AutomaticDecompression = DecompressionMethods.All });

builder.Services.AddSingleton<ReferenceData>();
builder.Services.AddSingleton<AvionioBoard>();
builder.Services.AddSingleton<BtsBoard>();
builder.Services.AddSingleton<KscBoard>();
builder.Services.AddSingleton<FlightWriter>();

// По одному парсеру на таблицю (або групу таблиць):
builder.Services.AddSingleton<IParser, DataSourcesParser>();  // DataSources
builder.Services.AddSingleton<IParser, AirportsParser>();     // Airports
builder.Services.AddSingleton<IParser, AirlinesParser>();     // Airlines
builder.Services.AddSingleton<IParser, FlightsParser>();      // Flights + FlightObservations (щохвилини)
builder.Services.AddSingleton<IParser, AircraftParser>();     // Aircraft (+ прив'язка до рейсів, щохвилини)
builder.Services.AddSingleton<IParser, FactsParser>();        // AirportFacts (статичні, з перевіркою джерел)
builder.Services.AddSingleton<IParser, WeatherParser>();      // AirportFacts (METAR, щохвилини)

var cmd = Environment.GetCommandLineArgs().Skip(1).ToArray();
if (cmd.Length > 0 && cmd[0] == "probe")
{
    using var probeHost = builder.Build();
    await Probe.RunAsync(probeHost.Services, cmd);
    return;
}

builder.Services.AddHostedService<ParserRunner>();
using var host = builder.Build();

if (host.Services.GetRequiredService<IOptions<ParserOptions>>().Value.EnsureSchema)
{
    var f = host.Services.GetRequiredService<IDbContextFactory<ParsDbContext>>();
    await using var db = await f.CreateDbContextAsync();
    await db.Database.EnsureCreatedAsync();
}

await host.RunAsync();
