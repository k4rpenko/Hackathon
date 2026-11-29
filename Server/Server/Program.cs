using System.Threading.RateLimiting;
using Application.Airport;
using Application.Auth;
using Application.Sessions;
using Core.Hash;
using Core.Interfaces;
using Core.interfaces.Services;
using DALPostgresSQL;
using Hash;
using GateGuide.Assistant;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(options =>
{
    options.UseNpgsql(builder.Configuration["Npgsql:ConnectionString"]);
});

builder.Services.AddScoped<DbContext>(sp => sp.GetRequiredService<AppDbContext>());

builder.Services.AddScoped<IAirportService, AirportService>();

builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddSingleton<ISessionToken, SessionToken >();
builder.Services.AddScoped<IArgon2Hasher, Argon2Hasher >();



builder.Services.AddOpenApi();

builder.Services.AddControllers();
builder.Services.AddAuthorization();
builder.Services.AddFlightAssistant(builder.Configuration);

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("login", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress,
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 10,
            Window = TimeSpan.FromMinutes(1)
        }));
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();



var authentication = builder.Services
    .AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme = "Session";
        options.DefaultChallengeScheme = "Session";
    })
    
    .AddScheme<
        AuthenticationSchemeOptions,
        SessionsService
    >(
        "Session",
        options => { }
    )
    
    .AddCookie("GoogleExternal");

var googleClientId = builder.Configuration["GoogleAuth:ClientId"];
var googleClientSecret = builder.Configuration["GoogleAuth:ClientSecret"];
if (!string.IsNullOrWhiteSpace(googleClientId) && !string.IsNullOrWhiteSpace(googleClientSecret))
{
    authentication.AddGoogle(options =>
    {
        options.RemoteAuthenticationTimeout = TimeSpan.FromMinutes(5);

        options.CorrelationCookie.Name = "HackatonTelekom.Google.Correlation.";
        options.CorrelationCookie.HttpOnly = true;
        options.CorrelationCookie.SecurePolicy = CookieSecurePolicy.Always;
        options.CorrelationCookie.SameSite = SameSiteMode.None;
        options.ClientId = googleClientId;
        options.ClientSecret = googleClientSecret;

        options.SignInScheme = "GoogleExternal";

        options.Scope.Add("openid");
        options.Scope.Add("profile");
        options.Scope.Add("email");

        options.ClaimActions.MapJsonKey(
            "google_sub",
            "sub"
        );

        options.ClaimActions.MapJsonKey(
            "google_picture",
            "picture"
        );

        options.ClaimActions.MapJsonKey(
            "google_given_name",
            "given_name"
        );

        options.ClaimActions.MapJsonKey(
            "google_locale",
            "locale"
        );
    });
}

var app = builder.Build();


if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();

app.MapControllers();

app.Run();
