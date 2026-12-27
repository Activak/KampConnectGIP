using KampConnect.Messaging.Data.Context.Implementation;
using KampConnect.Messaging.Service.Hubs;
using System.Text.Json;
using System.Text.Json.Serialization;
using KampConnect.Shared.ServiceDefaults.Authentication;
using KampConnect.Shared.ServiceDefaults.Messaging;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;


var builder = WebApplication.CreateBuilder(args);

// Add database
builder.Services.AddDbContext<KampConnectMessagingDbContext>(options =>
{
    options.UseNpgsql(builder.Configuration.GetConnectionString("kampconnect_messaging"));
});

builder.Services.AddMessagingData();

builder.Services.AddMessagingBusiness();

// Add authentication
builder.AddKampConnectJwtAuthentication();

// Add authorization
builder.Services.AddKampConnectAuthorization();

// Add messaging bus
builder.AddKampConnectMessaging("messaging", typeof(Program).Assembly);

// Add SignalR
builder.Services.AddSignalR();

builder.Services.AddSingleton<IUserIdProvider, SubjectUserIdProvider>();

// Stuurt nieuwe berichten live door, vanuit de hub én vanuit de REST-API
builder.Services.AddSingleton<ChatNotifier>();

// Add services to the container.

// Enums als tekst zoals in de OpenAPI: direct, group, announcement
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower));
    });

// Health checks voor de probes in Kubernetes (MassTransit voegt zelf een bus-check toe)
builder.Services.AddHealthChecks();

var app = builder.Build();

// Configure the HTTP request pipeline.

app.UseAuthentication();

app.UseAuthorization();

// Liveness: draait het proces? Readiness: ook de MassTransit-bus controleren
app.MapHealthChecks("/healthz/live", new HealthCheckOptions { Predicate = _ => false });
app.MapHealthChecks("/healthz/ready");

app.MapControllers();

app.MapHub<ChatHub>("/hubs/chat", options =>
{
    options.CloseOnAuthenticationExpiration = true;
});

app.Run();
