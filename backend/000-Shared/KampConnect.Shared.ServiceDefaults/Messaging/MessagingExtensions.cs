using System.Reflection;
using MassTransit;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;


namespace KampConnect.Shared.ServiceDefaults.Messaging;

public static class MessagingExtensions
{
    /// <summary>Registreert MassTransit met RabbitMQ en alle consumers uit de opgegeven assemblies.</summary>
    /// <param name="builder">De host van de service.</param>
    /// <param name="endpointPrefix">
    /// Voorvoegsel voor de queuenamen. Nodig als een andere service een consumer met dezelfde naam heeft:
    /// anders delen ze één queue en krijgt telkens maar één van beide het event.
    /// </param>
    /// <param name="consumerAssemblies">Assemblies waarin de consumers staan.</param>
    public static IHostApplicationBuilder AddKampConnectMessaging(
        this IHostApplicationBuilder builder,
        string? endpointPrefix,
        params Assembly[] consumerAssemblies)
    {
        // Zonder assembly worden er geen consumers geregistreerd; liever meteen een fout dan stil niets doen
        if (consumerAssemblies.Length == 0)
        {
            throw new ArgumentException("At least one consumer assembly is required.", nameof(consumerAssemblies));
        }

        const string MessagingConnectionName = "messaging";
        var connectionString = builder.Configuration.GetConnectionString(MessagingConnectionName);

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException($"Connection string '{MessagingConnectionName}' is not configured. Configure ConnectionStrings:messaging via user-secrets in the AppHost project.");
        }

        builder.Services.AddMassTransit(x =>
        {
            // Maar één van beide: de eerste formatter die geregistreerd wordt, wint
            if (endpointPrefix is null)
            {
                x.SetKebabCaseEndpointNameFormatter();
            }
            else
            {
                x.SetEndpointNameFormatter(new KebabCaseEndpointNameFormatter(prefix: endpointPrefix, includeNamespace: false));
            }

            foreach (var assembly in consumerAssemblies)
            {
                x.AddConsumers(assembly);
            }

            x.UsingRabbitMq((context, cfg) =>
            {
                cfg.Host(connectionString);

                // Tijdelijke fouten (bv. database even weg) opnieuw proberen; daarna naar de _error-queue
                cfg.UseMessageRetry(r => r.Intervals(TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(15)));

                cfg.ConfigureEndpoints(context);
            });
        });

        return builder; 
    }
}
