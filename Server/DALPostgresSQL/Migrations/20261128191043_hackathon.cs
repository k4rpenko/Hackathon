using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace DALPostgresSQL.Migrations
{
    /// <inheritdoc />
    public partial class hackathon : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "HackatonTelekom");

            migrationBuilder.CreateTable(
                name: "Airports",
                schema: "HackatonTelekom",
                columns: table => new
                {
                    Code = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    Name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    City = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    TimeZoneId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Airports", x => x.Code);
                });

            migrationBuilder.CreateTable(
                name: "DataSources",
                schema: "HackatonTelekom",
                columns: table => new
                {
                    Key = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    Publisher = table.Column<string>(type: "text", nullable: false),
                    Title = table.Column<string>(type: "text", nullable: false),
                    Url = table.Column<string>(type: "text", nullable: false),
                    Section = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DataSources", x => x.Key);
                });

            migrationBuilder.CreateTable(
                name: "Users",
                schema: "HackatonTelekom",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Salt = table.Column<string>(type: "text", nullable: false),
                    PasswordHash = table.Column<string>(type: "text", nullable: false),
                    Role = table.Column<int>(type: "integer", nullable: false),
                    AvatarColor = table.Column<string>(type: "text", nullable: false),
                    AvatarLetter = table.Column<string>(type: "text", nullable: false),
                    Locale = table.Column<string>(type: "text", nullable: false),
                    IpAddress = table.Column<string>(type: "text", nullable: false),
                    UserAgent = table.Column<string>(type: "text", nullable: false),
                    Provider = table.Column<string>(type: "text", nullable: false),
                    Email = table.Column<string>(type: "text", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    IsEmailVerify = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Users", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Airlines",
                schema: "HackatonTelekom",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    IataCode = table.Column<string>(type: "character varying(2)", maxLength: 2, nullable: true),
                    IcaoCode = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: true),
                    SourceKey = table.Column<string>(type: "character varying(80)", nullable: false),
                    CheckedOn = table.Column<DateOnly>(type: "date", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Airlines", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Airlines_DataSources_SourceKey",
                        column: x => x.SourceKey,
                        principalSchema: "HackatonTelekom",
                        principalTable: "DataSources",
                        principalColumn: "Key",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AirportFacts",
                schema: "HackatonTelekom",
                columns: table => new
                {
                    Key = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    SourceKey = table.Column<string>(type: "character varying(80)", nullable: false),
                    AirportCode = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: true),
                    Stage = table.Column<string>(type: "character varying(12)", maxLength: 12, nullable: false),
                    ValueJson = table.Column<string>(type: "jsonb", nullable: false),
                    CheckedOn = table.Column<DateOnly>(type: "date", nullable: false),
                    ReviewAfter = table.Column<DateOnly>(type: "date", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AirportFacts", x => new { x.Key, x.SourceKey });
                    table.CheckConstraint("CK_AirportFacts_ReviewAfterCheck", "\"ReviewAfter\" >= \"CheckedOn\"");
                    table.ForeignKey(
                        name: "FK_AirportFacts_Airports_AirportCode",
                        column: x => x.AirportCode,
                        principalSchema: "HackatonTelekom",
                        principalTable: "Airports",
                        principalColumn: "Code",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AirportFacts_DataSources_SourceKey",
                        column: x => x.SourceKey,
                        principalSchema: "HackatonTelekom",
                        principalTable: "DataSources",
                        principalColumn: "Key",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TransitDepartures",
                schema: "HackatonTelekom",
                columns: table => new
                {
                    AirportCode = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    Route = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    Stop = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Direction = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    ServiceDateLocal = table.Column<DateOnly>(type: "date", nullable: false),
                    DepartureTimeLocal = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                    SourceKey = table.Column<string>(type: "character varying(80)", nullable: false),
                    CheckedOn = table.Column<DateOnly>(type: "date", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TransitDepartures", x => new { x.AirportCode, x.Route, x.Stop, x.Direction, x.ServiceDateLocal, x.DepartureTimeLocal, x.SourceKey });
                    table.ForeignKey(
                        name: "FK_TransitDepartures_Airports_AirportCode",
                        column: x => x.AirportCode,
                        principalSchema: "HackatonTelekom",
                        principalTable: "Airports",
                        principalColumn: "Code",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TransitDepartures_DataSources_SourceKey",
                        column: x => x.SourceKey,
                        principalSchema: "HackatonTelekom",
                        principalTable: "DataSources",
                        principalColumn: "Key",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Session",
                schema: "HackatonTelekom",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    TokenHash = table.Column<string>(type: "text", nullable: false),
                    IpAddress = table.Column<string>(type: "text", nullable: true),
                    UserAgent = table.Column<string>(type: "text", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    LastActivityAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ExpiresAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    IsRevoked = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Session", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Session_Users_UserId",
                        column: x => x.UserId,
                        principalSchema: "HackatonTelekom",
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Aircraft",
                schema: "HackatonTelekom",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Registration = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    Manufacturer = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Model = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    SerialNumber = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    ManufactureYear = table.Column<int>(type: "integer", nullable: true),
                    OwnerName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    IcaoTypeCode = table.Column<string>(type: "character varying(4)", maxLength: 4, nullable: true),
                    OperatorAirlineId = table.Column<long>(type: "bigint", nullable: true),
                    SourceKey = table.Column<string>(type: "character varying(80)", nullable: false),
                    CheckedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Aircraft", x => x.Id);
                    table.CheckConstraint("CK_Aircraft_RegistrationFormat", "\"Registration\" ~ '^[A-Z0-9]+(-[A-Z0-9]+)*$'");
                    table.ForeignKey(
                        name: "FK_Aircraft_Airlines_OperatorAirlineId",
                        column: x => x.OperatorAirlineId,
                        principalSchema: "HackatonTelekom",
                        principalTable: "Airlines",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Aircraft_DataSources_SourceKey",
                        column: x => x.SourceKey,
                        principalSchema: "HackatonTelekom",
                        principalTable: "DataSources",
                        principalColumn: "Key",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Flights",
                schema: "HackatonTelekom",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    FlightNumber = table.Column<string>(type: "character varying(12)", maxLength: 12, nullable: false),
                    OperatingCarrier = table.Column<string>(type: "text", nullable: false),
                    OperatingAirlineId = table.Column<long>(type: "bigint", nullable: true),
                    AirportCode = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    Stage = table.Column<string>(type: "character varying(12)", maxLength: 12, nullable: false),
                    OtherAirportIataCode = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    ServiceDateLocal = table.Column<DateOnly>(type: "date", nullable: false),
                    ScheduledAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ScheduleSourceKey = table.Column<string>(type: "character varying(80)", nullable: false),
                    ScheduleCheckedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Flights", x => x.Id);
                    table.CheckConstraint("CK_Flights_OtherAirportIataCode", "\"OtherAirportIataCode\" ~ '^[A-Z]{3}$' AND \"OtherAirportIataCode\" <> \"AirportCode\"");
                    table.ForeignKey(
                        name: "FK_Flights_Airlines_OperatingAirlineId",
                        column: x => x.OperatingAirlineId,
                        principalSchema: "HackatonTelekom",
                        principalTable: "Airlines",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Flights_Airports_AirportCode",
                        column: x => x.AirportCode,
                        principalSchema: "HackatonTelekom",
                        principalTable: "Airports",
                        principalColumn: "Code",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Flights_DataSources_ScheduleSourceKey",
                        column: x => x.ScheduleSourceKey,
                        principalSchema: "HackatonTelekom",
                        principalTable: "DataSources",
                        principalColumn: "Key",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FlightObservations",
                schema: "HackatonTelekom",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    FlightId = table.Column<long>(type: "bigint", nullable: false),
                    AircraftId = table.Column<long>(type: "bigint", nullable: true),
                    ReportedAircraftTypeCode = table.Column<string>(type: "character varying(4)", maxLength: 4, nullable: true),
                    SourceKey = table.Column<string>(type: "character varying(80)", nullable: false),
                    Status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    RawStatus = table.Column<string>(type: "text", nullable: true),
                    Gate = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: true),
                    ScheduledAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    EstimatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ActualAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    SourceUpdatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    RetrievedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    RefreshAfterUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FlightObservations", x => x.Id);
                    table.CheckConstraint("CK_FlightObservations_RefreshAfterRetrieval", "\"RefreshAfterUtc\" >= \"RetrievedAtUtc\"");
                    table.ForeignKey(
                        name: "FK_FlightObservations_Aircraft_AircraftId",
                        column: x => x.AircraftId,
                        principalSchema: "HackatonTelekom",
                        principalTable: "Aircraft",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FlightObservations_DataSources_SourceKey",
                        column: x => x.SourceKey,
                        principalSchema: "HackatonTelekom",
                        principalTable: "DataSources",
                        principalColumn: "Key",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FlightObservations_Flights_FlightId",
                        column: x => x.FlightId,
                        principalSchema: "HackatonTelekom",
                        principalTable: "Flights",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Aircraft_OperatorAirlineId",
                schema: "HackatonTelekom",
                table: "Aircraft",
                column: "OperatorAirlineId");

            migrationBuilder.CreateIndex(
                name: "IX_Aircraft_Registration",
                schema: "HackatonTelekom",
                table: "Aircraft",
                column: "Registration",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Aircraft_SourceKey",
                schema: "HackatonTelekom",
                table: "Aircraft",
                column: "SourceKey");

            migrationBuilder.CreateIndex(
                name: "IX_Airlines_IataCode",
                schema: "HackatonTelekom",
                table: "Airlines",
                column: "IataCode");

            migrationBuilder.CreateIndex(
                name: "IX_Airlines_IcaoCode",
                schema: "HackatonTelekom",
                table: "Airlines",
                column: "IcaoCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Airlines_SourceKey",
                schema: "HackatonTelekom",
                table: "Airlines",
                column: "SourceKey");

            migrationBuilder.CreateIndex(
                name: "IX_AirportFacts_AirportCode_Stage_Key",
                schema: "HackatonTelekom",
                table: "AirportFacts",
                columns: new[] { "AirportCode", "Stage", "Key" });

            migrationBuilder.CreateIndex(
                name: "IX_AirportFacts_SourceKey",
                schema: "HackatonTelekom",
                table: "AirportFacts",
                column: "SourceKey");

            migrationBuilder.CreateIndex(
                name: "IX_FlightObservations_AircraftId",
                schema: "HackatonTelekom",
                table: "FlightObservations",
                column: "AircraftId");

            migrationBuilder.CreateIndex(
                name: "IX_FlightObservations_FlightId_SourceKey_RetrievedAtUtc",
                schema: "HackatonTelekom",
                table: "FlightObservations",
                columns: new[] { "FlightId", "SourceKey", "RetrievedAtUtc" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FlightObservations_SourceKey",
                schema: "HackatonTelekom",
                table: "FlightObservations",
                column: "SourceKey");

            migrationBuilder.CreateIndex(
                name: "IX_Flights_AirportCode_Stage_ServiceDateLocal_FlightNumber_Oth~",
                schema: "HackatonTelekom",
                table: "Flights",
                columns: new[] { "AirportCode", "Stage", "ServiceDateLocal", "FlightNumber", "OtherAirportIataCode" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Flights_OperatingAirlineId",
                schema: "HackatonTelekom",
                table: "Flights",
                column: "OperatingAirlineId");

            migrationBuilder.CreateIndex(
                name: "IX_Flights_ScheduleSourceKey",
                schema: "HackatonTelekom",
                table: "Flights",
                column: "ScheduleSourceKey");

            migrationBuilder.CreateIndex(
                name: "IX_Session_TokenHash",
                schema: "HackatonTelekom",
                table: "Session",
                column: "TokenHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Session_UserId",
                schema: "HackatonTelekom",
                table: "Session",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_TransitDepartures_SourceKey",
                schema: "HackatonTelekom",
                table: "TransitDepartures",
                column: "SourceKey");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AirportFacts",
                schema: "HackatonTelekom");

            migrationBuilder.DropTable(
                name: "FlightObservations",
                schema: "HackatonTelekom");

            migrationBuilder.DropTable(
                name: "Session",
                schema: "HackatonTelekom");

            migrationBuilder.DropTable(
                name: "TransitDepartures",
                schema: "HackatonTelekom");

            migrationBuilder.DropTable(
                name: "Aircraft",
                schema: "HackatonTelekom");

            migrationBuilder.DropTable(
                name: "Flights",
                schema: "HackatonTelekom");

            migrationBuilder.DropTable(
                name: "Users",
                schema: "HackatonTelekom");

            migrationBuilder.DropTable(
                name: "Airlines",
                schema: "HackatonTelekom");

            migrationBuilder.DropTable(
                name: "Airports",
                schema: "HackatonTelekom");

            migrationBuilder.DropTable(
                name: "DataSources",
                schema: "HackatonTelekom");
        }
    }
}
