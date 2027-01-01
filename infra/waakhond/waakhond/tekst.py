"""Tekstversie van het scherm, voor wie via SSH kijkt of geen beeldscherm heeft."""
import curses
import locale
import time

from kern import own_status, summary


class Screen:
    def __init__(self, win, state):
        self.w, self.st, self.view, self.top = win, state, 1, 0
        curses.curs_set(0)
        curses.use_default_colors()
        pairs = [(1, curses.COLOR_GREEN, -1), (2, curses.COLOR_RED, -1),
                 (3, curses.COLOR_YELLOW, -1), (4, curses.COLOR_GREEN, -1),
                 (5, curses.COLOR_BLACK, curses.COLOR_GREEN),
                 (6, curses.COLOR_WHITE, curses.COLOR_RED),
                 (7, curses.COLOR_BLACK, curses.COLOR_YELLOW),
                 (8, curses.COLOR_GREEN, -1)]
        for p in pairs:
            curses.init_pair(*p)
        c = curses.color_pair
        self.green, self.red, self.yellow, self.cyan = c(1), c(2), c(3), c(4)
        self.good, self.bad, self.warn, self.blue = c(5), c(6), c(7), c(8)
        win.timeout(1000)

    def put(self, y, x, text, attr=0, width=None):
        h, w = self.w.getmaxyx()
        room = w - x - (1 if y == h - 1 else 0)
        if width is not None:
            room = min(room, width)
        if 0 <= y < h and room > 0:
            text = "".join(ch if ch.isprintable() else " " for ch in str(text))
            if len(text) > room:
                text = text[:room - 1] + "~"
            try:
                self.w.addstr(y, x, text, attr)
            except curses.error:
                pass

    def box(self, y, x, h, w, title, color=None):
        if h < 3 or w < 10:
            return
        a = self.cyan if color is None else color
        try:
            sub = self.w.derwin(h, w, y, x)
            sub.attrset(a)
            sub.box()
            sub.attrset(0)
        except curses.error:
            return
        self.put(y, x + 2, " %s " % title, a | curses.A_BOLD, w - 4)

    def bar(self, y, x, width, value):
        if value is None:
            self.put(y, x, "onbekend", curses.A_DIM, width + 5)
            return
        fill = min(width, round(width * min(value, 100) / 100))
        a = self.bad if value >= 90 else self.warn if value >= 75 else self.good
        self.put(y, x, " " * fill, a)
        self.put(y, x + fill, "." * (width - fill), curses.A_DIM)
        self.put(y, x + width, "%4d%%" % value)

    def badge(self, y, x, level, text, width=8):
        self.put(y, x, text.center(width), (self.good, self.warn, self.bad)[level] | curses.A_BOLD)

    def rows(self, y, x, h, w, items, draw, empty):
        room = h - 2
        if not items:
            self.put(y + 1, x + 2, empty, curses.A_DIM, w - 4)
            return
        cut = len(items) > room
        for i, item in enumerate(items[:room - 1 if cut else room]):
            draw(y + 1 + i, x + 2, w - 4, item)
        if cut:
            self.put(y + room, x + 2, "+ nog %d" % (len(items) - room + 1), curses.A_DIM, w - 4)

    def draw(self):
        self.w.erase()
        H, W = self.w.getmaxyx()
        if H < 20 or W < 78:
            self.put(0, 0, "Scherm te klein (minstens 78 x 20)")
            self.w.refresh()
            return
        st = self.st
        with st.lock:
            level, title, probs = summary(st)
            title, snap = title.upper(), st.snap
            age = int(time.monotonic() - st.seen) if snap else None
            self.put(0, 0, " " * W, self.blue)
            self.put(0, 2, "KampConnect Waakhond", self.blue | curses.A_BOLD)
            self.put(0, 26, time.strftime("%d/%m/%Y  %H:%M:%S"), self.blue)
            self.badge(0, W - len(title) - 6, level, title, len(title) + 4)
            if self.view == 1:
                self.overview(H, W, snap, probs)
            else:
                self.podlist(H, W, snap)
            foot = own_status()
            if age is not None:
                foot += "  |  gemeten %ds geleden" % age
            self.put(H - 1, 0, " " * W, self.blue)
            self.put(H - 1, 2, foot, self.blue, W - 46)
            self.put(H - 1, W - 42, "1 overzicht  2 pods  r vernieuw  q stop", self.blue)
        self.w.refresh()

    def overview(self, H, W, snap, probs):
        st = self.st
        nodes = snap.nodes if snap else []
        stale = curses.A_DIM if not st.online() else 0
        nh = min(max(len(nodes), 1) + 3, max(5, (H - 2) // 2))
        self.box(1, 0, nh, W, "NODES  %d van %d" % (sum(n.ok for n in nodes), len(nodes)))
        name_w = min(max([len(n.name) for n in nodes] + [8]), 30 if W >= 110 else 20) + 1
        bar_w = max(6, min(30, (W - name_w - 62) // 2))
        cx = 2 + name_w + 10
        mx = cx + bar_w + 7
        tx = mx + bar_w + 7
        for x, t in ((2, "NAAM"), (2 + name_w, "STATUS"), (cx, "CPU"), (mx, "GEHEUGEN"),
                     (tx, "TEMP"), (tx + 7, "PODS"), (tx + 13, "ADRES")):
            self.put(2, x, t, curses.A_BOLD)
        if W - tx > 50:
            self.put(2, tx + 30, "ROL", curses.A_BOLD)
        if W - tx > 62:
            self.put(2, tx + 39, "VERSIE", curses.A_BOLD)
        for i, n in enumerate(nodes[:nh - 3]):
            y = 3 + i
            self.put(y, 2, n.name, curses.A_BOLD | stale, name_w - 1)
            self.badge(y, 2 + name_w, 0 if n.status == "Ready" else 1 if n.ok else 2,
                       "OK" if n.status == "Ready" else "PAUZE" if n.ok else "UIT")
            self.bar(y, cx, bar_w, n.cpu)
            self.bar(y, mx, bar_w, n.mem)
            if n.temp is None:
                self.put(y, tx, "-", curses.A_DIM)
            else:
                self.put(y, tx, "%d C" % n.temp, self.red if n.temp >= 85 else
                         self.yellow if n.temp >= 70 else self.green)
            self.put(y, tx + 7, n.pods)
            self.put(y, tx + 13, n.ip, 0, min(16, W - tx - 14))
            if W - tx > 50:
                self.put(y, tx + 30, "server" if n.server else "worker")
            if W - tx > 62:
                self.put(y, tx + 39, n.version, curses.A_DIM, W - tx - 41)
        if not nodes:
            self.put(3, 2, "Wachten op de cluster...", curses.A_DIM)

        y0 = 1 + nh
        room = H - 1 - y0
        half = W // 2
        ph = max(3, min(len(probs) + 2, room // 3)) if probs else 3
        self.box(y0, 0, ph, W, "PROBLEMEN", (self.red if probs and probs[0][0] == 2 else
                                              self.yellow if probs else self.green))

        def draw_prob(y, x, w, p):
            self.put(y, x, "!! " if p[0] == 2 else " ! ", (self.red if p[0] == 2 else self.yellow) | curses.A_BOLD)
            self.put(y, x + 3, p[1], 0, w - 3)
        self.rows(y0, 0, ph, W, probs, draw_prob, "Geen. Alles draait zoals het hoort.")
        y1 = y0 + ph
        room = H - 1 - y1
        sites = sorted(st.sites.items(), key=lambda s: (s[1][0], s[0]))
        work = sorted(snap.work, key=lambda k: (k[2] >= k[3], k[0], k[1])) if snap else []
        lower = max(4, room // 3) if room >= 12 else 0
        upper = room - lower
        self.box(y1, 0, upper, half, "DIENSTEN  %d van %d" % (
            sum(k[2] >= k[3] for k in work), len(work)))

        def draw_work(y, x, w, k):
            ok = k[2] >= k[3]
            self.put(y, x, "%d/%d" % (k[2], k[3]), (self.green if ok else self.red) | curses.A_BOLD)
            self.put(y, x + 6, k[1], stale, w - 6 - 18)
            self.put(y, x + w - 17, k[0], curses.A_DIM, 17)
        self.rows(y1, 0, upper, half, work, draw_work, "Nog geen gegevens")
        self.box(y1, half, upper, W - half, "WEBSITES  %d van %d" % (
            sum(s[1][0] for s in sites), len(sites)))

        def draw_site(y, x, w, s):
            good, text, ms = s[1]
            self.badge(y, x, 0 if good else 2, "OK" if good else "FOUT", 6)
            self.put(y, x + 8, s[0], 0, w - 8 - 24)
            self.put(y, x + w - 23, text, curses.A_DIM if good else self.red, 14)
            if ms is not None:
                self.put(y, x + w - 8, "%5d ms" % ms, curses.A_DIM)
        self.rows(y1, half, upper, W - half, sites, draw_site,
                  "Nog niet gecontroleerd" if snap is None or snap.hosts else "Geen ingress gevonden")
        if not lower:
            return
        y2 = y1 + upper
        self.box(y2, 0, lower, half, "LOGBOEK")

        def draw_log(y, x, w, e):
            self.put(y, x, e[0], curses.A_DIM)
            self.put(y, x + 13, e[2], self.green if e[1] else self.red, w - 13)
        self.rows(y2, 0, lower, half, st.log[::-1][:lower - 2], draw_log, "Nog leeg")
        self.box(y2, half, lower, W - half, "WAARSCHUWINGEN VAN KUBERNETES")

        def draw_ev(y, x, w, e):
            self.put(y, x, e[0], curses.A_DIM, 7)
            self.put(y, x + 8, e[2], self.yellow, 18)
            self.put(y, x + 27, "%s  %s" % (e[3], e[4]), 0, w - 27)
        self.rows(y2, half, lower, W - half, (snap.events[::-1] if snap else [])[:lower - 2],
                  draw_ev, "Geen")

    def podlist(self, H, W, snap):
        pods = sorted(snap.pods, key=lambda p: (not p.bad, p.ns, p.name)) if snap else []
        h = H - 2
        self.box(1, 0, h, W, "PODS  %d  (pijltjes om te bladeren)" % len(pods))
        room = h - 3
        self.top = max(0, min(self.top, len(pods) - room))
        cols = [(2, "STATUS"), (22, "KLAAR"), (29, "HERSTART"), (39, "LEEFTIJD"),
                (49, "NAAM"), (W - 40, "NAMESPACE"), (W - 20, "NODE")]
        for x, t in cols:
            self.put(2, x, t, curses.A_BOLD)
        for i, p in enumerate(pods[self.top:self.top + room]):
            y = 3 + i
            a = self.red if p.bad else self.yellow if p.shaky or not p.ok else self.green
            self.put(y, 2, p.status, a, 19)
            self.put(y, 22, "%d/%d" % (p.ready, p.total))
            self.put(y, 29, p.restarts, self.yellow if p.shaky else 0)
            self.put(y, 39, p.age)
            self.put(y, 49, p.name, 0, W - 40 - 50)
            self.put(y, W - 40, p.ns, curses.A_DIM, 19)
            self.put(y, W - 20, p.node, 0, 18)

    def loop(self):
        while True:
            self.draw()
            k = self.w.getch()
            if k in (ord("q"), ord("Q")):
                return
            if k == ord("1") or k == ord("&"):      # & is de 1-toets op azerty
                self.view = 1
            elif k == ord("2") or k == ord("\u00e9") or k == 0xC3:
                self.view, self.top = 2, 0
            elif k in (ord("r"), ord("R")):
                self.st.refresh()
            elif k == curses.KEY_DOWN:
                self.top += 1
            elif k == curses.KEY_UP:
                self.top -= 1
            elif k == curses.KEY_NPAGE:
                self.top += 20
            elif k == curses.KEY_PPAGE:
                self.top -= 20
            elif k == curses.KEY_RESIZE:
                curses.update_lines_cols()


def run(state):
    locale.setlocale(locale.LC_ALL, "")
    curses.wrapper(lambda win: Screen(win, state).loop())
