# Waakhond

Statusscherm voor de staging-cluster, in KampConnect-stijl. Gemaakt voor een Power Mac G5 met Debian,
maar werkt op elke Linux-machine met een scherm en Python 3.

Het toont de nodes, problemen, diensten, websites en een logboek van alles wat uitviel en weer herstelde.
Valt er iets uit, dan wekt hij de pc, stuurt hij een melding naar uw gsm en speelt hij een geluid.
Het draait bewust **buiten** de cluster: valt de cluster uit, dan ziet u dat hier nog.

## Installeren

Nodig: een werkende `ssh cluster` zonder wachtwoord (host in `~/.ssh/config`), met `sudo kubectl` op de server.

```bash
python3 bouw.py                                     # maakt waakhond.pyz
su -c "python3 $PWD/waakhond.pyz --install $USER"   # scherm start voortaan vanzelf
su -c "systemctl restart getty@tty1"                # nu meteen starten
```

De installatie zet Pillow en `alsa-utils` erop, geeft de gebruiker toegang tot beeld en geluid (groepen `video` en `audio`) en logt hem
op het eerste scherm automatisch in. Dat scherm geeft geen opdrachtregel zonder badge of wachtwoord.
Weer uitzetten: `su -c "waakhond --uninstall"`.

## Gebruiken

| Toets | Doet |
|---|---|
| `1` / `2` / `3` | overzicht / alle pods / alle meldingen van Kubernetes, voluit (bladeren met de pijltjes) |
| `F1`, `F2`, ... | alles over die pc: onderdelen, verbruik van het laatste uur, wat erop draait (`Esc` = terug) |
| `4` | bewaking: `m` meldingen, `g` geluid en `a` automatisch wekken aan of uit, `t` gewone test, `c` kritieke test |
| `w` | op de pagina van een pc: die pc nu wekken |
| `5` | badges: `n` registreren, pijltjes en `x` verwijderen |
| `s` | op de pagina van een pc: terminal op die pc (met badge) |
| `f` | alleen KampConnect tonen, of alles (pods, diensten en meldingen) |
| `z` | zoeken in een lijst met pods, op naam, pc of status. Zoekt in alles, ook buiten KampConnect. `Esc` wist |
| `Enter` / `h` / `m` | in een lijst met pods: logs / herstarten / alle mislukte herstarten (met badge) |
| `d` | wisselen tussen donker en licht |
| `r` | nu opnieuw meten |
| `k` | kleuren omdraaien, als ze verkeerd staan |
| `q` | opdrachtregel van de waakhond zelf (met badge) |

- `waakhond --tekst`: tekstversie, bijvoorbeeld via SSH.
- `waakhond --png scherm.png`: bewaart het scherm als afbeelding. Zet er `pods`, `meldingen`, `bewaking`, `badges`, een nodenaam of `licht` achter.
- Andere SSH-host: zet `WAAKHOND_HOST`.

## Bewaking

- **Wat telt mee?** Alleen rode problemen die 2 minuten duren (5 minuten als de hele verbinding weg is).
  Een pc die uitvalt of een verbinding die wegvalt is kritiek en krijgt de hoogste prioriteit van ntfy.
- **Wekken:** Wake-on-LAN, hoogstens 3 keer met 5 minuten ertussen. Het signaal vertrekt vanaf de server, dus de waakhond
  hoeft niet in hetzelfde netwerk te staan. Valt de server zelf uit, dan lukt het alleen als de waakhond wel in dat netwerk staat.
  In het BIOS van elke pc moet Wake-on-LAN aanstaan.
- **Een pc met opzet uitzetten?** Doe eerst `sudo kubectl cordon <node>`, of zet automatisch wekken uit. Anders start hij weer op.
- **Meldingen** lopen via [ntfy.sh](https://ntfy.sh), een publieke dienst. De naam van het kanaal is willekeurig en werkt als wachtwoord.
  Ze staat op pagina 4 en in `~/.config/waakhond.json`, nooit in Git. Een eigen ntfy-server kan via `server` in dat bestand.
- **Geluid** zwijgt van 22 tot 8 uur (`quiet` in hetzelfde bestand).
- Alleen het grafische scherm bewaakt; `--tekst` kijkt enkel.

## Pods beheren

- **Logs:** de laatste 400 regels, met foutregels in het rood. `e` toont alleen fouten, `o` de logs van voor de laatste herstart,
  `v` volgt live. Bovenaan staat waarom een container het laatst stopte.
- **Herstarten** doet `kubectl rollout restart` op de dienst achter de pod. Losse pods en jobs herstart hij niet, want die komen niet terug.
- Het rode vak met problemen toont altijd alles, ook buiten KampConnect. Het filter verbergt dus nooit een storing.

## Badges en terminals

- **Lezer:** een USB-lezer die zich als toetsenbord gedraagt (hij typt het nummer, liefst met Enter). Azerty of qwerty maakt niet uit.
- **Registreren:** pagina 5, `n`. De eerste keer vraagt hij het wachtwoord van de gebruiker, daarna volstaat een bekende badge.
- **Openen:** een badge opent de terminals 5 minuten. Nog eens tikken doet ze op slot. Zonder badge kan het met het wachtwoord.
- **Workers** bereikt hij via de server (`ProxyJump`). Kent een worker de sleutel nog niet, dan stelt hij voor om die erop te zetten.
- Elke terminal en elke geweigerde badge komt in het logboek.
- **Hoe veilig is dit?** Het houdt nieuwsgierigen van het toetsenbord. Een nummer van een eenvoudige badge is wel te kopiëren, en wie de
  harde schijf meeneemt, heeft ook de SSH-sleutel. Geef de waakhond op de server dus liefst een eigen gebruiker met weinig rechten.

## Hoe het werkt

- `kern.py` houdt één SSH-verbinding open en vraagt elke 15 seconden de toestand op. Dat deel verandert niets aan de cluster
  (`kubectl get` en `kubectl top`). Temperaturen, schijven en netwerk komen uit Prometheus. Het type processor
  komt om de tien minuten uit `/proc/cpuinfo`, via `kubectl exec` in de node-exporter van elke pc.
- Diensten en pods tellen pas als probleem na twee slechte metingen na elkaar. Zo geeft een deploy geen vals alarm.
- Elke host uit de Ingresses wordt om de minuut via HTTPS bezocht. "Achter login" betekent dat Cloudflare Access
  antwoordt; dat zegt niets over de app erachter.
- `beeld.py` tekent met Pillow rechtstreeks op `/dev/fb0`, zonder desktop. Logo en lettertypes komen uit `apps/mobile/assets`.
- Het logboek staat in `~/.local/state/waakhond.log`.

Testen: `python3 -m unittest discover -s test`
