# syntax=docker/dockerfile:1
# =====================================================================================
#  Eén Dockerfile voor alle .NET-projecten van KampConnect.
#  Build context = backend/ (nodig voor 000-Shared en Directory.*.props).
#
#  App-image (target "app"):
#    docker buildx build --platform linux/amd64 --target app \
#      --build-arg PROJECT=200-Platform/220-Tenant/223-Service/KampConnect.Tenant.Service/KampConnect.Tenant.Service.csproj \
#      --build-arg ASSEMBLY=KampConnect.Tenant.Service -t kampconnect-tenant backend
#
#  EF Core-migratiebundle (target "migrations"):
#    --build-arg EF_PROJECT=<pad naar Data.Context.csproj> --build-arg EF_STARTUP=<pad naar Service.csproj>
#
#  De build-stages draaien op het platform van je eigen machine ($BUILDPLATFORM) en
#  cross-compileren naar het doelplatform: geen trage emulatie op Apple Silicon.
# =====================================================================================

ARG DOTNET_VERSION=10.0

# ---------- build: restore + publish ----------
FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:${DOTNET_VERSION} AS build
ARG PROJECT
ARG TARGETARCH
WORKDIR /src
COPY . .
RUN test -n "$PROJECT" || (echo "Build-arg PROJECT ontbreekt" && exit 1)
RUN dotnet publish "$PROJECT" -c Release -a "$TARGETARCH" -o /out /p:UseAppHost=false

# ---------- app: runtime-image ----------
FROM mcr.microsoft.com/dotnet/aspnet:${DOTNET_VERSION} AS app
ARG ASSEMBLY
ENV APP_ASSEMBLY=${ASSEMBLY}.dll
WORKDIR /app
COPY --from=build /out .
# Niet als root draaien (gebruiker "app" bestaat al in het image). Poort: 8080.
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["sh", "-c", "exec dotnet \"$APP_ASSEMBLY\""]

# ---------- efbundle: EF Core-migraties als één uitvoerbaar bestand ----------
FROM build AS efbundle
ARG EF_PROJECT
ARG EF_STARTUP
ARG TARGETARCH
RUN dotnet tool install --global dotnet-ef --version 10.0.14
ENV PATH="${PATH}:/root/.dotnet/tools"
# Bij het bouwen start EF de host van het startup-project; die eist deze connection strings.
# Dummywaarden volstaan: er wordt niet verbonden. De echte komt bij het uitvoeren (--connection).
RUN ConnectionStrings__messaging="amqp://build:build@localhost:5672" \
    ConnectionStrings__kampconnect_tenant="Host=localhost;Database=build" \
    ConnectionStrings__IdentityDb="Server=localhost;Database=build" \
    dotnet ef migrations bundle \
      --project "$EF_PROJECT" --startup-project "$EF_STARTUP" \
      --target-runtime "linux-$([ "$TARGETARCH" = "amd64" ] && echo x64 || echo "$TARGETARCH")" \
      --configuration Release --output /out/efbundle --force

# ---------- migrations: runtime-image met enkel de bundle ----------
FROM mcr.microsoft.com/dotnet/aspnet:${DOTNET_VERSION} AS migrations
WORKDIR /app
COPY --from=efbundle /out/efbundle ./efbundle
USER $APP_UID
# Gebruik: efbundle --connection "<connection string>"
ENTRYPOINT ["/app/efbundle"]
