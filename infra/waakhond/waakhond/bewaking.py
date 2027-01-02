"""Bewaking: wekt uitgevallen pc's, stuurt meldingen naar een gsm en speelt een geluid.

Alleen rode problemen die blijven duren tellen mee, zodat een herstart geen alarm geeft.
"""
import json
import math
import os
import queue
import secrets
import shlex
import socket
import struct
import subprocess
import sys
import threading
import time
import urllib.request

from kern import HOST

CONFIG = os.path.expanduser("~/.config/waakhond.json")
DELAY = 120           # zo lang moet een probleem duren voor we iets doen
LINK_DELAY = 300      # zonder verbinding wachten we langer: internet hapert wel eens
CALM = 60             # zo lang moet het weg zijn voor we "opgelost" melden
TRIES, TRY_EVERY = 3, 300

# Het magische pakketje van Wake-on-LAN. Draait op de server of op deze machine.
MAGIC = """import socket,sys
s=socket.socket(socket.AF_INET,socket.SOCK_DGRAM)
s.setsockopt(socket.SOL_SOCKET,socket.SO_BROADCAST,1)
for m in sys.argv[1:]*3:
    for p in (7,9): s.sendto(b"\\xff"*6+bytes.fromhex(m.replace(":",""))*16,("255.255.255.255",p))"""


class Config(dict):
    """Instellingen in ~/.config/waakhond.json, alleen leesbaar voor de gebruiker zelf."""

    def __init__(self):
        super().__init__(push=True, sound=True, wake=True, quiet=[22, 8],
                         server="https://ntfy.sh", topic="", macs={}, badges=[], salt="")
        try:
            with open(CONFIG, encoding="utf-8") as f:
                self.update(json.load(f))
        except (OSError, ValueError):
            pass
        if not self["topic"]:
            # Wie de naam kent, kan meelezen. Daarom een willekeurige, zonder verwarrende tekens.
            self["topic"] = "waakhond-" + "".join(secrets.choice("abcdefghjkmnpqrstuvwxyz23456789")
                                                  for _ in range(12))
            self.save()

    def save(self):
        try:
            os.makedirs(os.path.dirname(CONFIG), exist_ok=True)
            fd = os.open(CONFIG + ".nieuw", os.O_WRONLY | os.O_CREAT | os.O_TRUNC, 0o600)
            with os.fdopen(fd, "w", encoding="utf-8") as f:
                json.dump(self, f, indent=2)
            os.replace(CONFIG + ".nieuw", CONFIG)
        except OSError:
            pass


def wake(macs, local=False):
    """Stuurt het wekpakketje, normaal via de server: die staat in hetzelfde netwerk."""
    if local:
        cmd = [sys.executable, "-c", MAGIC] + macs
    else:
        remote = "python3 -c %s %s" % (shlex.quote(MAGIC), " ".join(shlex.quote(m) for m in macs))
        custom = os.environ.get("WAAKHOND_CMD")
        cmd = shlex.split(custom) + [remote] if custom else [
            "ssh", "-T", "-o", "BatchMode=yes", "-o", "ConnectTimeout=20", HOST, remote]
    try:
        return subprocess.run(cmd, stdin=subprocess.DEVNULL, stdout=subprocess.DEVNULL,
                              stderr=subprocess.DEVNULL, timeout=45).returncode == 0
    except (OSError, subprocess.TimeoutExpired):
        return False


def same_network(ip):
    """Staat deze machine in hetzelfde netwerk als het adres?"""
    try:
        with socket.socket(socket.AF_INET, socket.SOCK_DGRAM) as s:
            s.connect((ip, 9))
            return s.getsockname()[0].rsplit(".", 1)[0] == ip.rsplit(".", 1)[0]
    except OSError:
        return False


def push(config, title, text, critical=False, tag="dog"):
    """Stuurt een melding via ntfy. Geeft None, of de fout. Kritiek is de hoogste prioriteit."""
    body = json.dumps({"topic": config["topic"], "title": title, "message": text,
                       "priority": 5 if critical else 3, "tags": [tag]}).encode()
    req = urllib.request.Request(config["server"], data=body, headers={"Content-Type": "application/json",
                                                                       "User-Agent": "waakhond/1.0"})
    try:
        with urllib.request.urlopen(req, timeout=20):
            return None
    except Exception as e:
        return str(getattr(e, "reason", "") or e)


