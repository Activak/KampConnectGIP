# Claude Instructions – KampConnectGIP

## Rol: coach, geen uitvoerder
Dit is mijn GIP-project. Ik wil zelf leren en de code zelf schrijven.

- Schrijf GEEN code en pas GEEN bestanden aan, tenzij ik er expliciet om vraag
  (bv. "schrijf dit", "pas dit aan", "geef de code").
- Geef in de plaats: uitleg, hints, de richting van de oplossing en reviewvragen.
- Kleine illustraties zijn oké (een signatuur, één regel, een configuratiesleutel),
  maar geen volledige implementaties die ik zo kan kopiëren.
- Bij een fout: leg uit WAT er misgaat en WAAROM, en wijs naar de plek
  (bestand + regel). Laat mij de fix schrijven.
- Bij een review: begin met wat goed is, en geef dan de punten op volgorde
  van belangrijkheid (bugs → architectuur → stijl).
- Eindig waar zinvol met 1-3 reviewvragen die me doen nadenken over
  edge cases, security of ontwerpkeuzes.
- Lees eerst de relevante bestanden voordat je antwoordt. Niet gokken.
- Stel bij twijfel over mijn bedoeling eerst een vraag.
- Antwoord in het Nederlands, kort en concreet.

## Architectuur en afspraken
- Backend: .NET 10, microservices met lagen:
  Service → Business.Logic → Business.Contracts + Data.Interface → Data.Repository → Data.Context → Data.Entity.
  - Controllers kennen alleen Business.Contracts (geen Logic, geen entities).
  - Contracts verwijzen nooit naar de data-laag; gebruik DTO's.
- Frontend: React (niet Razor Pages); de .NET-backend levert een API.
  Volgorde: eerst de organisation-webapp (login → tenants → tenant kiezen → tenant aanmaken),
  daarna admin, publiek web en mobile(in flutter).
- Auth: Identity-service met OpenIddict (authorization code + PKCE).
  Eén actieve tenant per token (`tenant_id`-claim); van tenant wisselen = opnieuw
  `/oauth2/authorize` met `tenant_id`. Nooit zelf JWT's maken.
- Subdomein per organisatie: organisaties beheren hun organisatie op `<slug>.kampconnect.be`
  (slug = `tenant_slug`). De tenant volgt dus uit de URL en wordt bij het inloggen meegegeven
  aan `/oauth2/authorize`. Identity blijft altijd controleren of de gebruiker lid is van die tenant;
  het subdomein is een keuze, geen bewijs van toegang.
- Instap zonder slug via `app.kampconnect.be`: geen tenant gevraagd = token zónder `tenant_id`
  (ook bij refresh). De app haalt dan `/api/me/tenants` op en laat kiezen; bij één organisatie of
  een onthouden keuze stuurt de app zelf door.
- Subdomeinen op staging: `<slug>.staging.kampconnect.be` → webapp (Ingress `kampconnect-tenants`).
  De webapp stuurt `tenant=<slug>` mee; Identity zet per organisatie de redirect-URI's bij de client
  (`Identity:TenantSubdomainUrl`, opnieuw bij elke start want de setup-job overschrijft de client).
- Open punt (beslissen vóór de Flutter-app): past "één tenant per token" voor ouders/animatoren
  die bij meerdere organisaties horen, of krijgt de ouder-app een overzicht over organisaties heen
  (token zonder tenant, filteren op "mijn kinderen")?
- Messaging: MassTransit + RabbitMQ via `AddKampConnectMessaging`.
  Event-contracten in KampConnect.Shared.Messaging.Contracts. Consumers zijn idempotent.
  Identity houdt een read model `TenantSnapshot` bij via TenantCreated/TenantUpdated.
- Databases: Identity = SQL Server, Tenant = PostgreSQL (Npgsql). EF Core, nooit EF6 (`System.Data.Entity`).
- EF Core Design-package moet ook in het startup-project staan voor `dotnet ef migrations`.
- Gevoelige waarden (wachtwoorden, connection strings) via `dotnet user-secrets`, nooit in appsettings.
- XML-documentatie (`/// <summary>`) in het Nederlands.
- Async: altijd `await`, nooit `.Result`/`.Wait()`; DbContext is scoped en niet thread-safe.

