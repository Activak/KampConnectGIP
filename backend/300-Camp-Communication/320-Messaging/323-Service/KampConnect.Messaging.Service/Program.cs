using KampConnect.Messaging.Data.Context.Implementation;
using KampConnect.Messaging.Service.Hubs;
using KampConnect.Shared.ServiceDefaults.Authentication;
using KampConnect.Shared.ServiceDefaults.Messaging;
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
builder.AddKampConnectMessaging(typeof(Program).Assembly);

// Add SignalR
builder.Services.AddSignalR();

builder.Services.AddSingleton<IUserIdProvider, SubjectUserIdProvider>();

// Add services to the container.

builder.Services.AddControllers();

var app = builder.Build();

// Configure the HTTP request pipeline.

app.UseAuthentication();

app.UseAuthorization();

app.MapControllers();

app.MapHub<ChatHub>("/hubs/chat", options =>
{
    options.CloseOnAuthenticationExpiration = true;
});

app.Run();
