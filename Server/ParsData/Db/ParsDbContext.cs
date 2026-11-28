using Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace ParsData.Db;

/// <summary>
/// Контекст лише для парсерів. Якщо ці DbSet-и вже є у вашому AppDbContext (DALPostgresSQL) —
/// назви таблиць нижче мають збігатись (Airports, Airlines, Aircraft, Flights, ...).
/// </summary>
public sealed class ParsDbContext(DbContextOptions<ParsDbContext> options) : DbContext(options)
{
    public DbSet<AirportDB> Airports => Set<AirportDB>();
    public DbSet<AirlineDB> Airlines => Set<AirlineDB>();
    public DbSet<AircraftDB> Aircraft => Set<AircraftDB>();
    public DbSet<FlightDB> Flights => Set<FlightDB>();
    public DbSet<FlightObservationDB> FlightObservations => Set<FlightObservationDB>();
    public DbSet<AirportFactDB> AirportFacts => Set<AirportFactDB>();
    public DbSet<DataSourceDB> DataSources => Set<DataSourceDB>();


protected override void OnModelCreating(ModelBuilder b)
{
    b.HasDefaultSchema("HackatonTelekom");

    // Airports
    b.Entity<AirportDB>(e =>
    {
        e.ToTable("Airports");
        e.HasKey(x => x.Code);

        e.Property(x => x.Code)
            .HasConversion<string>()
            .ValueGeneratedNever();
    });

    // Airlines
    b.Entity<AirlineDB>(e =>
    {
        e.ToTable("Airlines");

        e.HasIndex(x => x.IcaoCode);
        e.HasIndex(x => x.IataCode);
    });

    // Aircraft
    b.Entity<AircraftDB>(e =>
    {
        e.ToTable("Aircraft");

        e.HasIndex(x => x.Registration)
            .IsUnique();
    });

    // Flights
    b.Entity<FlightDB>(e =>
    {
        e.ToTable("Flights");

        e.Property(x => x.AirportCode)
            .HasConversion<string>();

        e.Property(x => x.Stage)
            .HasConversion<string>();

        e.HasIndex(x => new
        {
            x.AirportCode,
            x.Stage,
            x.FlightNumber,
            x.ServiceDateLocal
        }).IsUnique();

        e.HasIndex(x => x.ScheduledAtUtc);
    });

    // Flight Observations

    b.Entity<FlightObservationDB>(e =>
    {
        e.ToTable("FlightObservations");

        e.Property(x => x.Status)
            .HasConversion<string>();

        e.HasIndex(x => new
        {
            x.FlightId,
            x.SourceKey,
            x.RetrievedAtUtc
        });
    });


    // Airport Facts
    b.Entity<AirportFactDB>(e =>
    {
        e.ToTable("AirportFacts");
        e.HasKey(x => x.Key);

        e.Property(x => x.AirportCode)
            .HasConversion<string>();

        e.Property(x => x.Stage)
            .HasConversion<string>();

        e.Property(x => x.ValueJson)
            .HasColumnType("jsonb");
    });

    // Data Sources
    b.Entity<DataSourceDB>(e =>
    {
        e.ToTable("DataSources");
        e.HasKey(x => x.Key);
    });

}

}
