using KampConnect.Shared.Contracts.Authorization;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using KampConnect.Shared.ServiceDefaults.Authentication;
using KampConnect.Shared.ServiceDefaults.Cors;
using KampConnect.Shared.ServiceDefaults.Messaging;
using KampConnect.Tenant.Data.Context.Implentation;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddDbContext<KampConnectTenantDbContext>(options =>
{
    options.UseNpgsql(builder.Configuration.GetConnectionString("kampconnect_tenant"));
});

// Add controllers
builder.Services.AddControllers();

// Add Data
builder.Services.AddTenantData();

// Add Business 
builder.Services.AddTenantBusiness();

// Add authentication
builder.AddKampConnectJwtAuthentication();

builder.Services.AddKampConnectAuthorization();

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

// Liveness: draait het proces? Zonder checks, anders herstart Kubernetes de pod
// bij elke storing van RabbitMQ of de database.
app.MapHealthChecks("/healthz/live", new HealthCheckOptions { Predicate = _ => false });
// Readiness: alle checks (o.a. de MassTransit-bus). Niet klaar = geen verkeer.
app.MapHealthChecks("/healthz/ready");
app.MapControllers();

app.Run();
