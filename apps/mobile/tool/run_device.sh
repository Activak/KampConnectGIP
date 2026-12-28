#!/usr/bin/env bash
# Kies een toestel uit `flutter devices` (USB, wireless, simulators, desktop, web) en start de app erop.
# Gebruik: tool/run_device.sh [API_URL]
set -euo pipefail
cd "$(dirname "$0")/.."

API_URL="${1:-}"

echo "Toestellen zoeken (ook draadloze, dit duurt enkele seconden)..."
DEVICES=$(flutter devices --machine 2>/dev/null | node -e "
const list = JSON.parse(require('fs').readFileSync(0, 'utf8'));
for (const d of list.filter(d => d.isSupported)) {
  const kind = d.emulator ? 'emulator/simulator' : d.targetPlatform;
  console.log(d.id + '\t' + d.name + ' (' + kind + ', ' + d.sdk + ')');
}")

if [ -z "$DEVICES" ]; then
  echo "Geen toestellen gevonden. Hangt je gsm aan de kabel, of staat draadloos debuggen aan?"
  exit 1
fi

IDS=()
LABELS=()
while IFS=$'\t' read -r id label; do
  IDS+=("$id")
  LABELS+=("$label")
done <<< "$DEVICES"

echo
PS3="Kies een toestel (nummer): "
select label in "${LABELS[@]}"; do
  if [ -n "${label:-}" ]; then
    DEVICE="${IDS[$((REPLY - 1))]}"
    break
  fi
  echo "Ongeldige keuze."
done

if [ -z "${DEVICE:-}" ]; then
  echo "Geen toestel gekozen."
  exit 1
fi

ARGS=(run -d "$DEVICE")
if [ -n "$API_URL" ]; then
  ARGS+=("--dart-define=API_URL=$API_URL")
fi

echo
echo "flutter ${ARGS[*]}"
flutter "${ARGS[@]}"