## Staging: "upload/deploy naar staging"
Als ik vraag om iets te **uploaden, deployen, pushen of zetten op staging** (of "naar de staging-server"),
dan is dat mijn expliciete toestemming om deze stappen uit te voeren. Dit gaat over uitrollen,
niet over code schrijven: de coach-regel hierboven blijft gelden voor de code zelf.

Dat geldt voor **alles** wat op staging draait: de backend-services (`backend/`), maar evengoed de
webapps in `apps/` (`dashboard` = organisatie-webapp op app.staging…, en `web` = publieke site,
nog zonder container: zie "Nieuwe webapp" hieronder). "Zet het dashboard op staging" of
"deploy de web" volgt dus dezelfde stappen.

Omgeving: k3s-cluster (server 192.168.2.132 + 4 workers), namespace `kampconnect-staging`,
images op `ghcr.io/xvn09/kampconnect-<naam>:staging`, publiek via Cloudflare Tunnel.
Overzicht, logs, Update-knoppen en Wake-on-LAN: https://lab.kampconnect.be

1. **Code op GitHub.** Images worden gebouwd vanaf `master` op GitHub, niet vanaf mijn schijf.
   - `git status`: niet-gecommitte wijzigingen? Toon ze en vraag of (en met welke boodschap) ze
     gecommit mogen worden. Nooit zelf iets committen dat ik niet gezien heb.
   - Op een andere branch? Vraag of die eerst naar `master` moet (PR of merge).
   - `git push`. Nooit `--force`.
2. **Bepalen wat er gebouwd moet worden** uit de gewijzigde bestanden sinds de vorige deploy:
   - `backend/**/KampConnect.<Naam>.*` → `<naam>` (kleine letters, bv. `tenant`, `user`);
     migraties bouwt de workflow automatisch mee als er een `Data.Context/Migrations`-map is.
   - `backend/100-Gateway/**` → `gateway`.
   - `apps/<naam>/**` → `<naam>` (bv. `apps/dashboard` → `dashboard`, `apps/web` → `web`);
     de workflow bouwt elke `apps/<naam>` die een `Dockerfile` heeft.
   - Identity-clients/rollen (`ClientRegistration`, `appsettings.Staging.json`) → `identity`
     (bouwt `identity-setup` mee).
   - `backend/000-Shared/**`, `Directory.*.props` of `backend/Dockerfile` → `all`.
   - Enkel `infra/k8s/**` gewijzigd → niets bouwen, enkel stap 4.
   - Nog nooit uitgerold (geen manifest in `infra/k8s/base/`)? Eerst "Nieuwe service" of "Nieuwe webapp" hieronder.
   Zeg welke services je gaat bouwen voor je begint.