def tune(notes, volume=0.5, freq=44100):
    """Maakt een WAV-bestand van (toonhoogte, seconden)."""
    data = bytearray()
    for hz, length in notes:
        n = int(freq * length)
        for i in range(n):
            edge = min(1, i / 400, (n - i) / 2500)          # zacht in en uit, anders tikt het
            wave = math.sin(2 * math.pi * hz * i / freq) + 0.25 * math.sin(4 * math.pi * hz * i / freq)
            v = int(26000 * volume * edge * wave) if hz else 0
            data += struct.pack("<hh", v, v)
    return b"RIFF" + struct.pack("<I", 36 + len(data)) + b"WAVEfmt " + struct.pack(
        "<IHHIIHH", 16, 1, 2, freq, freq * 4, 4, 16) + b"data" + struct.pack("<I", len(data)) + bytes(data)


TUNES = {"alarm": [(880, .16), (0, .05), (659, .16), (0, .05), (440, .34), (0, .3)] * 2,
         "goed": [(523, .13), (0, .03), (784, .3)]}


class Sound:
    def __init__(self):
        self.made = {}

    def play(self, name):
        """Geeft None, of waarom er geen geluid kwam."""
        if name not in self.made:
            self.made[name] = tune(TUNES[name])
        try:
            r = subprocess.run(["aplay", "-q", "-"], input=self.made[name], stdout=subprocess.DEVNULL,
                               stderr=subprocess.PIPE, timeout=20)
        except FileNotFoundError:
            return "aplay ontbreekt"
        except (OSError, subprocess.TimeoutExpired):
            return "het geluid bleef hangen"
        if r.returncode == 0:
            return None
        lines = r.stderr.decode("utf-8", "replace").strip().splitlines()
        return "geen geluidskaart" if any("card" in l.lower() for l in lines) else (lines or ["onbekende fout"])[-1]


def quiet_now(config, hour):
    a, b = config["quiet"]
    return a != b and (a <= hour < b if a < b else hour >= a or hour < b)


