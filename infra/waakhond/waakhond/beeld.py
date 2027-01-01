"""Grafisch scherm in KampConnect-stijl, rechtstreeks op de framebuffer.

Er is geen desktop of X nodig: Pillow tekent een beeld en dat gaat naar /dev/fb0.
Er wordt alleen hertekend als er iets verandert, zodat een oude machine rustig blijft.
"""
import fcntl
import io
import os
import pkgutil
import select
import signal
import struct
import sys
import termios
import time
import tty

from PIL import Image, ImageChops, ImageDraw, ImageFont

from kern import own_status, summary

# Kleuren uit apps/web/src/styles/tokens.css
BG, BG2, LINE, SURFACE = "#f6f8f5", "#eef1ec", "#e5ebe2", "#ffffff"
INK, INK2, INK3 = "#1b231f", "#525c56", "#6c7771"   # INK3 iets donkerder: leesbaar van ver
BRAND, BRAND_DARK, BRAND_SOFT = "#409070", "#27634b", "#d7ebe0"
AMBER, AMBER_DARK, AMBER_SOFT = "#d9a039", "#7d5510", "#f1e2c4"
ROSE, ROSE_DARK, ROSE_SOFT = "#de5969", "#b32f40", "#f6dadd"
LEVEL = ((BRAND, BRAND_DARK, BRAND_SOFT), (AMBER, AMBER_DARK, AMBER_SOFT),
         (ROSE, ROSE_DARK, ROSE_SOFT))

FONTS = {"kop": "BricolageGrotesque-Bold.ttf", "gewoon": "PlusJakartaSans-Regular.ttf",
         "medium": "PlusJakartaSans-Medium.ttf", "half": "PlusJakartaSans-SemiBold.ttf"}
DAYS = ("maandag", "dinsdag", "woensdag", "donderdag", "vrijdag", "zaterdag", "zondag")
MONTHS = ("januari", "februari", "maart", "april", "mei", "juni", "juli", "augustus",
          "september", "oktober", "november", "december")


def asset(name):
    """Haalt een bestand uit waakhond.pyz, of uit de repo als we daaruit draaien."""
    try:
        data = pkgutil.get_data("middelen", name)
        if data:
            return data
    except (OSError, ImportError):
        pass
    here = os.path.dirname(os.path.abspath(__file__))
    sub = "images" if name.endswith(".png") else "fonts"
    with open(os.path.join(here, "../../../apps/mobile/assets", sub, name), "rb") as f:
        return f.read()


