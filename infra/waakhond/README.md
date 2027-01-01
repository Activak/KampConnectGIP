# Waakhond

Statusscherm voor de staging-cluster, in KampConnect-stijl. Gemaakt voor een Power Mac G5 met Debian,
maar werkt op elke Linux-machine met een scherm en Python 3.

Het toont de nodes, problemen, diensten, websites en een logboek van alles wat uitviel en weer herstelde.
Het draait bewust **buiten** de cluster: valt de cluster uit, dan ziet u dat hier nog.

## Installeren

Nodig: een werkende `ssh cluster` zonder wachtwoord (host in `~/.ssh/config`), met `sudo kubectl` op de server.

```bash
python3 bouw.py                                     # maakt waakhond.pyz
su -c "python3 $PWD/waakhond.pyz --install $USER"   # scherm start voortaan vanzelf
su -c "systemctl restart getty@tty1"                # nu meteen starten
```

De installatie zet Pillow erop, geeft de gebruiker toegang tot het beeldscherm (groep `video`) en logt hem
op het eerste scherm automatisch in. Wie bij de machine kan, zit dus in die gebruiker.
Weer uitzetten: `su -c "waakhond --uninstall"`.

## Gebruiken

| Toets | Doet |
|---|---|
| `1` / `2` / `3` | overzicht / alle pods / alle meldingen van Kubernetes, voluit (bladeren met de pijltjes) |
| `F1`, `F2`, ... | alles over die pc: onderdelen, verbruik van het laatste uur, wat erop draait (`Esc` = terug) |
| `d` | wisselen tussen donker en licht |
| `r` | nu opnieuw meten |
| `k` | kleuren omdraaien, als ze verkeerd staan |
| `q` | stoppen |

- `waakhond --tekst`: tekstversie, bijvoorbeeld via SSH.
- `waakhond --png scherm.png`: bewaart het scherm als afbeelding. Zet er `pods`, `meldingen`, een nodenaam of `licht` achter.
- Andere SSH-host: zet `WAAKHOND_HOST`.

## Hoe het werkt

- `kern.py` houdt één SSH-verbinding open en vraagt elke 15 seconden de toestand op. Er wordt alleen gelezen
  (`kubectl get` en `kubectl top`). Temperaturen, schijven en netwerk komen uit Prometheus. Het type processor
  komt om de tien minuten uit `/proc/cpuinfo`, via `kubectl exec` in de node-exporter van elke pc.
- Diensten en pods tellen pas als probleem na twee slechte metingen na elkaar. Zo geeft een deploy geen vals alarm.
- Elke host uit de Ingresses wordt om de minuut via HTTPS bezocht. "Achter login" betekent dat Cloudflare Access
  antwoordt; dat zegt niets over de app erachter.
- `beeld.py` tekent met Pillow rechtstreeks op `/dev/fb0`, zonder desktop. Logo en lettertypes komen uit `apps/mobile/assets`.
- Het logboek staat in `~/.local/state/waakhond.log`.

Testen: `python3 -m unittest discover -s test`
