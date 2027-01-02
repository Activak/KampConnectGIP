"""Laat het scherm vanzelf starten op het eerste scherm van de machine."""
import os
import pwd
import re
import shutil
import subprocess
import sys

TARGET = "/usr/local/bin/waakhond"
DROPIN = "/etc/systemd/system/getty@tty1.service.d/waakhond.conf"
SOUND = "/etc/modules-load.d/waakhond-geluid.conf"
MARK = "# waakhond: start het statusscherm op het eerste scherm"


def need_root():
    if os.geteuid() != 0:
        sys.exit("Doe dit als root. Word root met: su -")
    # "su -c" houdt het pad van de gewone gebruiker, zonder usermod en agetty.
    os.environ["PATH"] = "/usr/local/sbin:/usr/sbin:/sbin:" + os.environ.get("PATH", "/usr/bin:/bin")


def prepare_sound():
    """Zet geluid klaar. Mislukt dat, dan werkt de rest gewoon."""
    if shutil.which("aplay") is None:
        print("Geluid installeren (alsa-utils)...")
        if subprocess.call(["apt-get", "install", "-y", "alsa-utils"]) != 0:
            return print("Dat lukte niet. De waakhond blijft dan stil.")

    def card():
        try:
            with open("/proc/asound/cards") as f:
                return "no soundcards" not in f.read()
        except OSError:
            return False
    if not card() and os.uname().machine.startswith("ppc"):
        # Oude Macs laden hun geluidsdriver niet altijd vanzelf.
        subprocess.call(["modprobe", "snd-powermac"])
        if card():
            with open(SOUND, "w") as f:
                f.write("snd-powermac\n")
    if not card():
        return print("Geen geluidskaart gevonden. De waakhond blijft stil.")
    for name in ("Master", "PCM", "Speaker", "PC Speaker"):
        subprocess.call(["amixer", "-q", "sset", name, "80%", "unmute"],
                        stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
    subprocess.call(["alsactl", "store"], stderr=subprocess.DEVNULL)


def write_profile(user):
    """Start het scherm bij het inloggen op tty1. Er komt nooit een gewone opdrachtregel tevoorschijn:
    exec vervangt de shell, en Ctrl+C werkt pas weer binnen een terminal."""
    path = os.path.join(user.pw_dir, ".bash_profile")
    try:
        with open(path) as f:
            rest = f.read()
    except FileNotFoundError:
        rest = "[ -f ~/.profile ] && . ~/.profile\n"
    rest = re.sub(r"\n?%s\nif .*?\nfi\n" % re.escape(MARK), "", rest, flags=re.S)
    block = ('%s\nif [ "$(tty)" = /dev/tty1 ] && [ -x %s ]; then\n'
             "    trap '' INT QUIT TSTP\n"
             "    setterm --blank 0 --powersave off 2>/dev/null\n"
             "    exec %s\nfi\n" % (MARK, TARGET, TARGET))
    with open(path, "w") as f:
        f.write(block + rest)
    os.chown(path, user.pw_uid, user.pw_gid)


def install(args):
    need_root()
    source = os.path.abspath(sys.argv[0])
    if not os.path.isfile(source) or not source.endswith((".pyz", "/waakhond")):
        sys.exit("Installeer vanuit waakhond.pyz (maak dat met: python3 bouw.py)")
    users = [u.pw_name for u in pwd.getpwall() if 1000 <= u.pw_uid < 60000
             and os.path.exists(os.path.join(u.pw_dir, ".ssh/config"))]
    if args:
        users = args[:1]
    if len(users) != 1:
        sys.exit("Geef uw gebruikersnaam mee: python3 waakhond.pyz --install NAAM")
    try:
        user = pwd.getpwnam(users[0])
    except KeyError:
        sys.exit("Gebruiker %s bestaat niet" % users[0])
    try:
        import PIL  # noqa: F401
    except ImportError:
        print("Pillow installeren voor het grafische scherm...")
        if subprocess.call(["apt-get", "install", "-y", "python3-pil"]) != 0:
            print("Dat lukte niet. De waakhond start dan met het tekstscherm.")
    if source != TARGET:
        shutil.copyfile(source, TARGET)
    os.chmod(TARGET, 0o755)
    prepare_sound()
    # De groep video mag rechtstreeks op het beeldscherm tekenen, audio mag geluid maken.
    if subprocess.call(["usermod", "-aG", "video,audio", user.pw_name]) != 0:
        print("Let op: %s kon niet in de groepen video en audio gezet worden." % user.pw_name)
    agetty = shutil.which("agetty", path="/sbin:/usr/sbin:/bin:/usr/bin") or "/sbin/agetty"
    os.makedirs(os.path.dirname(DROPIN), exist_ok=True)
    with open(DROPIN, "w") as f:
        f.write("[Service]\nExecStart=\nExecStart=-%s --autologin %s --noclear %%I $TERM\n"
                % (agetty, user.pw_name))
    write_profile(user)
    subprocess.call(["systemctl", "daemon-reload"])
    print("Klaar. Het scherm start voortaan vanzelf, met gebruiker %s." % user.pw_name)
    print("Nu meteen starten:  systemctl restart getty@tty1")
    print("Weer uitzetten:     waakhond --uninstall")


def uninstall():
    need_root()
    for path in (DROPIN, TARGET, SOUND):
        if os.path.exists(path):
            os.remove(path)
    subprocess.call(["systemctl", "daemon-reload"])
    print("Het scherm start niet meer vanzelf.")
