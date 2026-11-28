using Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace DALPostgresSQL;

internal static class AirportDataModel
{
    public static void Configure(ModelBuilder model)
    {
        model.Entity<AirportDB>(entity =>
        {
            entity.HasKey(item => item.Code);
            entity.Property(item => item.Code).HasConversion<string>().HasMaxLength(3);
            entity.Property(item => item.Name).HasMaxLength(150);
            entity.Property(item => item.City).HasMaxLength(100);
            entity.Property(item => item.TimeZoneId).HasMaxLength(64);
        });

        model.Entity<DataSourceDB>(entity =>
        {
            entity.HasKey(item => item.Key);
            entity.Property(item => item.Key).HasMaxLength(80);
        });

        model.Entity<AirlineDB>(entity =>
        {
            entity.Property(item => item.Name).HasMaxLength(150);
            entity.Property(item => item.IataCode).HasMaxLength(2);
            entity.Property(item => item.IcaoCode).HasMaxLength(3);
            entity.HasIndex(item => item.IataCode);
            entity.HasIndex(item => item.IcaoCode).IsUnique();
            entity.HasOne<DataSourceDB>().WithMany().HasForeignKey(item => item.SourceKey).OnDelete(DeleteBehavior.Restrict);
        });

        model.Entity<AircraftDB>(entity =>
        {
            entity.ToTable(table => table.HasCheckConstraint(
                "CK_Aircraft_RegistrationFormat", "\"Registration\" ~ '^[A-Z0-9]+(-[A-Z0-9]+)*$'"));
            entity.Property(item => item.Registration).HasMaxLength(16);
            entity.Property(item => item.Manufacturer).HasMaxLength(100);
            entity.Property(item => item.Model).HasMaxLength(100);
            entity.Property(item => item.SerialNumber).HasMaxLength(50);
            entity.Property(item => item.OwnerName).HasMaxLength(200);
            entity.Property(item => item.IcaoTypeCode).HasMaxLength(4);
            entity.HasIndex(item => item.Registration).IsUnique();
            entity.HasOne<AirlineDB>().WithMany().HasForeignKey(item => item.OperatorAirlineId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<DataSourceDB>().WithMany().HasForeignKey(item => item.SourceKey).OnDelete(DeleteBehavior.Restrict);
        });

        model.Entity<FlightDB>(entity =>
        {
            entity.ToTable(table => table.HasCheckConstraint(
                "CK_Flights_OtherAirportIataCode",
                "\"OtherAirportIataCode\" ~ '^[A-Z]{3}$' AND \"OtherAirportIataCode\" <> \"AirportCode\""));
            entity.Property(item => item.FlightNumber).HasMaxLength(12);
            entity.HasOne<AirlineDB>().WithMany().HasForeignKey(item => item.OperatingAirlineId).OnDelete(DeleteBehavior.Restrict);
            entity.Property(item => item.AirportCode).HasConversion<string>().HasMaxLength(3);
            entity.Property(item => item.Stage).HasConversion<string>().HasMaxLength(12);
            entity.Property(item => item.OtherAirportIataCode).HasMaxLength(3);
            entity.HasOne<AirportDB>().WithMany().HasForeignKey(item => item.AirportCode).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<DataSourceDB>().WithMany().HasForeignKey(item => item.ScheduleSourceKey).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(item => new
            {
                item.AirportCode, item.Stage, item.ServiceDateLocal, item.FlightNumber, item.OtherAirportIataCode
            }).IsUnique();
        });

        model.Entity<FlightObservationDB>(entity =>
        {
            entity.ToTable(table => table.HasCheckConstraint(
                "CK_FlightObservations_RefreshAfterRetrieval", "\"RefreshAfterUtc\" >= \"RetrievedAtUtc\""));
            entity.Property(item => item.Status).HasConversion<string>().HasMaxLength(16);
            entity.Property(item => item.Gate).HasMaxLength(24);
            entity.Property(item => item.ReportedAircraftTypeCode).HasMaxLength(4);
            entity.HasOne<AircraftDB>().WithMany().HasForeignKey(item => item.AircraftId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<FlightDB>().WithMany().HasForeignKey(item => item.FlightId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<DataSourceDB>().WithMany().HasForeignKey(item => item.SourceKey).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(item => new { item.FlightId, item.SourceKey, item.RetrievedAtUtc }).IsUnique();
        });

        model.Entity<AirportFactDB>(entity =>
        {
            entity.ToTable(table => table.HasCheckConstraint(
                "CK_AirportFacts_ReviewAfterCheck", "\"ReviewAfter\" >= \"CheckedOn\""));
            entity.HasKey(item => new { item.Key, item.SourceKey });
            entity.Property(item => item.Key).HasMaxLength(120);
            entity.Property(item => item.AirportCode).HasConversion<string>().HasMaxLength(3);
            entity.Property(item => item.Stage).HasConversion<string>().HasMaxLength(12);
            entity.Property(item => item.ValueJson).HasColumnType("jsonb");
            entity.HasOne<AirportDB>().WithMany().HasForeignKey(item => item.AirportCode).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<DataSourceDB>().WithMany().HasForeignKey(item => item.SourceKey).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(item => new { item.AirportCode, item.Stage, item.Key });
        });

        model.Entity<TransitDepartureDB>(entity =>
        {
            entity.HasKey(item => new
            {
                item.AirportCode, item.Route, item.Stop, item.Direction,
                item.ServiceDateLocal, item.DepartureTimeLocal, item.SourceKey
            });
            entity.Property(item => item.AirportCode).HasConversion<string>().HasMaxLength(3);
            entity.Property(item => item.Route).HasMaxLength(16);
            entity.Property(item => item.Stop).HasMaxLength(100);
            entity.Property(item => item.Direction).HasMaxLength(100);
            entity.HasOne<AirportDB>().WithMany().HasForeignKey(item => item.AirportCode).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<DataSourceDB>().WithMany().HasForeignKey(item => item.SourceKey).OnDelete(DeleteBehavior.Restrict);
        });

        AirportDataSeed.Configure(model);
    }
}
