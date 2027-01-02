"""Grafisch scherm in KampConnect-stijl, rechtstreeks op de framebuffer.

Er is geen desktop of X nodig: Pillow tekent een beeld en dat gaat naar /dev/fb0.
Er wordt alleen hertekend als er iets verandert, zodat een oude machine rustig blijft.
"""
import fcntl
import io
import os
import pkgutil
import re
import select
import signal
import struct
import sys
import termios
import threading
import time
import tty

from PIL import Image, ImageChops, ImageDraw, ImageFont

from beheer import Logs, follow, restart
from bewaking import quiet_now
from kern import EVERY, own_status, search, seconds, summary
from toegang import GAP, Access, check_password, node_shell, normalise, own_shell, session

class Light:
    """Lichte kleuren, uit apps/web/src/styles/tokens.css."""
    BG, BG2, LINE, LINE2, SURFACE = "#f6f8f5", "#eef1ec", "#e5ebe2", "#d6dcd4", "#ffffff"
    INK, INK2, INK3 = "#1b231f", "#525c56", "#6c7771"   # INK3 iets donkerder: leesbaar van ver
    CALM, CAUTION, ALARM, STRIPE = "#eef6f1", "#fbf5e9", "#fcf1f2", "#f9faf7"
    # Per ernst: vulling, tekst, zachte achtergrond, pil met witte tekst
    LEVEL = (("#409070", "#27634b", "#d7ebe0", "#27634b"), ("#d9a039", "#7d5510", "#f1e2c4", "#7d5510"),
             ("#de5969", "#b32f40", "#f6dadd", "#b32f40"))


