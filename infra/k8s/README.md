# Kubernetes (k3s): staging

Identity, Tenant, de YARP-gateway, het dashboard en de publieke website op de lokale k3s-cluster
(server `192.168.2.132`, amd64-workers, Traefik als ingress), publiek bereikbaar via de
Cloudflare Tunnel met het certificaat `*.staging.kampconnect.be`.

| URL | Wat |
|---|---|
| `https://staging.kampconnect.be` | Publieke website (landingspagina, `apps/web`) |
| `https://app.staging.kampconnect.be` | Dashboard |
| `https://auth.staging.kampconnect.be` | Identity: loginpagina, `/oauth2/*`, `/.well-known/*` |
| `https://api.staging.kampconnect.be` | Gateway: `/identity/api/...`, `/tenant/...` |

**Let op: dit staat op het internet.** Iedereen met de URL kan de loginpagina en de API
bereiken. Zie "Nog te doen" voor wat er vóór echte gebruikers moet gebeuren.

## Opbouw

```
browser ─https─▶ Cloudflare (TLS) ─tunnel─▶ cloudflared ─http─▶ Traefik ─http─▶ identity  (auth-host)
                                                                         ─http─▶ gateway ─▶ identity / tenant  (api-host)
                                                                         ─http─▶ dashboard (app-host)
                                                                         ─http─▶ web (staging.kampconnect.be)
```

De tunnel (namespace `cloudflared`, routes in het Cloudflare-dashboard) stuurt
`*.staging.kampconnect.be` naar Traefik op poort 80. Het kale domein `staging.kampconnect.be`
(de website) valt niet onder die wildcard en heeft een eigen tunnelroute naar dezelfde Traefik. De Ingress gebruikt daarom het
entrypoint `web`; TLS gebeurt volledig bij Cloudflare.

```
cluster/              eenmalige cluster-instellingen (Traefik vertrouwt de tunnel)
base/                 omgevingsonafhankelijk: StatefulSets (SQL Server, Postgres, RabbitMQ),
                      Deployments + Services, Jobs (migraties)
overlays/staging/     namespace, hostnamen, config, ingress, images, secrets-generators
  config/             niet-geheime instellingen per app (*.env, appsettings.Staging.json)
  secrets/            NIET in git: gemaakt door scripts/init-staging.sh
  staging.env         domein, registry en namespace voor de scripts
scripts/              init-staging.sh, build-push.sh, deploy.sh
```

Images: één generieke [backend/Dockerfile](../../backend/Dockerfile) (target `app` of `migrations`)
en [apps/dashboard/Dockerfile](../../apps/dashboard/Dockerfile) en [apps/web/Dockerfile](../../apps/web/Dockerfile).

## Eenmalig

1. **kubectl op je Mac.** Kopieer op de server `/etc/rancher/k3s/k3s.yaml` naar `~/.kube/config`
   op je Mac en vervang `https://127.0.0.1:6443` door `https://192.168.2.132:6443`.
   Test: `kubectl get nodes`. (Die file bevat een admin-sleutel: nooit committen of delen.)
2. **Traefik de tunnel laten vertrouwen** (cluster-breed, eenmalig):
   `kubectl apply -f infra/k8s/cluster/traefik-forwarded-headers.yaml`
3. **Secrets en OpenIddict-certificaten:** `infra/k8s/scripts/init-staging.sh`
4. **Pushen naar ghcr.io:**
   `gh auth refresh -s write:packages` en daarna
   `gh auth token | docker login ghcr.io -u XVN09 --password-stdin`
