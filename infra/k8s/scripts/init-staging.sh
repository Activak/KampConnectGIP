#!/usr/bin/env bash
# =====================================================================================
#  Maakt infra/k8s/overlays/staging/secrets/ aan (staat in .gitignore):
#    secrets.env        wachtwoorden (SQL Server, Postgres, RabbitMQ, .pfx's)
#    signing.pfx        OpenIddict: ondertekent tokens
#    encryption.pfx     OpenIddict: versleutelt codes en refresh tokens
#    ghcr.env           (in te vullen) token om images van ghcr.io te pullen
#
#  Bestaande bestanden worden NIET overschreven: opnieuw draaien is veilig.
#  Iets vernieuwen? Verwijder het bestand en draai opnieuw.
# =====================================================================================
set -euo pipefail

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
OVERLAY="$ROOT/overlays/staging"
OUT="$OVERLAY/secrets"
# shellcheck source=/dev/null
source "$OVERLAY/staging.env"

if ! openssl version | grep -qE '^OpenSSL [3-9]'; then
  echo "OpenSSL 3 of nieuwer nodig (macOS: brew install openssl)." >&2
  exit 1
fi

mkdir -p "$OUT"
chmod 700 "$OUT"
cd "$OUT"

rand() { openssl rand -hex 16; }

# ---------- wachtwoorden ----------
if [[ ! -f secrets.env ]]; then
  # SQL Server eist hoofdletters, kleine letters, cijfers en een symbool.
  cat > secrets.env <<EOF
SQLSERVER_SA_PASSWORD=Kc_$(rand)_X9
POSTGRES_PASSWORD=$(rand)
RABBITMQ_PASSWORD=$(rand)
IDENTITY_SIGNING_CERT_PASSWORD=$(rand)
IDENTITY_ENCRYPTION_CERT_PASSWORD=$(rand)
EOF
  chmod 600 secrets.env
  echo "✔ secrets.env aangemaakt"
fi
# shellcheck source=/dev/null
source secrets.env

# ---------- OpenIddict-certificaten ----------
make_pfx() { # naam keyUsage wachtwoord
  local name=$1 usage=$2 password=$3
  [[ -f "$name.pfx" ]] && return
  openssl req -x509 -newkey rsa:2048 -sha256 -days 730 -nodes \
    -keyout "$name.key" -out "$name.crt" \
    -subj "/CN=KampConnect Identity ${name} (staging)" \
    -addext "keyUsage=critical,${usage}" 2>/dev/null
  openssl pkcs12 -export -inkey "$name.key" -in "$name.crt" \
    -out "$name.pfx" -passout "pass:${password}"
  rm -f "$name.key" "$name.crt"
  chmod 600 "$name.pfx"
  echo "✔ $name.pfx aangemaakt"
}
make_pfx signing digitalSignature "$IDENTITY_SIGNING_CERT_PASSWORD"
make_pfx encryption keyEncipherment "$IDENTITY_ENCRYPTION_CERT_PASSWORD"

# ---------- registry ----------
if [[ ! -f ghcr.env ]]; then
  cat > ghcr.env <<'EOF'
# Token waarmee de cluster images van ghcr.io mag PULLEN.
# Maak een "classic" personal access token met ENKEL de scope read:packages:
#   https://github.com/settings/tokens/new?scopes=read:packages
GHCR_USERNAME=XVN09
GHCR_PULL_TOKEN=
EOF
  chmod 600 ghcr.env
  echo "✔ ghcr.env aangemaakt: vul GHCR_PULL_TOKEN in"
fi

echo
echo "Klaar. Bestanden staan in: $OUT"
