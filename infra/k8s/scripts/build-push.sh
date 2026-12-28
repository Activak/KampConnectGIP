#!/usr/bin/env bash
# =====================================================================================
#  Bouwt alle images voor linux/amd64 (de nodes) en pusht ze naar de registry.
#  Tags: :staging (gebruikt door de overlay) en :<git-commit> (om terug te kunnen).
#
#  Vooraf, eenmalig:  gh auth refresh -s write:packages
#                     gh auth token | docker login ghcr.io -u XVN09 --password-stdin
#
#  Gebruik:  infra/k8s/scripts/build-push.sh              # alles
#            infra/k8s/scripts/build-push.sh gateway tenant
#            infra/k8s/scripts/build-push.sh web dashboard
# =====================================================================================
set -euo pipefail

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
REPO="$(cd "$ROOT/../.." && pwd)"
# shellcheck source=/dev/null
source "$ROOT/overlays/staging/staging.env"

SHA="$(git -C "$REPO" rev-parse --short HEAD)"
[[ -n "$(git -C "$REPO" status --porcelain)" ]] && SHA="${SHA}-dirty"

build() { # naam context [extra args...]
  local name=$1 context=$2; shift 2
  local image="$REGISTRY/kampconnect-$name"
  echo "▶ $image ($SHA)"
  docker buildx build --platform linux/amd64 --push \
    -t "$image:staging" -t "$image:$SHA" \
    --label "org.opencontainers.image.source=https://github.com/XVN09/KampConnectGIP" \
    "$@" "$context"
}

B="$REPO/backend"
IDENTITY=200-Platform/210-Identity/213-Service/KampConnect.Identity.Service/KampConnect.Identity.Service.csproj
SETUP="200-Platform/210-Identity/214-Console Apps/KampConnect.Identity.ClientRegistration/KampConnect.Identity.ClientRegistration.csproj"
TENANT=200-Platform/220-Tenant/223-Service/KampConnect.Tenant.Service/KampConnect.Tenant.Service.csproj
TENANT_DATA=200-Platform/220-Tenant/221-Data/KampConnect.Tenant.Data.Context/KampConnect.Tenant.Data.Context.csproj
GATEWAY=100-Gateway/KampConnect.Gateway/KampConnect.Gateway.csproj
MESSAGING="300-Camp-Communication/320-Messaging/323-Service/KampConnect.Messaging.Service/KampConnect.Messaging.Service.csproj"
MESSAGING_DATA="300-Camp-Communication/320-Messaging/321-Data/KampConnect.Messaging.Data.Context/KampConnect.Messaging.Data.Context.csproj"
USER_SVC="200-Platform/230-User/233-Service/KampConnect.User.Service/KampConnect.User.Service.csproj"
USER_SVC_DATA="200-Platform/230-User/231-Data/KampConnect.User.Data.Context/KampConnect.User.Data.Context.csproj"
CAMP=300-Camp-Communication/310-Camp/313-Service/KampConnect.Camp.Service/KampConnect.Camp.Service.csproj
CAMP_DATA=300-Camp-Communication/310-Camp/311-Data/KampConnect.Camp.Data.Context/KampConnect.Camp.Data.Context.csproj

build_one() {
  case "$1" in
    identity)          build identity "$B" --target app --build-arg PROJECT=$IDENTITY --build-arg ASSEMBLY=KampConnect.Identity.Service ;;
    identity-setup)    build identity-setup "$B" --target app --build-arg "PROJECT=$SETUP" --build-arg ASSEMBLY=KampConnect.Identity.ClientRegistration ;;
    tenant)            build tenant "$B" --target app --build-arg PROJECT=$TENANT --build-arg ASSEMBLY=KampConnect.Tenant.Service ;;
    tenant-migrations) build tenant-migrations "$B" --target migrations --build-arg PROJECT=$TENANT \
                         --build-arg EF_PROJECT=$TENANT_DATA --build-arg EF_STARTUP=$TENANT ;;
    gateway)           build gateway "$B" --target app --build-arg PROJECT=$GATEWAY --build-arg ASSEMBLY=KampConnect.Gateway ;;
    dashboard)         build dashboard "$REPO/apps/dashboard" \
                         --build-arg "VITE_OIDC_AUTHORITY=https://auth.$DOMAIN/" \
                         --build-arg "VITE_OIDC_CLIENT_ID=kampconnect-dashboard" \
                         --build-arg "VITE_OIDC_REDIRECT_URI=https://app.$DOMAIN/signin-oidc" \
                         --build-arg "VITE_OIDC_POST_LOGOUT_REDIRECT_URI=https://app.$DOMAIN/signout-callback-oidc" \
                         --build-arg "VITE_API_URL=https://api.$DOMAIN" \
                         --build-arg "VITE_TENANT_SUBDOMAINS=true" ;;
    web)               build web "$REPO/apps/web" \
                         --build-arg "VITE_DASHBOARD_URL=https://app.$DOMAIN" ;;
    user)              build user "$B" --target app --build-arg "PROJECT=$USER_SVC" --build-arg ASSEMBLY=KampConnect.User.Service ;;
    user-migrations) build user-migrations "$B" --target migrations --build-arg "PROJECT=$USER_SVC" \
                         --build-arg "EF_PROJECT=$USER_SVC_DATA" --build-arg "EF_STARTUP=$USER_SVC" ;;
    camp)              build camp "$B" --target app --build-arg PROJECT=$CAMP --build-arg ASSEMBLY=KampConnect.Camp.Service ;;
    camp-migrations)   build camp-migrations "$B" --target migrations --build-arg PROJECT=$CAMP \
                         --build-arg EF_PROJECT=$CAMP_DATA --build-arg EF_STARTUP=$CAMP ;;
    messaging)         build messaging "$B" --target app --build-arg "PROJECT=$MESSAGING" --build-arg ASSEMBLY=KampConnect.Messaging.Service ;;
    messaging-migrations) build messaging-migrations "$B" --target migrations --build-arg "PROJECT=$MESSAGING" \
                         --build-arg "EF_PROJECT=$MESSAGING_DATA" --build-arg "EF_STARTUP=$MESSAGING" ;;
    *) echo "Onbekend image: $1" >&2; exit 1 ;;
  esac
}

TARGETS=("$@")
[[ ${#TARGETS[@]} -eq 0 ]] && TARGETS=(identity identity-setup tenant tenant-migrations gateway dashboard web user user-migrations camp camp-migrations messaging messaging-migrations)
for t in "${TARGETS[@]}"; do build_one "$t"; done

echo "✔ Klaar: ${TARGETS[*]} ($SHA)"