class Dark:
    """Donkere kleuren, afgeleid van dezelfde groentinten."""
    BG, BG2, LINE, LINE2, SURFACE = "#111915", "#2b3a33", "#26342d", "#3a4c43", "#1a2520"
    INK, INK2, INK3 = "#eef3ef", "#b6c3bb", "#8f9e96"
    CALM, CAUTION, ALARM, STRIPE = "#17271f", "#2a2416", "#2d1b1e", "#1f2c26"
    LEVEL = (("#5fa985", "#88c2a4", "#234f3e", "#2f7a5c"), ("#d9a039", "#ebc377", "#4a3a18", "#7d5510"),
             ("#e8717f", "#f5a8b1", "#57282f", "#b32f40"))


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
        self.fonts, self.masks, self.c = {}, {}, Dark
        logo = Image.open(io.BytesIO(asset("logo_wide.png"))).convert("RGBA")
        logo = logo.crop(logo.getchannel("A").getbbox())
        h = self.s(92)
        self.logo = logo.resize((round(logo.width * h / logo.height), h), Image.LANCZOS)
        self.top = self.pick = 0
        self.popup = self.access = self.logs = None
        self.query, self.typing = "", False
        self.ours, self.chosen, self.shown = True, None, []   # ours: alleen KampConnect tonen

    def s(self, v):
        return round(v * self.k)

    def font(self, kind, size):
        key = kind, size
        if key not in self.fonts:
            self.fonts[key] = ImageFont.truetype(io.BytesIO(self.files[kind]), max(9, self.s(size)))
        return self.fonts[key]

    def text(self, x, y, text, size, color=None, kind="gewoon", width=None, align="l", middle=False):
        """Tekst met y als midden van de regel. Geeft de breedte terug."""
        color = color or self.c.INK
        f, text = self.font(kind, size), str(text)
        if width is not None and f.getlength(text) > width:
            lo, hi = 0, len(text)
            # middle: knip in het midden, want bij "monitoring-kube-..." telt het einde.
            def cut(n):
                tail = n * 2 // 3 if middle else 0
                return text[:n - tail].rstrip() + "\u2026" + (text[-tail:] if tail else "")
            while lo < hi:
                mid = (lo + hi + 1) // 2
                if f.getlength(cut(mid)) <= width:
                    lo = mid
                else:
                    hi = mid - 1
            text = cut(lo)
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

    def card(self, x, y, w, h, color=None, edge=None):
        r = self.s(20)
        self.rrect(x, y, w, h, r, edge or self.c.LINE)
        self.rrect(x + 1, y + 1, w - 2, h - 2, r - 1, color or self.c.SURFACE)

    def keycap(self, x, y, text):
        """Tekent een toets, zoals F1. Geeft de breedte terug."""
        w, h = self.font("half", 15).getlength(text) + self.s(14), self.s(26)
        self.rrect(x, y - h / 2, w, h, self.s(7), self.c.LINE2)
        self.text(x + w / 2, y, text, 15, self.c.INK2, "half", align="m")
        return w

    def dot(self, x, y, level):
        d = self.s(12)
        self.rrect(x, y - d / 2, d, d, d // 2, self.c.LEVEL[level][0])

    def chip(self, right, y, text, level, size=17):
        f = self.font("half", size)
        w, h = f.getlength(text) + self.s(size * 1.3), self.s(size * 1.8)
        self.rrect(right - w, y - h / 2, w, h, h // 2, self.c.LEVEL[level][2])
        self.text(right - w / 2, y, text, size, self.c.LEVEL[level][1], "half", align="m")
        return w

    def bar(self, x, y, w, label, value):
        s = self.s
        self.text(x, y, label, 17, self.c.INK2)
        if value is None:
            self.text(x + w, y, "onbekend", 17, self.c.INK3, align="r")
        else:
            self.text(x + w, y, "%d%%" % value, 17, self.c.INK, "half", align="r")
        h = s(10)
        self.rrect(x, y + s(17), w, h, h // 2, self.c.BG2)
        if value:
            level = 2 if value >= 90 else 1 if value >= 75 else 0
            self.rrect(x, y + s(17), max(h, w * min(value, 100) / 100), h, h // 2, self.c.LEVEL[level][0])

    def title(self, x, y, text, extra="", width=None):
        w = self.text(x, y, text, 24, self.c.INK, "kop")
        if extra:
            self.text(x + w + self.s(12), y, extra, 18, self.c.INK3, width=width)

    def paint(self, st, view=1):
        s = self.s
        self.im = Image.new("RGB", (self.W, self.H), self.c.BG)
        self.d = ImageDraw.Draw(self.im)
        m = s(32)
        level, title, probs = summary(st)
        self.im.paste(self.logo, (m, s(28)), self.logo)
        x = m + self.logo.width + s(36)
        self.d.line((x, s(36), x, s(112)), fill=self.c.LINE2, width=max(1, s(2)))
        self.text(x + s(36), s(58), "Waakhond", 42, self.c.INK, "kop")
        nodes = st.snap.nodes if st.snap else []
        self.text(x + s(36), s(99), "%d van %d nodes online" % (sum(n.ok for n in nodes), len(nodes))
                  if nodes else "Wachten op de cluster", 20, self.c.INK2)
        if self.access and self.access.open(time.monotonic()):
            right = x + s(36) + self.font("kop", 42).getlength("Waakhond") + s(160)
            self.chip(right, s(58), "Ontgrendeld", 0, 18)
        now = time.localtime()
        self.text(self.W - m, s(58), time.strftime("%H:%M", now), 54, self.c.INK, "kop", align="r")
        self.text(self.W - m, s(102), "%s %d %s" % (DAYS[now.tm_wday], now.tm_mday, MONTHS[now.tm_mon - 1]),
                  20, self.c.INK2, align="r")
        cw = self.font("half", 28).getlength(title) + s(84)
        cx, ch = self.W - m - s(300) - cw, s(60)
        self.rrect(cx, s(75) - ch / 2, cw, ch, ch // 2, self.c.LEVEL[level][3])
        self.text(cx + cw / 2, s(75), title, 28, "#ffffff", "half", align="m")

        top, bottom = s(144), self.H - s(64)
        if self.logs:
            self.log(m, top, self.W - 2 * m, bottom - top)
        elif view == 2:
            self.pods(st, m, top, self.W - 2 * m, bottom - top)
        elif view == 3:
            self.messages(st, m, top, self.W - 2 * m, bottom - top)
        elif view == 4:
            self.guard(st, nodes, m, top, self.W - 2 * m, bottom - top)
        elif view == 5:
            self.badges(m, top, self.W - 2 * m, bottom - top)
        elif view != 1:
            self.detail(st, nodes, view, m, top, self.W - 2 * m, bottom)
        else:
            self.overview(st, nodes, probs, m, top, self.W - 2 * m, bottom)
        foot = own_status()
        if st.seen:
            ago = time.time() - (time.monotonic() - st.seen)
            foot += "      Laatste meting %s" % time.strftime("%H:%M:%S", time.localtime(ago))
        self.text(m, self.H - s(32), foot, 17, self.c.INK3, width=self.W * 0.45)
        self.text(self.W - m, self.H - s(32), "1 overzicht      2 pods      3 meldingen      4 bewaking      5 badges      F1-F%d pc\u2019s      f %s      d %s      q terminal" % (
                      min(max(len(nodes), 1), 12), "alles" if self.ours else "KampConnect", "licht" if self.c is Dark else "donker"),
                  17, self.c.INK3, align="r")
        if self.popup:
            self.window(*self.popup)
        return self.im

    def overview(self, st, nodes, probs, x0, y, width, bottom):
        s, gap = self.s, self.s(16)
        cols = min(max(len(nodes), 4), 6)
        cw, ch = (width - gap * (cols - 1)) / cols, s(212)
        for i, n in enumerate(nodes[:12]):
            self.node(i, n, x0 + (i % cols) * (cw + gap), y + (i // cols) * (ch + gap), cw, ch)
        y += max(1, -(-len(nodes[:12]) // cols)) * (ch + gap)

        if not probs:
            h = s(64)
            calm = st.online()
            self.card(x0, y, width, h, self.c.CALM if calm else self.c.SURFACE, self.c.LEVEL[0][2] if calm else self.c.LINE)
            self.dot(x0 + s(24), y + h / 2, 0 if calm else 1)
            self.text(x0 + s(48), y + h / 2, "Geen problemen. Alles draait zoals het hoort." if calm
                      else "Verbinding maken met de cluster\u2026", 20, self.c.LEVEL[0][1] if calm else self.c.INK2, "medium")
        else:
            two = len(probs) > 1
            show = probs if len(probs) <= 8 else probs[:7]
            rows = -(-len(probs[:8]) // 2) if two else 1
            h = s(36) + rows * s(38)
            worst = probs[0][0]
            self.card(x0, y, width, h, self.c.ALARM if worst == 2 else self.c.CAUTION, self.c.LEVEL[worst][2])
            half = width / 2 if two else width
            spots = [(x0 + s(24) + (i % 2) * half, y + s(18) + (i // 2) * s(38) + s(19)) for i in range(8)]
            for (px, py), (lv, text) in zip(spots, show):
                self.dot(px, py, lv)
                self.text(px + s(24), py, text, 20, self.c.INK, "medium", width=half - s(60))
            if len(probs) > 8:
                self.text(spots[7][0] + s(24), spots[7][1], "en nog %d andere" % (len(probs) - 7), 20, self.c.INK2)
        y += h + gap

        room = bottom - y
        a, b = round(width * 0.44), round(width * 0.27)
        self.work(st, x0, y, a, room)
        self.sites(st, x0 + a + gap, y, b, room)
        c = width - a - b - 2 * gap
        events = (self.only(st.snap.events[::-1], lambda e: e[1]) if st.snap else [])[:4]
        eh = s(76) + len(events) * s(54) if events else 0
        if eh > room / 2:
            eh = 0
        self.logbook(st, x0 + a + b + 2 * gap, y, c, room - (eh + gap if eh else 0))
        if eh:
            self.events(events, x0 + a + b + 2 * gap, bottom - eh, c, eh)

    def node(self, i, n, x, y, w, h):
        s, p = self.s, self.s(22)
        self.card(x, y, w, h, self.c.SURFACE if n.ok else self.c.ALARM, self.c.LINE if n.ok else self.c.LEVEL[2][2])
        paused = n.ok and n.status != "Ready"
        cw = self.chip(x + w - p, y + s(36), "Pauze" if paused else "Aan" if n.ok else "Uit",
                       1 if paused else 0 if n.ok else 2)
        self.text(x + p, y + s(36), n.name, 21, self.c.INK, "half", width=w - 2 * p - cw - s(10))
        kw = self.keycap(x + p, y + s(70), "F%d" % (i + 1)) + s(10)
        self.text(x + p + kw, y + s(70), "%s, %d %s" % ("server" if n.server else "worker", n.pods,
                                                       "pod" if n.pods == 1 else "pods"), 18, self.c.INK2)
        if n.temp is not None:
            self.text(x + w - p, y + s(70), "%d \u00b0C" % n.temp, 18,
                      self.c.LEVEL[2 if n.temp >= 85 else 1][1] if n.temp >= 70 else self.c.INK2, "half", align="r")
        if not n.ok:
            self.text(x + p, y + s(122), "Geen contact", 20, self.c.LEVEL[2][1], "half")
            self.text(x + p, y + s(154), n.ip, 18, self.c.INK2)
            return
        self.bar(x + p, y + s(108), w - 2 * p, "Processor", n.cpu)
        self.bar(x + p, y + s(160), w - 2 * p, "Geheugen", n.mem)

    def work(self, st, x, y, w, h):
        s, p = self.s, self.s(24)
        self.card(x, y, w, h)
        work = self.only(st.snap.work, lambda k: k[0]) if st.snap else []
        self.title(x + p, y + s(38), "Diensten van KampConnect" if self.ours else "Diensten", "%d van %d draaien" % (
            sum(k[2] >= k[3] for k in work), len(work)) if work else "")
        if st.snap and not work:
            self.text(x + p, y + s(88), "Geen diensten gevonden. Druk op f om alles te tonen.", 19, self.c.INK2)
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
                self.text(cx, cy, row[0], 16, self.c.INK3, "half", width=cw)
                continue
            name, have, want = row
            level = 0 if have >= want else 2 if have == 0 else 1
            self.dot(cx, cy, level)
            self.text(cx + s(24), cy, name, 19, self.c.INK, width=cw - s(74), middle=True)
            self.text(cx + cw, cy, "%d/%d" % (have, want), 18, self.c.LEVEL[level][1] if level else self.c.INK2,
                      "half" if level else "gewoon", align="r")
        if hidden:
            self.text(x + p + (cols - 1) * (cw + s(28)), top + (fit - 1) * rh + rh / 2,
                      "en nog %d andere" % hidden, 18, self.c.INK2)

    def sites(self, st, x, y, w, h):
        s, p = self.s, self.s(24)
        self.card(x, y, w, h)
        rows = sorted(st.sites.items(), key=lambda k: (k[1][0], k[0]))
        self.title(x + p, y + s(38), "Websites", "%d van %d bereikbaar" % (
            sum(r[1][0] for r in rows), len(rows)) if rows else "")
        if not rows:
            self.text(x + p, y + s(88), "Nog niet gecontroleerd" if not st.snap or st.snap.hosts
                      else "Geen ingress gevonden", 19, self.c.INK2)
        rh = s(58)
        fit = int((h - s(78)) // rh)
        for i, (host, (good, text, ms)) in enumerate(rows[:fit - 1 if len(rows) > fit else fit]):
            cy = y + s(68) + i * rh
            self.dot(x + p, cy + s(18), 0 if good else 2)
            self.text(x + p + s(24), cy + s(18), host, 19, self.c.INK, "medium", width=w - 2 * p - s(24))
            self.text(x + p + s(24), cy + s(42), text if ms is None else "%s, %d ms" % (text, ms), 17,
                      self.c.INK2 if good else self.c.LEVEL[2][1], width=w - 2 * p - s(24))
        if len(rows) > fit:
            self.text(x + p + s(24), y + s(68) + (fit - 1) * rh + s(18),
                      "en nog %d andere" % (len(rows) - fit + 1), 18, self.c.INK2)

    def logbook(self, st, x, y, w, h):
        s, p = self.s, self.s(24)
        self.card(x, y, w, h)
        self.title(x + p, y + s(38), "Logboek")
        rh = s(58)
        for i, (when, good, text) in enumerate(st.log[::-1][:max(0, int((h - s(78)) // rh))]):
            cy = y + s(68) + i * rh
            self.dot(x + p, cy + s(18), 0 if good else 2)
            self.text(x + p + s(24), cy + s(18), text, 19, self.c.INK, width=w - 2 * p - s(24))
            self.text(x + p + s(24), cy + s(42), when, 17, self.c.INK3)

    def events(self, events, x, y, w, h):
        s, p = self.s, self.s(24)
        self.card(x, y, w, h)
        self.title(x + p, y + s(38), "Kubernetes meldt")
        kw = self.font("half", 15).getlength("3") + s(14)
        self.keycap(x + w - p - kw, y + s(38), "3")
        for i, (age, ns, reason, obj, msg) in enumerate(events):
            cy = y + s(68) + i * s(54)
            self.text(x + p, cy + s(14), "%s: %s" % (reason, obj.split("/", 1)[-1]), 18, self.c.INK, "medium", width=w - 2 * p)
            self.text(x + p, cy + s(36), "%s geleden, %s" % (age, msg), 16, self.c.INK2, width=w - 2 * p)

    def detail(self, st, nodes, name, x0, y, width, bottom):
        """Alles over een pc: onderdelen, verbruik van het laatste uur en wat erop draait."""
        s, gap = self.s, self.s(16)
        n = next((q for q in nodes if q.name == name), None)
        tabs = nodes[:12]
        tw, th = (width - gap * (len(tabs) - 1)) / max(1, len(tabs)), s(56)
        for i, q in enumerate(tabs):
            x, on = x0 + i * (tw + gap), q is n
            self.card(x, y, tw, th, self.c.LEVEL[0][2] if on else None, self.c.LEVEL[0][0] if on else None)
            kw = self.keycap(x + s(16), y + th / 2, "F%d" % (i + 1))
            self.text(x + s(28) + kw, y + th / 2, q.name, 18, self.c.INK if on else self.c.INK2, "half",
                      width=tw - kw - s(64))
            self.dot(x + tw - s(28), y + th / 2, 0 if q.status == "Ready" else 1 if q.ok else 2)
        y += th + gap
        if n is None:
            self.card(x0, y, width, s(80))
            self.text(x0 + s(24), y + s(40), "Deze pc zit niet meer in de cluster.", 20, self.c.INK2)
            return

        m, p = n.metrics, s(24)
        rows = [("Computer", n.computer), ("Processor", n.model)]
        if n.cores:
            rows.append(("Kernen", n.cores + (", tot %s GHz" % num(m["hertz"] / 1e9) if "hertz" in m else "")))
        if n.memory.endswith("Ki"):
            rows.append(("Geheugen", "%s GB" % num(int(n.memory[:-2]) / 1048576)))
        for i, (dev, model) in enumerate(n.drives[:3]):
            rows.append(("Schijf" if i == 0 else "", "%s (%s)" % (model or "onbekend type", dev)))
        link = "%d Mbit/s" % round(m["link"] * 8 / 1e6) if "link" in m else ""
        rows += [("Netwerk", ", ".join(v for v in (n.ip, link) if v)), ("Systeem", n.system),
                 ("Kernel", n.kernel), ("Kubernetes", n.version)]
        if "boot" in m:
            rows.append(("Staat aan", "al " + duration(time.time() - m["boot"])))
        rows.append(("In de cluster", "al " + duration(seconds(n.age) or 0)))
        rows = [r for r in rows if r[1]]
        rh = s(35)
        h = max(s(138) + len(rows) * rh, s(430))
        lw = round(width * 0.42)
        self.card(x0, y, lw, h)
        self.text(x0 + p, y + s(42), n.name, 28, self.c.INK, "kop", width=lw - s(180))
        paused = n.ok and n.status != "Ready"
        self.chip(x0 + lw - p, y + s(42), "Pauze" if paused else "Aan" if n.ok else "Geen contact",
                  1 if paused else 0 if n.ok else 2)
        fx, fy = x0 + p, y + h - s(34)
        fx += self.keycap(fx, fy, "s") + s(10)
        fx += self.text(fx, fy, "terminal openen", 18, self.c.INK2) + s(32)
        if not n.ok:
            fx += self.keycap(fx, fy, "w") + s(10)
            when = st.guard.woken.get(n.name) if st.guard else None
            self.text(fx, fy, "nu wekken" + (", laatst om " + when if when else ""), 18, self.c.INK2)
        for i, (label, value) in enumerate(rows):
            cy = y + s(76) + i * rh + rh / 2
            self.text(x0 + p, cy, label, 18, self.c.INK3)
            self.text(x0 + p + s(150), cy, value, 18, self.c.INK, "medium", width=lw - 2 * p - s(150))

        rx, rw = x0 + lw + gap, width - lw - gap
        half, gh = (rw - gap) / 2, h - s(122) - gap
        past = list(st.history.get(n.name, ()))
        self.graph(rx, y, half, gh, "Processor", n.cpu, [v[0] for v in past])
        self.graph(rx + half + gap, y, half, gh, "Geheugen", n.mem, [v[1] for v in past])
        full = round(100 * (1 - m["free"] / m["disk"])) if m.get("disk") and "free" in m else None
        facts = [("Temperatuur", "%d \u00b0C" % n.temp if n.temp is not None else None,
                  0 if (n.temp or 0) < 70 else 1 if n.temp < 85 else 2),
                 ("Schijf vol", "%d%% van %d GB" % (full, round(m["disk"] / 1e9)) if full is not None else None,
                  0 if (full or 0) < 80 else 1 if full < 90 else 2),
                 ("Netwerk in", rate(m.get("rx")), 0), ("Netwerk uit", rate(m.get("tx")), 0)]
        fw = (rw - 3 * gap) / 4
        for i, (label, value, level) in enumerate(facts):
            fx, fy = rx + i * (fw + gap), y + gh + gap
            self.card(fx, fy, fw, s(122))
            self.text(fx + s(20), fy + s(38), label, 17, self.c.INK2)
            self.text(fx + s(20), fy + s(80), value or "onbekend", 22, self.c.LEVEL[level][1] if level else
                      self.c.INK if value else self.c.INK3, "half", width=fw - s(40))
        y += h + gap
        self.table(st, [q for q in st.snap.pods if q.node == n.name], "Draait hierop", x0, y, width, bottom - y, True)

    def graph(self, x, y, w, h, label, now, values):
        s, p = self.s, self.s(24)
        self.card(x, y, w, h)
        self.text(x + p, y + s(36), label, 18, self.c.INK2)
        self.text(x + w - p, y + s(40), "onbekend" if now is None else "%d%%" % now, 30, self.c.INK, "kop", align="r")
        gx, gy, gw, gh = round(x + p), round(y + s(76)), round(w - 2 * p), round(h - s(118))
        for part in (0, .5, 1):
            self.d.line((gx, gy + gh * part, gx + gw, gy + gh * part), fill=self.c.LINE, width=1)
        size, runs, run = 3600 // EVERY, [], []
        for i, v in enumerate(values):
            if v is None:
                runs, run = runs + [run], []
            else:
                run.append((gx + gw * (size - len(values) + i) / (size - 1), gy + gh * (1 - min(v, 100) / 100)))
        level = 2 if (now or 0) >= 90 else 1 if (now or 0) >= 75 else 0
        for run in runs + [run]:
            if len(run) > 1:
                self.d.polygon(run + [(run[-1][0], gy + gh), (run[0][0], gy + gh)], fill=self.c.LEVEL[level][2])
                self.d.line(run, fill=self.c.LEVEL[level][0], width=max(2, s(3)), joint="curve")
        self.text(gx, y + h - s(22), "een uur geleden", 15, self.c.INK3)
        self.text(gx + gw, y + h - s(22), "nu", 15, self.c.INK3, align="r")

    def wrap(self, text, kind, size, width, most):
        """Breekt tekst af over hoogstens `most` regels."""
        f, lines, line = self.font(kind, size), [], ""
        for word in text.split():
            # Te lange woorden (adressen, image-namen) mogen midden in het woord breken.
            while f.getlength(word) > width:
                n = len(word)
                while n > 1 and f.getlength(word[:n]) > width:
                    n -= 1
                lines, line, word = lines + ([line] if line else []) + [word[:n]], "", word[n:]
            if line and f.getlength(line + " " + word) > width:
                lines, line = lines + [line], word
            else:
                line = (line + " " + word).strip()
        lines += [line] if line else []
        if len(lines) > most:
            lines = lines[:most - 1] + [" ".join(lines[most - 1:])]     # text() kort dit in
        return lines

    def messages(self, st, x, y, w, h):
        """Alle waarschuwingen van Kubernetes, voluit, met het logboek ernaast."""
        s, p, gap = self.s, self.s(24), self.s(16)
        lw = round(w * 0.66)
        self.card(x, y, lw, h)
        events = self.only(st.snap.events[::-1], lambda e: e[1]) if st.snap else []
        self.top = max(0, min(self.top, len(events) - 1))
        inner, cy, end = lw - 2 * p - s(24), y + s(76), y + h - s(20)
        shown = 0
        for age, ns, reason, obj, msg in events[self.top:]:
            lines = self.wrap(msg, "gewoon", 18, inner, 4)
            need = s(62) + len(lines) * s(27)
            if cy + need > end:
                break
            self.dot(x + p, cy + s(16), 1)
            tx = x + p + s(24)
            self.text(x + lw - p, cy + s(16), age + " geleden", 17, self.c.INK3, align="r")
            rw = self.text(tx, cy + s(16), reason, 20, self.c.LEVEL[1][1], "half")
            self.text(tx + rw + s(14), cy + s(16), "%s in %s" % (obj, ns), 18, self.c.INK2,
                      width=inner - rw - s(180), middle=True)
            for i, line in enumerate(lines):
                self.text(tx, cy + s(46) + i * s(27), line, 18, width=inner)
            cy += need
            shown += 1
        note = "1 waarschuwing" if len(events) == 1 else "%d waarschuwingen" % len(events)
        if shown < len(events):
            note = "%d tot %d van %d, blader met de pijltjes" % (self.top + 1, self.top + shown, len(events))
        self.title(x + p, y + s(38), "Kubernetes meldt", note if events else "")
        if not events:
            self.text(x + p, y + s(92), "Geen waarschuwingen%s. Kubernetes bewaart ze ongeveer een uur." % (
                " voor KampConnect" if self.ours else ""), 19, self.c.INK2)
        self.logbook(st, x + lw + gap, y, w - lw - gap, h)

    def window(self, ask, typed):
        """Venster over het scherm heen, voor badges en berichten."""
        s, kind, what = self.s, ask[0], ask[1]
        self.im = Image.blend(self.im, Image.new("RGB", self.im.size, self.c.BG), .7)
        self.d = ImageDraw.Draw(self.im)
        title, lines, keys = {
            "badge": ("Houd uw badge voor de lezer", ["Voor %s." % what],
                      [("Enter", "wachtwoord gebruiken"), ("Esc", "annuleren")]),
            "nieuw": ("Houd de nieuwe badge voor de lezer", ["Ik onthoud ze daarna onder een naam."],
                      [("Esc", "annuleren")]),
            "naam": ("Hoe heet deze badge?", ["Bijvoorbeeld de naam van wie ze draagt."],
                     [("Enter", "bewaren"), ("Esc", "annuleren")]),
            "weg": ("Badge %s verwijderen?" % what, ["Daarna opent ze geen terminals meer."],
                    [("j", "verwijderen"), ("Esc", "annuleren")]),
            "herstart": (what, ["De dienst kan even onbereikbaar zijn. Een database ook.",
                                "Hij start met de nieuwste versie van zijn image, als die er is."],
                         [("j", "herstarten"), ("Esc", "annuleren")]),
        }.get(kind, (what, [], []))
        w, pad = s(860), s(48)
        big = self.wrap(title, "kop", 34, w - 2 * pad, 3)
        h = 2 * pad + len(big) * s(46) + len(lines) * s(40) + (s(96) if kind == "naam" else 0) + (s(62) if keys else 0)
        x, y = (self.W - w) / 2, (self.H - h) / 2
        self.card(x, y, w, h, edge=self.c.LEVEL[0][0])
        cy = y + pad + s(20)
        for line in big:
            self.text(x + pad, cy, line, 34, kind="kop", width=w - 2 * pad)
            cy += s(46)
        for line in lines:
            self.text(x + pad, cy, line, 21, self.c.INK2, width=w - 2 * pad)
            cy += s(40)
        if kind == "naam":
            self.rrect(x + pad, cy, w - 2 * pad, s(70), s(12), self.c.BG2)
            tw = self.text(x + pad + s(20), cy + s(35), typed, 28, kind="medium")
            self.rrect(x + pad + s(23) + tw, cy + s(16), s(3), s(38), 0, self.c.LEVEL[0][0])
            cy += s(96)
        kx = x + pad
        for key, label in keys:
            kx += self.keycap(kx, cy + s(24), key) + s(10)
            kx += self.text(kx, cy + s(24), label, 19, self.c.INK2) + s(36)

    def badges(self, x, y, w, h):
        s, p, gap = self.s, self.s(32), self.s(16)
        lw = round((w - gap) * .56)
        rows = self.access.badges if self.access else []
        self.card(x, y, lw, h)
        self.text(x + p, y + s(50), "Badges", 28, kind="kop")
        if not rows:
            for i, line in enumerate(("Er is nog geen badge geregistreerd.",
                                      "De eerste keer vraagt de waakhond uw wachtwoord.")):
                self.text(x + p, y + s(120) + i * s(36), line, 20, self.c.INK2)
        rh = s(76)
        fit = max(1, int((h - s(180)) // rh))
        self.pick = max(0, min(self.pick, len(rows) - 1))
        first = max(0, self.pick - fit + 1)
        for i, b in enumerate(rows[first:first + fit]):
            cy, on = y + s(92) + i * rh, first + i == self.pick
            if on:
                self.rrect(x + s(16), cy, lw - s(32), rh - s(6), s(12), self.c.LEVEL[0][2])
            self.text(x + p, cy + s(24), b["name"], 22, kind="half", width=lw - 2 * p)
            self.text(x + p, cy + s(52), "Geregistreerd op %s. %s" % (
                b["since"], "Laatst gebruikt op " + b["used"] if b["used"] else "Nog niet gebruikt."), 17, self.c.INK2)
        fx, fy = x + p, y + h - s(44)
        for key, label in [("n", "nieuwe badge")] + ([("x", "gekozen badge verwijderen")] if rows else []):
            fx += self.keycap(fx, fy, key) + s(10)
            fx += self.text(fx, fy, label, 19, self.c.INK2) + s(36)

        rx, rw = x + lw + gap, w - lw - gap
        self.card(rx, y, rw, h)
        self.text(rx + p, y + s(50), "Terminals openen", 28, kind="kop")
        cy = y + s(112)
        for note in ("Tik met uw badge. De terminals zijn dan 5 minuten open.",
                     "Kies een pc met F1, F2, enzovoort, en druk op s. Met q krijgt u de opdrachtregel van de waakhond zelf.",
                     "Typ exit om terug te keren naar dit scherm.",
                     "Nog eens tikken zet alles weer op slot. Een vergeten terminal sluit na een halfuur vanzelf.",
                     "Badge vergeten? Druk op Enter als hij erom vraagt, en gebruik uw wachtwoord."):
            for line in self.wrap(note, "gewoon", 20, rw - 2 * p, 4):
                self.text(rx + p, cy, line, 20, width=rw - 2 * p)
                cy += s(31)
            cy += s(16)

    def guard(self, st, nodes, x, y, w, h):
        """Instellingen van de bewaking, en hoe u de meldingen op een gsm krijgt."""
        s, p, gap, g = self.s, self.s(32), self.s(16), st.guard
        if g is None:
            return
        lw = round((w - gap) / 2)
        self.card(x, y, lw, h)
        self.text(x + p, y + s(50), "Meldingen op uw gsm", 28, kind="kop")
        host = g.config["server"].split("//")[-1]
        steps = ["Installeer de gratis app ntfy, uit de App Store of Google Play.",
                 "Tik in de app op het plusje en vul deze naam in:"]
        cy = y + s(112)
        for i, step in enumerate(steps):
            self.text(x + p, cy, "%d." % (i + 1), 20, self.c.INK3, "half")
            self.text(x + p + s(34), cy, step, 20, width=lw - 2 * p - s(34))
            cy += s(44)
        self.rrect(x + p, cy - s(4), lw - 2 * p, s(84), s(16), self.c.LEVEL[0][2])
        self.text(x + lw / 2, cy + s(38), g.config["topic"], 34, self.c.LEVEL[0][1], "half", align="m")
        cy += s(124)
        self.text(x + p, cy, "3.", 20, self.c.INK3, "half")
        w1 = self.text(x + p + s(34), cy, "Druk hier op", 20) + s(44)
        w1 += self.keycap(x + p + w1, cy, "t") + s(10)
        w1 += self.text(x + p + w1, cy, "voor een gewone test, of op", 20) + s(10)
        w1 += self.keycap(x + p + w1, cy, "c") + s(10)
        self.text(x + p + w1, cy, "voor een kritieke.", 20)
        cy += s(64)
        for note in ("De naam is een wachtwoord: wie ze kent, kan meelezen. Zet ze dus niet online.",
                     "De meldingen lopen via %s. Ze bevatten namen van pc\u2019s, diensten en websites." % host,
                     "U krijgt alleen rode problemen die 2 minuten duren, en een bericht als ze opgelost zijn.",
                     "Kritiek is: een pc die uitvalt, of geen verbinding met de cluster. Die krijgen de hoogste prioriteit. "
                     "Of ze door de stille modus breken, stelt u in op uw gsm."):
            for line in self.wrap(note, "gewoon", 18, lw - 2 * p, 3):
                self.text(x + p, cy, line, 18, self.c.INK2, width=lw - 2 * p)
                cy += s(28)
            cy += s(10)

        rx, rw = x + lw + gap, w - lw - gap
        a, b = g.config["quiet"]
        rows = [("m", "push", "Meldingen op gsm", "Laatste: " + g.push_result),
                ("g", "sound", "Geluid", "%sLaatste: %s" % ("Stil van %d tot %d uur. " % (a, b) if a != b else "",
                                                           g.sound_result)),
                ("a", "wake", "Automatisch wekken", "Na 2 minuten, hoogstens 3 keer. Laatste: " + g.wake_result)]
        rh = s(104)
        top = s(92) + len(rows) * rh
        self.card(rx, y, rw, top)
        self.text(rx + p, y + s(50), "Instellingen", 28, kind="kop")
        for i, (key, name, label, note) in enumerate(rows):
            cy = y + s(84) + i * rh
            self.keycap(rx + p, cy + s(36), key)
            self.text(rx + p + s(50), cy + s(36), label, 22, kind="half")
            self.chip(rx + rw - p, cy + s(36), "Aan" if g.config[name] else "Uit", 0 if g.config[name] else 1)
            self.text(rx + p + s(50), cy + s(68), note, 17, self.c.INK2, width=rw - 2 * p - s(50))
        y2 = y + top + gap
        self.card(rx, y2, rw, h - top - gap)
        self.title(rx + p, y2 + s(42), "Te wekken pc\u2019s", "via Wake-on-LAN")
        for i, n in enumerate(nodes[:max(0, int((h - top - gap - s(90)) // s(40)))]):
            cy = y2 + s(92) + i * s(40)
            macs = g.config["macs"].get(n.name)
            self.dot(rx + p, cy, 0 if macs else 1)
            self.text(rx + p + s(24), cy, n.name, 19, kind="medium", width=rw * .4)
            self.text(rx + p + rw * .45, cy, macs[0] if macs else "adres nog niet bekend", 18, self.c.INK2)
            if n.name in g.woken:
                self.text(rx + rw - p, cy, "gewekt om " + g.woken[n.name], 17, self.c.INK3, align="r")

    def only(self, rows, space):
        """Houdt alleen KampConnect over, als het filter aanstaat."""
        return [r for r in rows if space(r).startswith("kampconnect")] if self.ours else list(rows)

    def log(self, x, y, w, h):
        """De logs van een pod, met de nieuwste regel onderaan."""
        s, p, g = self.s, self.s(24), self.logs
        self.card(x, y, w, h)
        rows = g.rows()
        full = g.before if g.old else g.now
        errors = sum(r[2] == 2 for r in full)
        self.text(x + p, y + s(42), g.name, 26, kind="kop", width=w * .55)
        self.chip(x + w - p, y + s(42), "%d %s" % (errors, "foutregel" if errors == 1 else "foutregels") if errors
                  else "Geen fouten", 2 if errors else 0)
        self.text(x + p, y + s(78), "%s, %s, opgehaald om %s" % (
            g.ns, "van voor de laatste herstart" if g.old else "nu", g.at), 18, self.c.INK2)
        cy = y + s(104)
        for line in g.why[:3]:
            self.rrect(x + p, cy, w - 2 * p, s(38), s(10), self.c.LEVEL[2][2])
            self.text(x + p + s(16), cy + s(19), line, 18, self.c.LEVEL[2][1], "medium", width=w - 2 * p - s(32))
            cy += s(46)
        top, fy = cy + s(6), y + h - s(36)
        self.d.line((x + p, fy - s(32), x + w - p, fy - s(32)), fill=self.c.LINE, width=1)
        fx = x + p
        for key, label in (("Esc", "terug"), ("\u2191\u2193", "bladeren"), ("e", "alles" if g.only else "alleen fouten"),
                           ("o", "nu" if g.old else "voor de herstart"), ("r", "opnieuw ophalen"), ("v", "live volgen"),
                           ("h", "herstarten")):
            fx += self.keycap(fx, fy, key) + s(8)
            fx += self.text(fx, fy, label, 18, self.c.INK2) + s(28)
        if not rows:
            self.text(x + p, top + s(24), "Geen foutregels gevonden." if g.only and full else
                      "Er is geen log van voor de herstart." if g.old else "Deze pod heeft nog niets gelogd.", 19, self.c.INK2)
            return
        g.back = max(0, min(g.back, len(rows) - 1))
        # Van onder naar boven vullen: alleen zichtbare regels worden afgebroken, dat spaart de G5.
        boxes = len({r[1] for r in full}) > 1
        tx, rh, cy = x + p + s(100), s(25), fy - s(44)
        for when, box, level, body in rows[len(rows) - 1 - g.back::-1]:
            lines = self.wrap(("%s: " % box if boxes else "") + body, "gewoon", 17, w - 2 * p - s(112), 5)
            need = len(lines) * rh + s(3)
            if cy - need < top:
                break
            cy -= need
            if level == 2:
                self.rrect(x + s(12), cy, w - s(24), need - s(1), s(6), self.c.ALARM)
            self.text(x + p, cy + rh / 2, when, 15, self.c.INK3)
            for i, line in enumerate(lines):
                self.text(tx, cy + i * rh + rh / 2, line, 17, self.c.LEVEL[level][1] if level else None,
                          width=w - 2 * p - s(112))
        if g.back:
            self.text(x + w - p, fy, "nog %d nieuwere" % g.back, 17, self.c.INK3, align="r")

    def pods(self, st, x, y, w, h):
        self.table(st, st.snap.pods if st.snap else [], "Pods", x, y, w, h)

    def table(self, st, pods, title, x, y, w, h, single=False):
        s, p = self.s, self.s(24)
        self.card(x, y, w, h)
        total = len(pods)
        # Wie zoekt, wil alles vinden: dan telt het KampConnect-filter niet mee.
        pods = sorted(search(pods, self.query) if self.query else self.only(pods, lambda q: q.ns),
                      key=lambda q: (not q.bad, not q.ns.startswith("kampconnect"), q.ns, q.name))
        rh = s(34)
        fit = max(1, int((h - s(112)) // rh))
        # De keuze volgt de pod, ook als de lijst intussen verschuift.
        keys = [(q.ns, q.name) for q in pods]
        self.pick = keys.index(self.chosen) if self.chosen in keys else max(0, min(self.pick, len(pods) - 1))
        self.chosen, self.shown = keys[self.pick] if keys else None, pods
        self.top = max(0, min(max(self.pick - fit + 1, min(self.top, self.pick)), len(pods) - fit))
        note = "%d pods" % len(pods) if len(pods) != 1 else "1 pod"
        if self.query:
            note = "%d van %d gevonden" % (len(pods), total)
        elif self.ours:
            note = "%d van %d, alleen KampConnect" % (len(pods), total)
        if len(pods) > fit:
            note += ", meer met de pijltjes"
        bad = sum(q.bad for q in pods)
        hints = [("z", "zoeken"), ("f", "alles tonen" if self.ours else "alleen KampConnect")]
        if self.query:
            hints = [("z", "zoeken"), ("Esc", "zoeken wissen")]
        if pods:
            hints = [("Enter", "logs"), ("h", "herstarten")] + ([("m", "mislukte herstarten (%d)" % bad)] if bad else []) + hints
        hx = x + w - p
        for key, label in hints[::-1]:
            f, kf = self.font("gewoon", 18), self.font("half", 15)
            hx -= f.getlength(label)
            self.text(hx, y + s(38), label, 18, self.c.INK2)
            hx -= kf.getlength(key) + s(24)
            self.keycap(hx, y + s(38), key)
            hx -= s(30)
        if self.typing or self.query:
            # Het zoekveld komt op de plaats van de titel, zo blijft de lijst even groot.
            bx, bw = x + p - s(8), s(380)
            self.rrect(bx, y + s(16), bw, s(44), s(10), self.c.LEVEL[0][0] if self.typing else self.c.LINE2)
            self.rrect(bx + s(2), y + s(18), bw - s(4), s(40), s(8), self.c.BG2)
            # Bij lange tekst blijft het einde zichtbaar.
            text, f = self.query, self.font("medium", 20)
            while text and f.getlength(text) > bw - s(36):
                text = text[1:]
            tw = self.text(bx + s(14 if text else 22), y + s(38), text or "Zoek op naam, pc of status", 20,
                           None if self.query else self.c.INK3, "medium" if self.query else "gewoon")
            if self.typing:
                self.rrect(bx + s(16) + (tw if text else 0), y + s(26), s(3), s(24), 0, self.c.LEVEL[0][0])
            self.text(bx + bw + s(16), y + s(38), note, 18, self.c.INK3, width=hx - bx - bw - s(16))
        else:
            self.title(x + p, y + s(38), title, note, width=hx - x - p - s(190))
        if not pods:
            self.text(x + p, y + s(124), "Geen pod gevonden met \u201c%s\u201d." % self.query if self.query else
                      "Geen pods van KampConnect hier. Druk op f om alles te tonen." if self.ours else "Hier draait niets.",
                      19, self.c.INK2)
        inner = w - 2 * p
        cols = [(0, "Naam", .32), (.33, "Namespace", .14), (.48, "Status", .13), (.62, "Klaar", .05),
                (.68, "Herstarts", .06), (.75, "Leeftijd", .06), (.82, "Processor", .07), (.90, "Geheugen", .10)]
        if not single:
            cols = [(0, "Naam", .29), (.30, "Namespace", .13), (.44, "Status", .12), (.57, "Klaar", .05),
                    (.62, "Herstarts", .06), (.69, "Leeftijd", .05), (.75, "Processor", .06),
                    (.82, "Geheugen", .06), (.89, "Node", .11)]
        for cx, name, _ in cols:
            self.text(x + p + cx * inner, y + s(80), name, 16, self.c.INK3, "half")
        for i, q in enumerate(pods[self.top:self.top + fit]):
            cy = y + s(98) + i * rh + rh / 2
            level = 2 if q.bad else 1 if q.shaky or not q.ok else 0
            if self.top + i == self.pick:
                self.rrect(x + s(12), cy - rh / 2, w - s(24), rh, s(8), self.c.LEVEL[0][2])
            elif i % 2 == 0:
                self.rrect(x + s(12), cy - rh / 2, w - s(24), rh, s(8), self.c.STRIPE)
            vals = (q.name, q.ns, q.status, "%d/%d" % (q.ready, q.total), q.restarts, q.age,
                    core(q.cpu), q.mem.replace("Mi", " MB") or "-", q.node)
            for k, ((cx, _, cw), v) in enumerate(zip(cols, vals)):
                left = x + p + cx * inner
                if k == 0:
                    self.dot(left, cy, level)
                    self.text(left + s(24), cy, v, 18, self.c.INK, width=cw * inner - s(24), middle=True)
                else:
                    self.text(left, cy, v, 18, self.c.LEVEL[level][1] if k == 2 else self.c.INK2,
                              "half" if k == 2 else "gewoon", width=cw * inner)


def num(v):
    return ("%.1f" % v).replace(".", ",")


def rate(v):
    """Bytes per seconde, leesbaar."""
    if v is None:
        return None
    return "%s MB/s" % num(v / 1e6) if v >= 1e6 else "%d kB/s" % round(v / 1e3)


def core(text):
    """'250m' is een kwart van een kern."""
    if not text.endswith("m"):
        return text or "-"
    return "%s%%" % num(int(text[:-1]) / 10)


def duration(sec):
    d, h, m = int(sec // 86400), int(sec % 86400 // 3600), int(sec % 3600 // 60)
    if d:
        return "%d %s%s" % (d, "dag" if d == 1 else "dagen", " en %d uur" % h if h else "")
    return "%d uur en %d min" % (h, m) if h else "%d min" % m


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
LIGHT = os.path.expanduser("~/.config/waakhond-licht")
ALL = os.path.expanduser("~/.config/waakhond-alles")

# F1 tot F12: de Linux-console stuurt voor F1-F5 iets anders dan een gewone terminal.
FKEYS = {code: i for codes in (
    ["\x1b[[" + c for c in "ABCDE"],
    ["\x1bOP", "\x1bOQ", "\x1bOR", "\x1bOS"] + ["\x1b[%d~" % n for n in (15, 17, 18, 19, 20, 21, 23, 24)]) for i, code in enumerate(codes)}


MOVES = {"\x1b[A": -1, "\x1b[B": 1, "\x1b[5~": -15, "\x1b[6~": 15}


def remember(path, on):
    """Bewaart een ja/nee-keuze als leeg bestand."""
    try:
        if on:
            os.makedirs(os.path.dirname(path), exist_ok=True)
            open(path, "w").close()
        elif os.path.exists(path):
            os.remove(path)
    except OSError:
        pass


def split_keys(text):
    """Verdeelt ingelezen tekst in losse toetsen; een speciale toets blijft heel."""
    return re.findall(r"\x1b\[\[[A-E]|\x1b\[[0-9;]*[A-Za-z~]|\x1bO[A-Za-z]|.", text, re.S)


class Screen:
    """De schermlus: toetsen en badges lezen, tekenen, en terminals openen."""

    def __init__(self, state):
        self.st, self.guard = state, state.guard
        self.access = Access(self.guard.config)
        self.fb = Framebuffer()
        self.p = Painter(self.fb.w, self.fb.h)
        self.p.access = self.access
        self.p.c = Light if os.path.exists(LIGHT) else Dark
        self.p.ours = not os.path.exists(ALL)
        self.busy = None                # de lopende opdracht; Esc laat hem los
        self.flip, self.view, self.sig = os.path.exists(FLIP), 1, None
        self.mine = os.path.basename(os.ttyname(0))
        self.old = termios.tcgetattr(0)
        # Wat er over het scherm heen staat: badge (wachten), nieuw, naam of bericht.
        self.ask, self.then, self.until = None, None, 0
        self.code, self.typed = "", ""

    # --- scherm en terminal ---

    def graphics(self, on):
        """Wisselt tussen ons beeld en de gewone tekstconsole."""
        if on:
            tty.setcbreak(0)
            termios.tcflush(0, termios.TCIFLUSH)
        try:
            fcntl.ioctl(0, 0x4B3A, 1 if on else 0)      # KDSETMODE: KD_GRAPHICS of KD_TEXT
        except OSError:
            pass
        if not on:
            termios.tcsetattr(0, termios.TCSADRAIN, self.old)
            sys.stdout.write("\x1b[0m\x1b[2J\x1b[H\x1b[?25h")
            sys.stdout.flush()
        self.sig = self.fb.last = None

    def in_text(self, job):
        keep = signal.signal(signal.SIGINT, signal.SIG_IGN)
        self.graphics(False)
        try:
            return job()
        finally:
            self.graphics(True)
            signal.signal(signal.SIGINT, keep)

    def draw(self):
        try:
            with open("/sys/class/tty/tty0/active") as f:
                if f.read().strip() != self.mine:       # Alt+F2: laat het andere scherm met rust
                    self.sig = self.fb.last = None
                    return
        except OSError:
            pass
        now = time.monotonic()
        if self.ask and self.until and now > self.until:
            self.ask = None
        with self.st.lock:
            new = (self.st.version, self.st.online(), len(self.st.log), time.strftime("%H:%M"), self.view,
                   self.p.top, self.p.pick, self.flip, self.p.c, self.ask, self.typed, self.access.open(now),
                   len(self.access.badges), self.p.ours, self.p.chosen, self.p.query, self.p.typing,
                   self.p.logs and (id(self.p.logs), self.p.logs.at, self.p.logs.old, self.p.logs.only, self.p.logs.back))
            im = None
            if new != self.sig:
                self.p.popup = self.ask and (self.ask, self.typed)
                im = self.p.paint(self.st, self.view)
        if im:
            self.fb.show(im, self.flip)
            self.sig = new

    def read(self):
        """Geeft ("badge", nummer) of losse ("toets", teken)."""
        if not select.select([0], [], [], 1)[0]:
            return []
        raw = os.read(0, 256)
        while len(raw) < 256 and not raw.startswith(b"\x1b") and select.select([0], [], [], GAP)[0]:
            raw += os.read(0, 256)
        text = raw.decode("utf-8", "replace")
        code = normalise(text)
        if code:
            return [("badge", code)]
        keys = split_keys(text)
        return [("toets", k) for k in (keys[:1] if len(set(keys)) == 1 else keys)]

    # --- toegang ---

    def note(self, good, text):
        with self.st.lock:
            self.st.note(good, text)
            self.st.version += 1

    def show(self, text, sec=5):
        self.ask, self.typed, self.until = ("bericht", text), "", time.monotonic() + sec

    def beep(self):
        if self.guard.config["sound"] and not quiet_now(self.guard.config, time.localtime().tm_hour):
            self.guard.jobs.put(lambda: self.guard.sound.play("goed"))

    def need(self, what, job):
        """Voert job uit als het open is, en vraagt anders eerst een badge of wachtwoord."""
        if self.access.open(time.monotonic()):
            return job()
        self.ask, self.then, self.typed = ("badge", what), job, ""
        self.until = time.monotonic() + 30

    def unlocked(self):
        job, self.ask, self.then = self.then if self.ask and self.ask[0] == "badge" else None, None, None
        if job:
            job()

    def badge(self, code):
        now = time.monotonic()
        kind = self.ask[0] if self.ask else None
        if kind == "naam":
            return
        if kind == "nieuw":
            known = self.access.find(code)
            if known:
                return self.show("Deze badge is al bekend als %s." % known["name"])
            self.ask, self.code, self.typed, self.until = ("naam", ""), code, "", now + 120
            return
        if kind != "badge" and self.access.open(now):
            self.access.lock()                          # nog eens tikken doet weer op slot
            return self.show("Op slot.", 3)
        name = self.access.tap(code, now)
        if name:
            self.beep()
            self.note(True, "Ontgrendeld met badge %s" % name)
            if kind == "badge":
                return self.unlocked()
            return self.show("Welkom, %s. De terminals zijn 5 minuten open." % name)
        if now < self.access.blocked:
            self.note(False, "Te veel onbekende badges, een minuut op slot")
            return self.show("Te vaak een onbekende badge. Wacht een minuut.")
        self.note(False, "Onbekende badge geweigerd")
        self.show("Deze badge ken ik niet. Registreren kan op pagina 5.")

    def password(self):
        if self.in_text(check_password):
            self.access.unlock("wachtwoord", time.monotonic())
            self.note(True, "Ontgrendeld met wachtwoord")
            self.unlocked()
        else:
            self.note(False, "Fout wachtwoord")
            self.show("Dat wachtwoord klopt niet.")

    def terminal(self, name):
        with self.st.lock:
            node = next((n for n in self.st.snap.nodes if n.name == name), None) if self.st.snap else None
        if name and node is None:
            return
        self.note(True, "Terminal op %s, door %s" % (name or "de waakhond", self.access.who))
        self.in_text(own_shell if name is None else lambda: node_shell(node))
        self.access.unlock(self.access.who, time.monotonic())

    # --- pods ---

    def work(self, text, job, after):
        """Doet iets op de achtergrond en toont intussen een venster."""
        token = self.busy = object()
        self.ask, self.typed, self.until = ("bericht", text), "", 0

        def go():
            try:
                result = job()
            except Exception as e:
                result = e
            if self.busy is token:
                self.busy = None
                self.ask = None
                if isinstance(result, Exception):
                    self.show("Dat lukte niet: %s" % result, 8)
                else:
                    after(result)
        threading.Thread(target=go, daemon=True).start()

    def open_logs(self, ns, name):
        logs = Logs(ns, name)

        def done(error):
            if error:
                return self.show(error, 8)
            self.p.logs = logs
        self.work("Logs ophalen van %s\u2026" % name, logs.load, done)

    def ask_restart(self, pods):
        if len(pods) == 1:
            what = "%s herstarten?" % pods[0][1]
        else:
            what = "%d mislukte pods herstarten?" % len(pods)
        self.ask, self.until = ("herstart", what, tuple(pods)), time.monotonic() + 30

    def do_restart(self, pods):
        who = self.access.who

        def done(result):
            good, bad = result
            for name in good:
                self.note(True, "%s herstart, door %s" % (name, who))
            for text in bad:
                self.note(False, "Niet herstart: " + text)
            self.st.refresh()
            if bad:
                self.show(("%d herstart. " % len(good) if good else "") + "Niet gelukt: " + bad[0], 10)
            else:
                self.show("%s herstart nu." % good[0] if len(good) == 1 else "%d diensten herstarten nu." % len(good))
        self.work("Bezig met herstarten\u2026", lambda: restart(list(pods)), done)

    def log_key(self, key):
        """Toetsen op de logpagina. Geeft True als de toets hier bij hoort."""
        g, low = self.p.logs, key.lower()
        if key == "\x1b":
            self.p.logs = None
        elif low == "e":
            g.only, g.back = not g.only, 0
        elif low == "o":
            g.old, g.back = not g.old, 0
        elif low == "r":
            self.need("de logs van %s" % g.name, lambda: self.open_logs(g.ns, g.name))
        elif low == "h":
            self.need("een herstart van %s" % g.name, lambda: self.ask_restart([(g.ns, g.name)]))
        elif low == "v":
            self.need("de logs van %s" % g.name, lambda: self.in_text(lambda: self.live(g)))
        elif key in MOVES:
            g.back = max(0, g.back - MOVES[key])
        else:
            self.p.logs = None if key in FKEYS or key in "12345&\u00e9\"'(" else g
            return self.p.logs is not None and low not in "dkq"
        return True

    @staticmethod
    def live(g):
        print("\n  Live logs van %s. Druk op Ctrl+C om terug te gaan.\n" % g.name, flush=True)
        session(follow(g.ns, g.name))

    def type_key(self, key):
        """Toetsen terwijl u zoekt: de lijst past zich meteen aan."""
        p = self.p
        if key == "\x1b":
            p.query, p.typing = "", False
        elif key in "\r\n":
            p.typing = False
        elif key in "\x7f\b":
            p.query = p.query[:-1]
        elif len(key) == 1 and key.isprintable() and len(p.query) < 60:
            p.query += key
        else:
            return False
        if key not in "\r\n":
            p.pick, p.chosen = 0, None          # de beste kandidaat bovenaan kiezen
        return True

    def pod_key(self, key):
        """Toetsen in een lijst met pods. Geeft True als de toets hier bij hoort."""
        p, low = self.p, key.lower()
        if p.typing and self.type_key(key):
            return True
        if low == "z" or key == "/":
            p.typing = True
        elif key == "\x1b" and p.query:
            p.query, p.pick, p.chosen = "", 0, None
        elif key in MOVES:
            p.pick = max(0, min(len(p.shown) - 1, p.pick + MOVES[key]))
            if p.shown:
                p.chosen = p.shown[p.pick].ns, p.shown[p.pick].name
        elif key in "\r\n" and p.chosen:
            self.need("de logs van %s" % p.chosen[1], lambda c=p.chosen: self.open_logs(*c))
        elif low == "h" and p.chosen:
            self.need("een herstart van %s" % p.chosen[1], lambda c=p.chosen: self.ask_restart([c]))
        elif low == "m":
            bad = [(q.ns, q.name) for q in p.shown if q.bad]
            if bad:
                self.need("een herstart van %d pods" % len(bad), lambda: self.ask_restart(bad))
        else:
            return False
        return True

    def new_badge(self):
        self.ask, self.typed, self.until = ("nieuw", ""), "", time.monotonic() + 30

    def drop_badge(self, index):
        if index < len(self.access.badges):
            name = self.access.remove(index)
            self.note(True, "Badge %s verwijderd" % name)
            self.show("Badge %s is verwijderd." % name)

    def popup_key(self, key):
        """Toetsen terwijl er een venster openstaat. Geeft False als het gewoon verder mag."""
        kind = self.ask[0]
        if kind == "bericht":
            if self.busy and key != "\x1b":
                return True
            self.ask = self.busy = None
            return key in ("\x1b", "\n", "\r")
        if key == "\x1b":
            self.ask = self.then = None
        elif kind == "badge" and key in "\r\n":
            self.password()
        elif kind == "weg" and key in "jJ":
            index, self.ask = self.ask[2], None
            self.drop_badge(index)
        elif kind == "herstart" and key in "jJ":
            pods = self.ask[2]
            self.do_restart(pods)
        elif kind in ("weg", "herstart"):
            self.ask = None
        elif kind == "naam":
            if key in "\r\n" and self.typed.strip():
                name = self.typed.strip()
                self.access.add(self.code, name)
                self.code = ""
                self.beep()
                self.note(True, "Badge %s geregistreerd" % name)
                self.show("Badge %s werkt vanaf nu." % name)
            elif key in "\x7f\b":
                self.typed = self.typed[:-1]
            elif len(key) == 1 and key.isprintable() and len(self.typed) < 24:
                self.typed += key
        return True

    def key(self, key):
        p, low = self.p, key.lower()
        if self.ask and self.popup_key(key):
            return
        if p.logs and self.log_key(key):
            return
        if not p.logs and (self.view == 2 or isinstance(self.view, str)) and self.pod_key(key):
            return
        p.query, p.typing = ("", False) if key in FKEYS or key in "12345&\u00e9\"'(" else (p.query, p.typing)
        pages = {"1": 1, "&": 1, "\x1b": 1, "2": 2, "\u00e9": 2, "3": 3, '"': 3, "4": 4, "'": 4, "5": 5, "(": 5}
        if key in pages:                # & \u00e9 " ' ( zijn 1 tot 5 op azerty
            self.view, p.top, p.pick, p.chosen = pages[key], 0, 0, None
        elif key in FKEYS:
            with self.st.lock:
                names = [n.name for n in self.st.snap.nodes] if self.st.snap else []
            if FKEYS[key] < len(names):
                self.view, p.top, p.pick, p.chosen = names[FKEYS[key]], 0, 0, None
        elif low == "q":
            self.need("de opdrachtregel van de waakhond", lambda: self.terminal(None))
        elif self.view == 4 and low in "mga":
            self.guard.toggle({"m": "push", "g": "sound", "a": "wake"}[low])
        elif self.view == 4 and low == "t":
            self.guard.jobs.put(self.guard.test)
        elif self.view == 4 and low == "c":
            self.guard.jobs.put(lambda: self.guard.test(True))
        elif self.view == 5 and low == "n":
            self.need("een nieuwe badge te registreren", self.new_badge)
        elif self.view == 5 and low == "x" and p.pick < len(self.access.badges):
            i = p.pick
            self.need("een badge te verwijderen", lambda: self.confirm(i))
        elif self.view == 5 and key in ("\x1b[A", "\x1b[B"):
            p.pick = max(0, min(len(self.access.badges) - 1, p.pick + (1 if key == "\x1b[B" else -1)))
        elif isinstance(self.view, str) and low == "w":
            self.guard.jobs.put(lambda name=self.view: self.guard.do_wake(name, "met de hand"))
        elif isinstance(self.view, str) and low == "s":
            self.need("een terminal op %s" % self.view, lambda name=self.view: self.terminal(name))
        elif low == "f":
            p.ours = not p.ours
            p.top = 0
            remember(ALL, not p.ours)
        elif low == "d":
            p.c = Dark if p.c is Light else Light
            remember(LIGHT, p.c is Light)
        elif low == "r":
            self.st.refresh()
        elif low == "k":                # kleuren verkeerd? Draai de bytes om
            self.flip = not self.flip
            remember(FLIP, self.flip)
        elif key in MOVES:
            p.top = max(0, p.top + MOVES[key])

    def confirm(self, index):
        self.ask, self.until = ("weg", self.access.badges[index]["name"], index), time.monotonic() + 20

    def loop(self):
        def bye(*_):
            raise KeyboardInterrupt
        for num in (signal.SIGTERM, signal.SIGHUP):
            signal.signal(num, bye)
        try:
            self.graphics(True)
            while True:
                self.draw()
                for kind, value in self.read():
                    self.badge(value) if kind == "badge" else self.key(value)
        finally:
            self.graphics(False)


def run(state):
    Screen(state).loop()


def picture(state, path, size=(1920, 1200), view=1, light=False):
    """Bewaart het scherm als afbeelding, handig om het ontwerp te bekijken."""
    with state.lock:
        painter = Painter(*size)
        painter.c = Light if light else Dark
        painter.access = Access(state.guard.config) if state.guard else None
        painter.paint(state, view).save(path)