class Painter:
    def __init__(self, width, height):
        self.W, self.H = width, height
        self.k = min(width / 1920, height / 1200)
        self.files = {k: asset(v) for k, v in FONTS.items()}
        self.fonts, self.masks = {}, {}
        logo = Image.open(io.BytesIO(asset("logo_wide.png"))).convert("RGBA")
        logo = logo.crop(logo.getchannel("A").getbbox())
        h = self.s(92)
        self.logo = logo.resize((round(logo.width * h / logo.height), h), Image.LANCZOS)
        self.top = 0

    def s(self, v):
        return round(v * self.k)

    def font(self, kind, size):
        key = kind, size
        if key not in self.fonts:
            self.fonts[key] = ImageFont.truetype(io.BytesIO(self.files[kind]), max(9, self.s(size)))
        return self.fonts[key]

    def text(self, x, y, text, size, color=INK, kind="gewoon", width=None, align="l"):
        """Tekst met y als midden van de regel. Geeft de breedte terug."""
        f, text = self.font(kind, size), str(text)
        if width is not None and f.getlength(text) > width:
            lo, hi = 0, len(text)
            while lo < hi:
                mid = (lo + hi + 1) // 2
                if f.getlength(text[:mid] + "\u2026") <= width:
                    lo = mid
                else:
                    hi = mid - 1
            text = text[:lo].rstrip() + "\u2026"
        # Vaste basislijn, anders verspringen regels met en zonder staartletters.
        self.d.text((x, y + self.s(size) * 0.36), text, fill=color, font=f, anchor=align + "s")
        return f.getlength(text)

    def rrect(self, x, y, w, h, r, color):
        x, y, w, h = round(x), round(y), round(w), round(h)
        if w < 1 or h < 1:
            return
        r = min(r, w // 2, h // 2)
        key = w, h, r
        if key not in self.masks:
            if len(self.masks) > 300:
                self.masks.clear()
            # Alleen de hoeken worden in het groot getekend: snel en toch glad.
            m = Image.new("L", (w, h), 255)
            if r:
                c = Image.new("L", (r * 4, r * 4), 0)
                ImageDraw.Draw(c).ellipse((0, 0, r * 8 - 1, r * 8 - 1), fill=255)
                c = c.resize((r, r), Image.BOX)
                for px, py, op in ((0, 0, None), (w - r, 0, Image.FLIP_LEFT_RIGHT),
                                   (0, h - r, Image.FLIP_TOP_BOTTOM), (w - r, h - r, Image.ROTATE_180)):
                    m.paste(c if op is None else c.transpose(op), (px, py))
            self.masks[key] = m
        self.im.paste(color, (x, y, x + w, y + h), self.masks[key])

    def card(self, x, y, w, h, color=SURFACE, edge=LINE):
        r = self.s(20)
        self.rrect(x, y, w, h, r, edge)
        self.rrect(x + 1, y + 1, w - 2, h - 2, r - 1, color)

    def dot(self, x, y, level):
        d = self.s(12)
        self.rrect(x, y - d / 2, d, d, d // 2, LEVEL[level][0])

    def chip(self, right, y, text, level, size=17):
        f = self.font("half", size)
        w, h = f.getlength(text) + self.s(size * 1.3), self.s(size * 1.8)
        self.rrect(right - w, y - h / 2, w, h, h // 2, LEVEL[level][2])
        self.text(right - w / 2, y, text, size, LEVEL[level][1], "half", align="m")
        return w

    def bar(self, x, y, w, label, value):
        s = self.s
        self.text(x, y, label, 17, INK2)
        if value is None:
            self.text(x + w, y, "onbekend", 17, INK3, align="r")
        else:
            self.text(x + w, y, "%d%%" % value, 17, INK, "half", align="r")
        h = s(10)
        self.rrect(x, y + s(17), w, h, h // 2, BG2)
        if value:
            level = 2 if value >= 90 else 1 if value >= 75 else 0
            self.rrect(x, y + s(17), max(h, w * min(value, 100) / 100), h, h // 2, LEVEL[level][0])

    def title(self, x, y, text, extra="", width=None):
        w = self.text(x, y, text, 24, INK, "kop")
        if extra:
            self.text(x + w + self.s(12), y, extra, 18, INK3, width=width)

    def paint(self, st, view=1):
        s = self.s
        self.im = Image.new("RGB", (self.W, self.H), BG)
        self.d = ImageDraw.Draw(self.im)
        m = s(32)
        level, title, probs = summary(st)
        self.im.paste(self.logo, (m, s(28)), self.logo)
        x = m + self.logo.width + s(36)
        self.d.line((x, s(36), x, s(112)), fill="#d6dcd4", width=max(1, s(2)))
        self.text(x + s(36), s(58), "Waakhond", 42, INK, "kop")
        nodes = st.snap.nodes if st.snap else []
        self.text(x + s(36), s(99), "%d van %d nodes online" % (sum(n.ok for n in nodes), len(nodes))
                  if nodes else "Wachten op de cluster", 20, INK2)
        now = time.localtime()
        self.text(self.W - m, s(58), time.strftime("%H:%M", now), 54, INK, "kop", align="r")
        self.text(self.W - m, s(102), "%s %d %s" % (DAYS[now.tm_wday], now.tm_mday, MONTHS[now.tm_mon - 1]),
                  20, INK2, align="r")
        cw = self.font("half", 28).getlength(title) + s(84)
        cx, ch = self.W - m - s(300) - cw, s(60)
        self.rrect(cx, s(75) - ch / 2, cw, ch, ch // 2, LEVEL[level][1])
        self.text(cx + cw / 2, s(75), title, 28, "#ffffff", "half", align="m")

        top, bottom = s(144), self.H - s(64)
        if view == 2:
            self.pods(st, m, top, self.W - 2 * m, bottom - top)
        else:
            self.overview(st, nodes, probs, m, top, self.W - 2 * m, bottom)
        foot = own_status()
        if st.seen:
            ago = time.time() - (time.monotonic() - st.seen)
            foot += "      Laatste meting %s" % time.strftime("%H:%M:%S", time.localtime(ago))
        self.text(m, self.H - s(32), foot, 17, INK3, width=self.W * 0.62)
        self.text(self.W - m, self.H - s(32), "1 overzicht      2 pods      r vernieuwen      q stoppen",
                  17, INK3, align="r")
        return self.im

    def overview(self, st, nodes, probs, x0, y, width, bottom):
        s, gap = self.s, self.s(16)
        cols = min(max(len(nodes), 4), 6)
        cw, ch = (width - gap * (cols - 1)) / cols, s(212)
        for i, n in enumerate(nodes[:12]):
            self.node(n, x0 + (i % cols) * (cw + gap), y + (i // cols) * (ch + gap), cw, ch)
        y += max(1, -(-len(nodes[:12]) // cols)) * (ch + gap)

        if not probs:
            h = s(64)
            calm = st.online()
            self.card(x0, y, width, h, "#eef6f1" if calm else SURFACE, BRAND_SOFT if calm else LINE)
            self.dot(x0 + s(24), y + h / 2, 0 if calm else 1)
            self.text(x0 + s(48), y + h / 2, "Geen problemen. Alles draait zoals het hoort." if calm
                      else "Verbinding maken met de cluster\u2026", 20, BRAND_DARK if calm else INK2, "medium")
        else:
            two = len(probs) > 1
            show = probs if len(probs) <= 8 else probs[:7]
            rows = -(-len(probs[:8]) // 2) if two else 1
            h = s(36) + rows * s(38)
            worst = probs[0][0]
            self.card(x0, y, width, h, "#fcf1f2" if worst == 2 else "#fbf5e9", LEVEL[worst][2])
            half = width / 2 if two else width
            spots = [(x0 + s(24) + (i % 2) * half, y + s(18) + (i // 2) * s(38) + s(19)) for i in range(8)]
            for (px, py), (lv, text) in zip(spots, show):
                self.dot(px, py, lv)
                self.text(px + s(24), py, text, 20, INK, "medium", width=half - s(60))
            if len(probs) > 8:
                self.text(spots[7][0] + s(24), spots[7][1], "en nog %d andere" % (len(probs) - 7), 20, INK2)
        y += h + gap

        room = bottom - y
        a, b = round(width * 0.44), round(width * 0.27)
        self.work(st, x0, y, a, room)
        self.sites(st, x0 + a + gap, y, b, room)
        c = width - a - b - 2 * gap
        events = (st.snap.events[::-1] if st.snap else [])[:4]
        eh = s(76) + len(events) * s(54) if events else 0
        if eh > room / 2:
            eh = 0
        self.logbook(st, x0 + a + b + 2 * gap, y, c, room - (eh + gap if eh else 0))
        if eh:
            self.events(events, x0 + a + b + 2 * gap, bottom - eh, c, eh)

    def node(self, n, x, y, w, h):
        s, p = self.s, self.s(22)
        self.card(x, y, w, h, SURFACE if n.ok else "#fcf1f2", LINE if n.ok else ROSE_SOFT)
        paused = n.ok and n.status != "Ready"
        cw = self.chip(x + w - p, y + s(36), "Pauze" if paused else "Aan" if n.ok else "Uit",
                       1 if paused else 0 if n.ok else 2)
        self.text(x + p, y + s(36), n.name, 21, INK, "half", width=w - 2 * p - cw - s(10))
        self.text(x + p, y + s(70), "%s, %d %s" % ("server" if n.server else "worker", n.pods,
                                                  "pod" if n.pods == 1 else "pods"), 18, INK2)
        if n.temp is not None:
            self.text(x + w - p, y + s(70), "%d \u00b0C" % n.temp, 18,
                      LEVEL[2 if n.temp >= 85 else 1][1] if n.temp >= 70 else INK2, "half", align="r")
        if not n.ok:
            self.text(x + p, y + s(122), "Geen contact", 20, ROSE_DARK, "half")
            self.text(x + p, y + s(154), n.ip, 18, INK2)
            return
        self.bar(x + p, y + s(108), w - 2 * p, "Processor", n.cpu)
        self.bar(x + p, y + s(160), w - 2 * p, "Geheugen", n.mem)

    def work(self, st, x, y, w, h):
        s, p = self.s, self.s(24)
        self.card(x, y, w, h)
        work = st.snap.work if st.snap else []
        self.title(x + p, y + s(38), "Diensten", "%d van %d draaien" % (
            sum(k[2] >= k[3] for k in work), len(work)) if work else "")
        groups = {}
        for ns, name, have, want in work:
            groups.setdefault(ns, []).append((name, have, want))
        order = sorted(groups, key=lambda n: (not n.startswith("kampconnect"), n))
        rows = []
        for ns in order:
            rows.append((ns,))
            rows += sorted(groups[ns], key=lambda k: (k[1] >= k[2], k[0]))
        rh, top = s(34), y + s(68)
        fit = max(1, int((y + h - s(14) - top) // rh))
        cols = 1 if len(rows) <= fit else 2 if len(rows) <= 2 * fit or w < s(780) else 3
        cw = (w - 2 * p - s(28) * (cols - 1)) / cols
        # Een kopje mag niet alleen onderaan een kolom staan.
        placed, i = [], 0
        for row in rows:
            if len(row) == 1 and i % fit == fit - 1:
                i += 1
            placed.append((i, row))
            i += 1
        hidden = sum(1 for i, r in placed if i >= cols * fit - 1 and len(r) == 3)
        if i <= cols * fit:
            hidden = 0
        for i, row in placed:
            if i >= cols * fit - (1 if hidden else 0):
                break
            cx, cy = x + p + (i // fit) * (cw + s(28)), top + (i % fit) * rh + rh / 2
            if len(row) == 1:
                self.text(cx, cy, row[0], 16, INK3, "half", width=cw)
                continue
            name, have, want = row
            level = 0 if have >= want else 2 if have == 0 else 1
            self.dot(cx, cy, level)
            self.text(cx + s(24), cy, name, 19, INK, width=cw - s(80))
            self.text(cx + cw, cy, "%d/%d" % (have, want), 18, LEVEL[level][1] if level else INK2,
                      "half" if level else "gewoon", align="r")
        if hidden:
            self.text(x + p + (cols - 1) * (cw + s(28)), top + (fit - 1) * rh + rh / 2,
                      "en nog %d andere" % hidden, 18, INK2)

    def sites(self, st, x, y, w, h):
        s, p = self.s, self.s(24)
        self.card(x, y, w, h)
        rows = sorted(st.sites.items(), key=lambda k: (k[1][0], k[0]))
        self.title(x + p, y + s(38), "Websites", "%d van %d bereikbaar" % (
            sum(r[1][0] for r in rows), len(rows)) if rows else "")
        if not rows:
            self.text(x + p, y + s(88), "Nog niet gecontroleerd" if not st.snap or st.snap.hosts
                      else "Geen ingress gevonden", 19, INK2)
        rh = s(58)
        fit = int((h - s(78)) // rh)
        for i, (host, (good, text, ms)) in enumerate(rows[:fit - 1 if len(rows) > fit else fit]):
            cy = y + s(68) + i * rh
            self.dot(x + p, cy + s(18), 0 if good else 2)
            self.text(x + p + s(24), cy + s(18), host, 19, INK, "medium", width=w - 2 * p - s(24))
            self.text(x + p + s(24), cy + s(42), text if ms is None else "%s, %d ms" % (text, ms), 17,
                      INK2 if good else ROSE_DARK, width=w - 2 * p - s(24))
        if len(rows) > fit:
            self.text(x + p + s(24), y + s(68) + (fit - 1) * rh + s(18),
                      "en nog %d andere" % (len(rows) - fit + 1), 18, INK2)

    def logbook(self, st, x, y, w, h):
        s, p = self.s, self.s(24)
        self.card(x, y, w, h)
        self.title(x + p, y + s(38), "Logboek")
        rh = s(58)
        for i, (when, good, text) in enumerate(st.log[::-1][:max(0, int((h - s(78)) // rh))]):
            cy = y + s(68) + i * rh
            self.dot(x + p, cy + s(18), 0 if good else 2)
            self.text(x + p + s(24), cy + s(18), text, 19, INK, width=w - 2 * p - s(24))
            self.text(x + p + s(24), cy + s(42), when, 17, INK3)

    def events(self, events, x, y, w, h):
        s, p = self.s, self.s(24)
        self.card(x, y, w, h)
        self.title(x + p, y + s(38), "Kubernetes meldt")
        for i, (age, ns, reason, obj, msg) in enumerate(events):
            cy = y + s(68) + i * s(54)
            self.text(x + p, cy + s(14), "%s: %s" % (reason, obj.split("/", 1)[-1]), 18, INK, "medium", width=w - 2 * p)
            self.text(x + p, cy + s(36), "%s geleden, %s" % (age, msg), 16, INK2, width=w - 2 * p)

    def pods(self, st, x, y, w, h):
        s, p = self.s, self.s(24)
        self.card(x, y, w, h)
        pods = sorted(st.snap.pods, key=lambda q: (not q.bad, q.ns, q.name)) if st.snap else []
        rh = s(34)
        fit = int((h - s(112)) // rh)
        self.top = max(0, min(self.top, len(pods) - fit))
        self.title(x + p, y + s(38), "Pods", "%d tot %d van %d, blader met de pijltjes" % (
            self.top + 1, min(len(pods), self.top + fit), len(pods)) if pods else "")
        inner = w - 2 * p
        cols = [(0, "Naam", .35), (.37, "Namespace", .14), (.52, "Status", .15), (.68, "Klaar", .06),
                (.75, "Herstarts", .08), (.84, "Leeftijd", .06), (.90, "Node", .10)]
        for cx, name, _ in cols:
            self.text(x + p + cx * inner, y + s(80), name, 16, INK3, "half")
        for i, q in enumerate(pods[self.top:self.top + fit]):
            cy = y + s(98) + i * rh + rh / 2
            level = 2 if q.bad else 1 if q.shaky or not q.ok else 0
            if i % 2 == 0:
                self.rrect(x + s(12), cy - rh / 2, w - s(24), rh, s(8), "#f9faf7")
            vals = (q.name, q.ns, q.status, "%d/%d" % (q.ready, q.total), q.restarts, q.age, q.node)
            for (cx, _, cw), v in zip(cols, vals):
                color = LEVEL[level][1] if cx == .52 else INK if cx == 0 else INK2
                left = x + p + cx * inner
                if cx == 0:
                    self.dot(left, cy, level)
                    self.text(left + s(24), cy, v, 18, color, width=cw * inner - s(24))
                else:
                    self.text(left, cy, v, 18, color, "half" if cx == .52 else "gewoon", width=cw * inner)


class Framebuffer:
    def __init__(self, path="/dev/fb0"):
        self.fd = os.open(path, os.O_RDWR)
        v = struct.unpack("40I", fcntl.ioctl(self.fd, 0x4600, bytes(160)))   # FBIOGET_VSCREENINFO
        self.w, self.h, self.bpp = v[0], v[1], v[6]
        self.xoff, self.yoff = v[4], v[5]
        self.shift = v[8], v[11], v[14]
        with open("/sys/class/graphics/%s/stride" % os.path.basename(path)) as f:
            self.stride = int(f.read())
        if self.bpp != 32:
            raise OSError("framebuffer met %d bits per pixel" % self.bpp)
        self.last = None

    def order(self, flip=False):
        """Volgorde van de kleurbytes; verschilt tussen PowerPC (big-endian) en pc."""
        spots = ["X"] * 4
        for name, sh in zip("RGB", self.shift):
            byte = sh // 8
            spots[3 - byte if (sys.byteorder == "big") != flip else byte] = name
        return "".join(spots)

    def show(self, im, flip=False):
        order, band = self.order(flip), 40
        same = self.last is not None and self.last[1] == order
        for y in range(0, self.h, band):
            box = (0, y, self.w, min(self.h, y + band))
            part = im.crop(box)
            if same and ImageChops.difference(part, self.last[0].crop(box)).getbbox() is None:
                continue
            data = pack(part, order)
            row = self.w * 4
            if self.stride == row and not self.xoff:
                os.pwrite(self.fd, data, (y + self.yoff) * self.stride)
            else:
                for i in range(part.height):
                    os.pwrite(self.fd, data[i * row:(i + 1) * row],
                              (y + i + self.yoff) * self.stride + self.xoff * 4)
        self.last = im, order


def pack(im, order):
    r, g, b = im.split()
    zero = Image.new("L", im.size, 0)
    return Image.merge("RGBA", [{"R": r, "G": g, "B": b, "X": zero}[c] for c in order]).tobytes()


def on_console():
    """Zitten we op het echte scherm van de machine, en niet in een SSH-sessie?"""
    try:
        name = os.ttyname(0)
    except OSError:
        return False
    return name.startswith("/dev/tty") and name[8:].isdigit() and os.access("/dev/fb0", os.R_OK | os.W_OK)


FLIP = os.path.expanduser("~/.config/waakhond-kleur-omgekeerd")


def run(state):
    fb = Framebuffer()
    painter = Painter(fb.w, fb.h)
    mine = os.path.basename(os.ttyname(0))
    flip, view, sig = os.path.exists(FLIP), 1, None
    old = termios.tcgetattr(0)

    def bye(*_):
        raise KeyboardInterrupt
    for num in (signal.SIGTERM, signal.SIGHUP):
        signal.signal(num, bye)
    try:
        tty.setcbreak(0)
        fcntl.ioctl(0, 0x4B3A, 1)       # KDSETMODE, KD_GRAPHICS: geen tekst of cursor erdoor
        while True:
            try:
                with open("/sys/class/tty/tty0/active") as f:
                    visible = f.read().strip() == mine
            except OSError:
                visible = True
            if not visible:             # Alt+F2: laat het andere scherm met rust
                sig = fb.last = None
            else:
                with state.lock:
                    new = (state.version, state.online(), len(state.log), time.strftime("%H:%M"),
                           view, painter.top, flip)
                    im = painter.paint(state, view) if new != sig else None
                if im:
                    fb.show(im, flip)
                    sig = new
            if not select.select([0], [], [], 1)[0]:
                continue
            key = os.read(0, 32)
            if key in (b"q", b"Q"):
                return
            if key in (b"1", b"&"):                     # & en é: de toetsen 1 en 2 op azerty
                view = 1
            elif key in (b"2", "\u00e9".encode(), b"\xe9"):
                view, painter.top = 2, 0
            elif key in (b"r", b"R"):
                state.refresh()
            elif key in (b"k", b"K"):                   # kleuren verkeerd? Draai de bytes om
                flip = not flip
                try:
                    if flip:
                        os.makedirs(os.path.dirname(FLIP), exist_ok=True)
                        open(FLIP, "w").close()
                    else:
                        os.remove(FLIP)
                except OSError:
                    pass
            elif key in (b"\x1b[A", b"\x1bOA"):
                painter.top = max(0, painter.top - 1)
            elif key in (b"\x1b[B", b"\x1bOB"):
                painter.top += 1
            elif key == b"\x1b[5~":
                painter.top = max(0, painter.top - 20)
            elif key == b"\x1b[6~":
                painter.top += 20
    finally:
        try:
            fcntl.ioctl(0, 0x4B3A, 0)   # KD_TEXT
        except OSError:
            pass
        termios.tcsetattr(0, termios.TCSADRAIN, old)
        sys.stdout.write("\x1b[2J\x1b[H")
        sys.stdout.flush()


def picture(state, path, size=(1920, 1200), view=1):
    """Bewaart het scherm als afbeelding, handig om het ontwerp te bekijken."""
    with state.lock:
        Painter(*size).paint(state, view).save(path)
