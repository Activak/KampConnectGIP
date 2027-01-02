"""Toegang tot de terminals: met een badge, of met het wachtwoord van de gebruiker.

De badgelezer gedraagt zich als een toetsenbord: hij typt razendsnel het nummer en daarna Enter.
Van een badge bewaren we alleen een hash, nooit het nummer zelf.
"""
import getpass
import hashlib
import hmac
import ipaddress
import os
import re
import secrets
import signal
import subprocess
import time

from kern import HOST

OPEN_FOR = 300        # zo lang blijft het open na de badge
IDLE = 1800           # een vergeten terminal sluit na een halfuur zonder toetsen
GAP = 0.08            # een mens typt trager dan dit, een badgelezer sneller
AZERTY = str.maketrans('&é"\'(§è!çàq', "1234567890a")


def normalise(text):
    """Maakt van wat de lezer typt een badgenummer, of None. Werkt op azerty en qwerty."""
    code = re.sub(r"[\s:]", "", text.lower().translate(AZERTY))
    # Een ingehouden toets herhaalt zich ook snel, maar dat is geen badge.
    return code if re.fullmatch(r"[0-9a-f]{6,32}", code) and len(set(code)) > 1 else None


class Access:
    def __init__(self, config):
        self.config = config
        self.until, self.who = 0, ""
        self.fails, self.blocked = 0, 0

    @property
    def badges(self):
        return self.config.setdefault("badges", [])

    def hash(self, code):
        if not self.config.get("salt"):
            self.config["salt"] = secrets.token_hex(16)
        return hashlib.pbkdf2_hmac("sha256", code.encode(), bytes.fromhex(self.config["salt"]), 60000).hex()

    def find(self, code):
        h = self.hash(code)
        return next((b for b in self.badges if hmac.compare_digest(b["hash"], h)), None)

    def tap(self, code, now):
        """Geeft de naam bij een geldige badge. Na 5 foute pogingen een minuut dicht."""
        if now < self.blocked:
            return None
        badge = self.find(code)
        if badge is None:
            self.fails += 1
            if self.fails >= 5:
                self.fails, self.blocked = 0, now + 60
            return None
        badge["used"] = time.strftime("%d/%m/%Y %H:%M")
        self.config.save()
        self.unlock(badge["name"], now)
        return badge["name"]

    def unlock(self, who, now):
        self.until, self.who, self.fails = now + OPEN_FOR, who, 0

    def lock(self):
        self.until, self.who = 0, ""

    def open(self, now):
        return now < self.until

    def add(self, code, name):
        self.badges.append({"name": name, "hash": self.hash(code), "since": time.strftime("%d/%m/%Y"), "used": ""})
        self.config.save()

    def remove(self, index):
        name = self.badges.pop(index)["name"]
        self.config.save()
        return name


# --- in tekstmodus, met het hele scherm voor de terminal ---

def child():
    """Een dochterprogramma moet weer gewoon op Ctrl+C reageren."""
    for num in (signal.SIGINT, signal.SIGQUIT, signal.SIGTSTP):
        signal.signal(num, signal.SIG_DFL)


def check_password():
    user = getpass.getuser()
    print("\n  Wachtwoord van %s op deze machine.\n" % user, flush=True)
    return subprocess.call(["su", user, "-c", "true"], preexec_fn=child) == 0


def session(cmd):
    """Draait een terminal en sluit ze als er een halfuur niets getypt is."""
    proc = subprocess.Popen(cmd, preexec_fn=child, env=dict(os.environ, WAAKHOND_TERMINAL="1"))
    start = time.time()
    while True:
        try:
            return proc.wait(20)
        except subprocess.TimeoutExpired:
            try:
                last = max(start, os.fstat(0).st_atime)
            except OSError:
                last = start
            if time.time() - last > IDLE:
                proc.terminate()
                try:
                    proc.wait(5)
                except subprocess.TimeoutExpired:
                    proc.kill()
                    proc.wait()
                print("\n  Gesloten: er is een halfuur niets getypt.")
                return 0


def own_shell():
    print("\n  Opdrachtregel van de waakhond zelf. Typ exit om terug te gaan.\n", flush=True)
    session(["bash", "-i"])


def pause(text):
    try:
        input("\n  %s\n  Druk op Enter om terug te gaan." % text)
    except (EOFError, KeyboardInterrupt):
        pass


def node_shell(node):
    """Terminal op een pc uit de cluster. Workers bereiken we via de server."""
    print("\n  Verbinden met %s. Typ exit om terug te gaan.\n" % node.name, flush=True)
    if node.server:
        if session(["ssh", "-t", HOST]) == 255:
            pause("De verbinding is verbroken of mislukt.")
        return
    try:
        ip = str(ipaddress.ip_address(node.ip))
    except ValueError:
        return pause("Het adres van deze pc is niet bekend.")
    conf = subprocess.run(["ssh", "-G", HOST], capture_output=True, text=True).stdout
    user = next((l.split(" ", 1)[1] for l in conf.splitlines() if l.startswith("user ")), getpass.getuser())
    via = ["-o", "ProxyJump=" + HOST, "-o", "StrictHostKeyChecking=accept-new", "-o", "ConnectTimeout=25"]
    goal = "%s@%s" % (user, ip)
    try:
        test = subprocess.run(["ssh"] + via + ["-o", "BatchMode=yes", goal, "true"], preexec_fn=child,
                              stdin=subprocess.DEVNULL, capture_output=True, text=True, timeout=60)
    except subprocess.TimeoutExpired:
        return pause("Deze pc antwoordt niet.")
    if test.returncode and "Permission denied" in test.stderr:
        print("  Deze pc kent de sleutel van de waakhond nog niet, dus hij vraagt het wachtwoord van %s.\n"
              "  Zal ik de sleutel erop zetten? Dan is dat de volgende keer niet meer nodig." % user)
        try:
            yes = input("  (j/n) ").strip().lower().startswith("j")
        except (EOFError, KeyboardInterrupt):
            return
        if yes:
            subprocess.call(["ssh-copy-id"] + via + [goal], preexec_fn=child)
    elif test.returncode:
        return pause("Dat lukte niet: " + ((test.stderr.strip().splitlines() or ["onbekende fout"])[-1]))
    if session(["ssh", "-t"] + via + [goal]) == 255:
        pause("De verbinding is verbroken of mislukt.")
