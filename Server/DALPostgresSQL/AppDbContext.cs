using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using System.Text.Json;
using Core.Entities;
using Core.Models.DataBase;

namespace DALPostgresSQL
{
    public class AppDbContext : DbContext
    {
        private readonly IConfiguration _configuration;

        public AppDbContext(DbContextOptions options) : base(options) { }

        public AppDbContext(DbContextOptions options, IConfiguration configuration) : base(options)
        {
            _configuration = configuration;
        }

        public DbSet<UserDB> Users { get; set; }
        public DbSet<SessionDB> Session { get; set; }

        public DbSet<AirportDB> Airports => Set<AirportDB>();
        public DbSet<AirlineDB> Airlines => Set<AirlineDB>();
        public DbSet<AircraftDB> Aircraft => Set<AircraftDB>();
        public DbSet<DataSourceDB> DataSources => Set<DataSourceDB>();
        public DbSet<FlightDB> Flights => Set<FlightDB>();
        public DbSet<FlightObservationDB> FlightObservations => Set<FlightObservationDB>();
        public DbSet<AirportFactDB> AirportFacts => Set<AirportFactDB>();
        public DbSet<TransitDepartureDB> TransitDepartures => Set<TransitDepartureDB>();
        
        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            if (!optionsBuilder.IsConfigured)
            {
                optionsBuilder.UseNpgsql(_configuration.GetConnectionString("DefaultConnection"));
            }
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.HasDefaultSchema("HackatonTelekom");
            AirportDataModel.Configure(modelBuilder);


            modelBuilder.Entity<SessionDB>(entity =>
            {
                entity.HasKey(x => x.Id);

                entity
                    .HasOne(x => x.User)
                    .WithMany(x => x.Sessions)
                    .HasForeignKey(x => x.UserId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasIndex(x => x.TokenHash)
                    .IsUnique();
            });
            
            
        }

    }
}