class Guard:
    def __init__(self, state, config=None):
        self.st, self.config = state, config if config is not None else Config()
        self.since, self.gone, self.told = {}, {}, {}
        self.tries, self.woken, self.outbox = {}, {}, []
        self.jobs, self.sound = queue.Queue(), Sound()
        self.push_result = self.sound_result = self.wake_result = "nog niet geprobeerd"
        self.next_push = 0

    # --- beslissen: geen netwerk, zodat het te testen valt ---

    def decide(self, now, known, nodes, online):
        """Geeft (nieuwe problemen, opgeloste problemen, te wekken nodes)."""
        serious = {k: v[1] for k, v in known.items() if v[0] == 2}
        new, fixed, rise = [], [], []
        for k, text in serious.items():
            self.gone.pop(k, None)
            first = self.since.setdefault(k, now)
            if k not in self.told and now - first >= (LINK_DELAY if k == "link" else DELAY):
                self.told[k] = text
                new.append((k, text))
        for k in list(self.since):
            if k in serious:
                continue
            if k not in self.told:
                del self.since[k]
            elif now - self.gone.setdefault(k, now) >= CALM:
                fixed.append((k, self.told.pop(k)))
                del self.since[k], self.gone[k]
                self.tries.pop(k, None)
        if self.config["wake"] and online:
            for n in nodes:
                k = "node " + n.name
                # Een pc op pauze (cordon) is meestal met opzet uit: die laten we slapen.
                if k not in serious or "SchedulingDisabled" in n.status or now - self.since[k] < DELAY:
                    continue
                count, last = self.tries.get(k, (0, -TRY_EVERY))
                if count < TRIES and now - last >= TRY_EVERY and self.config["macs"].get(n.name):
                    self.tries[k] = count + 1, now
                    rise.append((n.name, count + 1))
        return new, fixed, rise

    # --- doen ---

    def tick(self):
        with self.st.lock:
            snap, online = self.st.snap, self.st.online()
            if snap is None:
                return
            nodes, known = list(snap.nodes), dict(self.st.known or {})
            macs = {n.name: n.macs for n in nodes if n.macs}
            if any(self.config["macs"].get(k) != v for k, v in macs.items()):
                self.config["macs"].update(macs)
                self.config.save()
            new, fixed, rise = self.decide(time.monotonic(), known, nodes, online)
        for name, count in rise:
            self.do_wake(name, "poging %d van %d" % (count, TRIES))
        if any(k == "link" for k, _ in new) and self.config["wake"]:
            # De server zelf weg? Dan kunnen we hem alleen wekken als we ernaast staan.
            for n in nodes:
                if n.server and same_network(n.ip):
                    self.do_wake(n.name, "rechtstreeks", True)
        if new:
            critical = any(k == "link" or k.startswith("node ") for k, _ in new)
            self.tell("%s%d %s" % ("Kritiek: " if critical else "", len(new), "probleem" if len(new) == 1 else "problemen"),
                      [t for _, t in new], critical, "rotating_light" if critical else "warning")
        if fixed:
            self.tell("Opgelost", [t for _, t in fixed], False, "white_check_mark")
        if (new or fixed) and self.config["sound"] and not quiet_now(self.config, time.localtime().tm_hour):
            self.sound_result = self.sound.play("alarm" if new else "goed") or "werkt"
        self.flush()

    def tell(self, title, lines, critical, tag):
        if self.config["push"]:
            more = ["en nog %d andere" % (len(lines) - 6)] if len(lines) > 6 else []
            self.outbox = self.outbox[-19:] + [(title, "\n".join(lines[:6] + more), critical, tag,
                                               time.strftime("%H:%M"), time.monotonic())]

    def flush(self):
        """Verstuurt wat klaarstaat; zonder internet proberen we het elke minuut opnieuw."""
        while self.outbox and time.monotonic() >= self.next_push:
            title, text, critical, tag, when, at = self.outbox[0]
            if time.monotonic() - at > 90:
                text += "\n(gebeurde om %s)" % when
            error = push(self.config, title, text, critical, tag)
            self.push_result = "mislukt: " + error if error else "verstuurd om " + time.strftime("%H:%M")
            self.changed()
            if error:
                self.next_push = time.monotonic() + 60
                return
            self.outbox.pop(0)

    def do_wake(self, name, how, local=False):
        macs = self.config["macs"].get(name)
        if not macs:
            self.wake_result = "%s: netwerkadres nog niet bekend" % name
            return self.changed()
        good = wake(macs, local)
        self.woken[name] = time.strftime("%H:%M")
        self.wake_result = "%s gewekt om %s" % (name, self.woken[name]) if good else "%s: wekken mislukt" % name
        with self.st.lock:
            self.st.note(good, "Weksignaal naar %s (%s)%s" % (name, how, "" if good else ": mislukt"))
        self.changed()

    def changed(self):
        with self.st.lock:
            self.st.version += 1

    def toggle(self, name):
        self.config[name] = not self.config[name]
        self.config.save()
        self.changed()

    def test(self, critical=False):
        self.push_result = self.sound_result = "bezig..."
        self.changed()
        self.sound_result = self.sound.play("alarm" if critical else "goed") or "werkt"
        self.changed()
        error = push(self.config, "Kritiek: test van de waakhond", "Zo komt een kritieke melding binnen. Er is niets aan de hand.",
                     True, "rotating_light") if critical else push(
            self.config, "Test van de waakhond", "Deze gsm krijgt nu de meldingen van de cluster.")
        self.push_result = "mislukt: " + error if error else "%sverstuurd om %s" % (
            "kritieke test " if critical else "", time.strftime("%H:%M"))
        self.changed()

    def run(self):
        while not self.st.stop:
            try:
                job = self.jobs.get(timeout=5)
            except queue.Empty:
                job = self.tick
            try:
                job()
            except Exception as e:          # de bewaking mag nooit stilletjes stoppen
                with self.st.lock:
                    self.st.note(False, "Fout in de bewaking: %s" % e)
                    self.st.version += 1
                time.sleep(60)

    def start(self):
        threading.Thread(target=self.run, daemon=True).start()
