#!/usr/bin/env bash
# =====================================================================================
#  Zet de staging-omgeving (opnieuw) uit op de cluster van je huidige kubectl-context.
#    1. pull-secret voor ghcr.io
#    2. kubectl apply -k overlays/staging
#    3. wachten op de databases en RabbitMQ
#    4. setup-jobs (migraties, clients) opnieuw laten lopen en afwachten
#    5. de apps herstarten zodat ze het nieuwste :staging-image ophalen
# =====================================================================================
set -euo pipefail

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
OVERLAY="$ROOT/overlays/staging"
# shellcheck source=/dev/null
source "$OVERLAY/staging.env"
NS="$NAMESPACE"
K="kubectl -n $NS"

[[ -f "$OVERLAY/secrets/secrets.env" ]] || { echo "Eerst: $ROOT/scripts/init-staging.sh" >&2; exit 1; }
# shellcheck source=/dev/null
source "$OVERLAY/secrets/ghcr.env"
[[ -n "${GHCR_PULL_TOKEN:-}" ]] || { echo "Vul GHCR_PULL_TOKEN in: $OVERLAY/secrets/ghcr.env" >&2; exit 1; }

echo "▶ Cluster: $(kubectl config current-context)"
kubectl get nodes >/dev/null

kubectl create namespace "$NS" --dry-run=client -o yaml | kubectl apply -f -
$K create secret docker-registry ghcr-pull \
  --docker-server=ghcr.io \
  --docker-username="$GHCR_USERNAME" \
  --docker-password="$GHCR_PULL_TOKEN" \
  --dry-run=client -o yaml | kubectl apply -f -

# Jobs zijn onveranderlijk: verwijderen zodat ze met de nieuwe versie opnieuw draaien.
$K delete job identity-setup tenant-migrations --ignore-not-found

echo "▶ apply"
kubectl apply -k "$OVERLAY"

echo "▶ wachten op data (SQL Server, Postgres, RabbitMQ)"
for s in sqlserver postgres rabbitmq; do
  $K rollout status statefulset/$s --timeout=10m
done

echo "▶ wachten op setup-jobs"
for j in identity-setup tenant-migrations; do
  if ! $K wait --for=condition=complete job/$j --timeout=10m; then
    echo "✖ job $j mislukt. Logs:" >&2
    $K logs job/$j --tail=50 >&2 || true
    exit 1
  fi
done

echo "▶ apps herstarten (nieuwste images)"
for d in identity tenant gateway dashboard; do
  $K rollout restart deployment/$d
done
for d in identity tenant gateway dashboard; do
  $K rollout status deployment/$d --timeout=5m
done

cat <<EOF

✔ Staging draait:
   Dashboard:  https://app.$DOMAIN
   Identity:   https://auth.$DOMAIN/.well-known/openid-configuration
   Gateway:    https://api.$DOMAIN/healthz
EOF