5. **Pullen vanuit de cluster:** maak een classic token met enkel `read:packages`
   (<https://github.com/settings/tokens/new?scopes=read:packages>) en zet het in
   `overlays/staging/secrets/ghcr.env`.

## Deployen

```bash
infra/k8s/scripts/build-push.sh            # alle images (of: build-push.sh gateway tenant)
infra/k8s/scripts/deploy.sh
```

`deploy.sh` past de overlay toe, wacht op de databases, laat de setup-jobs (EF-migraties,
OAuth-clients) opnieuw lopen en herstart de apps zodat ze het nieuwste `:staging`-image nemen.

## Nakijken en debuggen

```bash
kubectl -n kampconnect-staging get pods
kubectl -n kampconnect-staging logs deploy/identity
kubectl -n kampconnect-staging logs job/identity-setup
kubectl -n kampconnect-staging port-forward svc/rabbitmq 15672   # http://localhost:15672
```

Een eerste gebruiker: er is (nog) geen registratiepagina. Registreer via de API
(`POST https://api.staging.kampconnect.be/identity/api/account/register`, zie de
Identity-OpenAPI of Postman). De mail wordt niet verstuurd: de verificatielink staat als
`[MAIL niet verstuurd …]` in `kubectl -n kampconnect-staging logs deploy/identity`; het token
daaruit gaat naar `POST …/identity/api/account/verify-email`.

## Keuzes en waarom

- **TLS stopt bij Cloudflare.** Alles daarachter is http. Het oorspronkelijke schema komt mee
  in `X-Forwarded-Proto`: Traefik geeft het door omdat het het pod-netwerk vertrouwt
  ([cluster/traefik-forwarded-headers.yaml](cluster/traefik-forwarded-headers.yaml)), en de
  apps nemen het over via `ASPNETCORE_FORWARDEDHEADERS_ENABLED=true`. Zonder die twee weigert
  OpenIddict alle requests ("only accepts HTTPS"). Die env-var vertrouwt forwarded headers van
  iedereen: aanvaardbaar zolang de pods enkel via Traefik bereikbaar zijn (later: NetworkPolicy).
- **Tenant haalt de OIDC-metadata publiek op** (`https://auth.staging.kampconnect.be`, via
  Cloudflare). Een echt certificaat, dus geen eigen CA nodig; `RequireHttpsMetadata` blijft aan.
- **Gateway doet CORS, de services niet.** De gateway-routes verwijderen het `Origin`-header,
  zodat er nooit twee `Access-Control-Allow-Origin`-headers terugkomen.
- **Health checks:** `/healthz/live` (liveness, zonder checks) en `/healthz/ready` (readiness,
  inclusief de MassTransit-bus). Zo herstart k8s de pods niet als RabbitMQ even weg is.
- **Migraties als Job, niet bij het opstarten** van de app: veilig met meerdere replicas.

## Bekend probleem op deze cluster: AppArmor blokkeert signals

Op deze nodes (Ubuntu 26.04, kernel 7.0, containerd 2.3.7-k3s1) krijgt elke container het
profiel `cri-containerd.apparmor.d//&unconfined`, en dat blokkeert **alle signals binnen een
container**: `kill` op je eigen proces geeft `Permission denied`. Gevolgen die we zagen:
`gosu` (in de Postgres- en RabbitMQ-images) hing op 100% CPU, Postgres kon geen checkpoint
doen of stoppen, en processen sluiten niet netjes af.

Workaround: [overlays/staging/apparmor-unconfined.yaml](overlays/staging/apparmor-unconfined.yaml)
zet `appArmorProfile: Unconfined` op al onze pods. Dat is minder isolatie: oké voor deze
interne staging, niet voor productie. Testen of het probleem nog bestaat (bv. na een update
van k3s of AppArmor op de nodes):

```bash
kubectl run sigtest --rm -it --restart=Never --image=busybox -- sh -c 'sleep 30 & kill $! && echo signals OK'
```

Werkt dat zonder workaround, haal dan de patch uit de overlay. Op een node zie je de
weigeringen met `sudo dmesg | grep 'apparmor="DENIED".*signal'`.

## Nog te doen

- **Vóór echte gebruikers:** Cloudflare Access (of een IP-allowlist) voor staging, of minstens
  de registratie afschermen. Let op: Tenant moet `/.well-known/*` van de auth-host kunnen
  blijven ophalen (bypass-regel), en de browser moet de API kunnen aanroepen.
- **Rate limiting op login ziet nu één IP.** Traefik zet het IP van de cloudflared-pod achteraan
  in `X-Forwarded-For`, en ASP.NET neemt standaard de laatste waarde (`ForwardLimit = 1`).
  Alle gebruikers delen zo één limiet van 10/minuut. Oplossing: in Identity
  `ForwardedHeadersOptions` zelf instellen (bv. `ForwardLimit = 2` met het pod-netwerk als
  `KnownIPNetworks`) of `CF-Connecting-IP` gebruiken.
- Identity en de setup-job verbinden als `sa`: maak een eigen SQL-login met minder rechten.
- NetworkPolicy: enkel Traefik → identity/gateway/dashboard, enkel gateway → tenant.
- Geheimen beheren met bv. Sealed Secrets of SOPS in plaats van lokale bestanden.
- Echte mailverzending (`IIdentityMailSender`).
