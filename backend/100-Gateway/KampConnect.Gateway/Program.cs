// =====================================================================================
//  KampConnect — API Gateway (YARP)
// -------------------------------------------------------------------------------------
//  Eén publieke URL voor alle API's. Elke service krijgt een prefix:
//    /identity/api/...  → Identity-service  /api/...
//    /tenant/api/...    → Tenant-service    /api/...
//  De prefix wordt eraf gehaald (PathRemovePrefix), dus de services zelf veranderen niet.
//
//  Routes en adressen staan in appsettings (sectie "ReverseProxy").
//  NIET via de gateway: /oauth2/* en /.well-known/* van Identity (issuer blijft stabiel).
//
//  De gateway valideert (nog) geen tokens: het Authorization-header gaat gewoon mee
//  en elke service valideert zelf (defense in depth).
// =====================================================================================

using KampConnect.Shared.ServiceDefaults.Cors;

var builder = WebApplication.CreateBuilder(args);

// CORS gebeurt ENKEL hier. De routes verwijderen het Origin-header richting de services,
// zodat die geen tweede Access-Control-Allow-Origin terugsturen.
builder.Services.AddKampConnectCors(builder.Configuration);

builder.Services.AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));

// Voor liveness/readiness-probes in Kubernetes.
builder.Services.AddHealthChecks();

var app = builder.Build();

app.UseCors(CorsExtension.CorsPolicy);

app.MapHealthChecks("/healthz");
app.MapReverseProxy();

app.Run();