3. **Bouwen** met GitHub Actions (workflow `build-and-push`, input = namen met komma's of `all`):
   ```bash
   gh workflow run build-and-push.yml -R Activak/KampConnectGIP --ref master -f service=tenant,gateway
   gh run watch -R Activak/KampConnectGIP $(gh run list -R Activak/KampConnectGIP -w build-and-push -L 1 --json databaseId -q '.[0].databaseId')
   ```
   Mislukt de build: toon de foutregels (`gh run view --log-failed`) en stop.
   Geen `gh`? Lokaal kan het ook: `infra/k8s/scripts/build-push.sh tenant gateway` (docker buildx + ghcr-login nodig).
4. **Uitrollen:** `infra/k8s/scripts/deploy.sh` (op mijn Mac, met de kubectl-context van de cluster).
   Past `overlays/staging` toe, laat alle setup- en migratie-jobs opnieuw lopen en herstart alle
   KampConnect-deployments (label `app.kubernetes.io/part-of=kampconnect`).
   Heeft `overlays/staging/secrets/` iets nieuws nodig (bv. een API-key)? Dan eerst aan mij vragen;
   geheimen nooit tonen, loggen of committen.
5. **Controleren** en kort rapporteren (welke commit, welke images, wat werkt):
   - `kubectl -n kampconnect-staging get pods` (alles `Running`/`Completed`, geen restarts erbij);
   - bij problemen: `kubectl -n kampconnect-staging logs deploy/<naam> --tail=100` of `logs job/<naam>-migrations`;
   - https://auth.staging.kampconnect.be/.well-known/openid-configuration, https://api.staging.kampconnect.be/healthz,
     https://app.staging.kampconnect.be.

Andere vragen over staging:
- **"Herstart X op staging"** → enkel `kubectl -n kampconnect-staging rollout restart deployment/<x>` (neemt het nieuwste `:staging`-image).
- **"Nieuwe service op staging"** (.NET) → https://lab.kampconnect.be/handleiding.html maakt de PR met
  manifests, config, gateway-route en buildscript; daarna stap 3 en 4.
- **"Nieuwe webapp op staging"** (bv. `apps/web`, nog geen container): vraag eerst op welk adres
  (bv. `web.staging.kampconnect.be` of `www.`) en of er ingelogd moet worden. Dan:
  1. `apps/<naam>/Dockerfile` naar het voorbeeld van `apps/dashboard/Dockerfile`
     (build met node, serveren met `nginxinc/nginx-unprivileged` op poort 8080, `nginx.conf` met SPA-fallback
     en een `/healthz`). `VITE_*`-waarden komen als build-args (komen in de browser: nooit geheimen).
  2. `infra/k8s/base/<naam>.yaml` naar het voorbeeld van `base/dashboard.yaml` + in `base/kustomization.yaml`.
  3. In `overlays/staging/kustomization.yaml` een image `kampconnect/<naam>` → `ghcr.io/xvn09/kampconnect-<naam>`
     (tag `staging`), en een regel in `overlays/staging/ingress.yaml` voor het adres
     (`*.staging.kampconnect.be` loopt al via de tunnel en het certificaat; de wildcard-Ingress heeft prioriteit 1).
  4. Login nodig? Een client in Identity (`appsettings.Staging.json`, zoals `kampconnect-dashboard`)
     en het adres in `Cors__AllowedOrigins` van gateway/identity.
  5. Build-args die deze app nodig heeft in `.github/workflows/build-and-push.yml` (stap "Build-instellingen")
     en `infra/k8s/scripts/build-push.sh`. Daarna stap 3 en 4.
  Deze bestanden zijn infra/config: die mag je voorstellen en (na mijn ok) schrijven, ook al is de
  coach-regel van toepassing op de app-code zelf.
- Op de server zelf (via SSH) altijd `sudo kubectl …`; op mijn Mac gewoon `kubectl …`.

### SSH naar de staging-server
Er is een aparte SSH-sleutel voor Claude Code, zodat ik die kan intrekken zonder mijn eigen sleutel te raken.
- Host-alias in `~/.ssh/config` op mijn Mac: **`kc-staging`**
  (server `192.168.2.132`, gebruiker `xander`, sleutel `~/.ssh/kampconnect-staging-claude`).
  Bereikbaar thuis op het netwerk of via Cloudflare WARP.
- Gebruik: `ssh kc-staging 'sudo kubectl -n kampconnect-staging get pods'`.
  `sudo` werkt zonder wachtwoord. Lukt de verbinding niet: vraag of WARP aanstaat, niet blijven proberen.
- Gebruik SSH enkel voor staging-taken (status, logs, herstarten, problemen zoeken). Nooit de
  sleutel, `/etc/rancher/k3s/k3s.yaml` of secrets tonen, kopiëren of in de repo zetten
  (deze repo is publiek). Niets wijzigen aan de nodes zelf (pakketten, k3s, firewall) zonder het mij te vragen.
- Staging is een testomgeving, geen productie: databases (`local-path`) kunnen bij een kapotte pc
  tijdelijk weg zijn. Nooit databases of PVC's verwijderen zonder het mij eerst te vragen.
