using System.Text.Json;
using System.Threading.RateLimiting;
using System.Text.Json.Serialization;
using KampConnect.Camp.Data.Context.Implementation;
using KampConnect.Camp.Service.Authorization;
using KampConnect.Camp.Service.Controllers;
using KampConnect.Shared.Contracts.Authorization;
using KampConnect.Shared.ServiceDefaults.Authentication;
using KampConnect.Shared.ServiceDefaults.Cors;
using KampConnect.Shared.ServiceDefaults.Messaging;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddDbContext<KampConnectCampDbContext>(options =>
{
    options.UseNpgsql(builder.Configuration.GetConnectionString("kampconnect_camp"));
});

// Add controllers (enums als tekst zoals in de OpenAPI: concept, camp_leader, ...)
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower));
    });

// Add Data
builder.Services.AddCampData();

// Add Business
builder.Services.AddCampBusiness();

// Add authentication
builder.AddKampConnectJwtAuthentication();

builder.Services.AddKampConnectAuthorization();

builder.Services.AddCampPolicies();

// Kampcodes inwisselen: max. 10 pogingen per minuut per gebruiker (tegen het raden van codes)
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy(JoinController.JoinRateLimitPolicy, context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.User.FindFirst(KampConnectClaimTypes.Subject)?.Value ?? context.Connection.RemoteIpAddress?.ToString() ?? "anonymous",
            _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1) }));
});

builder.AddKampConnectMessaging(null, typeof(Program).Assembly);

builder.Services.AddKampConnectCors(builder.Configuration);

// Health checks voor de probes in Kubernetes (MassTransit voegt zelf een bus-check toe).
builder.Services.AddHealthChecks();

var app = builder.Build();

// Configure the HTTP request pipeline.
app.UseCors(CorsExtension.CorsPolicy);

// Geen UseHttpsRedirection: TLS stopt aan de rand (Traefik), de gateway praat via http met
// deze service. Een redirect hier zou de browser rechtstreeks naar de service sturen.

app.UseAuthentication();

app.UseAuthorization();

app.UseRateLimiter();

// Liveness: draait het proces? Zonder checks, anders herstart Kubernetes de pod
// bij elke storing van RabbitMQ of de database.
app.MapHealthChecks("/healthz/live", new HealthCheckOptions { Predicate = _ => false });
// Readiness: alle checks (o.a. de MassTransit-bus). Niet klaar = geen verkeer.
app.MapHealthChecks("/healthz/ready");
app.MapControllers();

app.Run();
