"""Kern van de waakhond: leest de cluster uit via SSH en houdt de toestand bij.

Leest alleen: op de server wordt enkel "kubectl get" en "kubectl top" uitgevoerd, en een
"grep" in de node-exporter van elke pc om het type processor te kennen.
"""
import collections
import json
import os
import re
import shlex
import ssl
import subprocess
import threading
import time
import urllib.error
import urllib.parse
import urllib.request

HOST = os.environ.get("WAAKHOND_HOST", "cluster")
EVERY = 15            # seconden tussen twee metingen
SITES_EVERY = 60      # seconden tussen twee websitecontroles
STALE = 75            # zonder nieuws zolang: verbinding opnieuw opzetten
GRACE = 120           # nieuwe pods krijgen zoveel seconden om op te starten
OLD = 6 * 3600        # mislukte restjes van jobs ouder dan dit tellen niet meer
LOG = os.path.expanduser("~/.local/state/waakhond.log")

NIC = 'device=~"(en|eth).*"'
METRICS = {
    "temp": "max by(instance)(node_hwmon_temp_celsius<120)",
    "disk": 'max by(instance)(node_filesystem_size_bytes{mountpoint="/"})',
    "free": 'max by(instance)(node_filesystem_avail_bytes{mountpoint="/"})',
    "boot": "max by(instance)(node_boot_time_seconds)",
    "load": "max by(instance)(node_load1)",
    "hertz": "max by(instance)(node_cpu_frequency_max_hertz)",
    "rx": "sum by(instance)(rate(node_network_receive_bytes_total{%s}[5m]))" % NIC,
    "tx": "sum by(instance)(rate(node_network_transmit_bytes_total{%s}[5m]))" % NIC,
    "link": "max by(instance)(node_network_speed_bytes{%s}>0)" % NIC,
    "mac": "max by(instance,device,address)(node_network_info{%s})" % NIC,
    "dmi": "max by(instance,system_vendor,product_name)(node_dmi_info)",
    "drive": 'max by(instance,device,model)(node_disk_info{device=~"sd.*|nvme.*"})',
}
# Alles in een vraag aan Prometheus: het label q zegt welke waarde het is.
QUERY = urllib.parse.quote(" or ".join(
    'label_replace(%s,"q","%s","","")' % (q, name) for name, q in METRICS.items()), safe="")

REMOTE = r'''
K="sudo -n kubectl"
P=$($K get svc -A -l app=kube-prometheus-stack-prometheus --no-headers 2>/dev/null </dev/null | awk '{print $1"/services/"$2; exit}')
n=0
while :; do
  echo @@nodes; $K get nodes -o wide --no-headers 2>&1 </dev/null || echo @@fail
  echo @@top; $K top nodes --no-headers 2>/dev/null </dev/null
  echo @@pods; $K get pods -A -o wide --no-headers 2>/dev/null </dev/null
  echo @@podtop; $K top pods -A --no-headers 2>/dev/null </dev/null
  echo @@work; $K get deploy,sts,ds -A --no-headers 2>/dev/null </dev/null
  echo @@hosts; $K get ingress -A -o jsonpath='{range .items[*]}{range .spec.rules[*]}{.host}{"\n"}{end}{end}' 2>/dev/null </dev/null
  echo @@events; $K get events -A --field-selector type=Warning --sort-by=.lastTimestamp --no-headers 2>/dev/null </dev/null | tail -40
  echo @@metrics
  [ -n "$P" ] && $K get --raw "/api/v1/namespaces/$P:9090/proxy/api/v1/query?query=QUERY" 2>/dev/null </dev/null
  echo; echo @@end
  # De onderdelen van een pc veranderen zelden: eerst en dan om de tien minuten.
  if [ $((n % 40)) -eq 0 ]; then
    echo @@spec; $K get nodes --no-headers -o custom-columns=A:.metadata.name,B:.status.capacity.cpu,C:.status.capacity.memory,D:.status.nodeInfo.architecture 2>/dev/null </dev/null
    echo @@cpu
    $K get pods -A -l app.kubernetes.io/name=prometheus-node-exporter --no-headers -o custom-columns=A:.metadata.namespace,B:.metadata.name,C:.spec.nodeName 2>/dev/null </dev/null |
      while read -r ns pod node; do
        echo "$node|$(timeout 8 $K exec -n "$ns" "$pod" -- grep -m1 'model name' /proc/cpuinfo 2>/dev/null </dev/null | cut -d: -f2-)"
      done
    echo @@specend
  fi
  n=$((n + 1))
  read -t INTERVAL _
  [ $? -eq 1 ] && exit 0
done
'''.replace("INTERVAL", str(EVERY)).replace("QUERY", QUERY)

UNITS = {"s": 1, "m": 60, "h": 3600, "d": 86400, "y": 31536000}


def seconds(age):
    """'5m30s' -> 330; None als het geen leeftijd is."""
    parts = re.findall(r"(\d+)([smhdy])", age)
    if not parts or "".join(a + b for a, b in parts) != age:
        return None
    return sum(int(a) * UNITS[b] for a, b in parts)


def percent(text):
    return int(text[:-1]) if re.fullmatch(r"\d+%", text) else None


class Node:
    cpu = mem = temp = None
    pods = 0
    cores = memory = arch = model = computer = ""

    def __init__(self, f):
        self.name, self.status, self.age, self.version = f[0], f[1], f[3], f[4]
        self.system = f[7] if len(f) > 7 else ""
        self.kernel = f[8] if len(f) > 8 else ""
        self.metrics, self.drives, self.macs = {}, [], []
        self.ip = f[5] if len(f) > 5 else ""
        self.server = "control-plane" in f[2] or "master" in f[2]
        self.ok = self.status.split(",")[0] == "Ready"


class Pod:
    cpu = mem = ""

    def __init__(self, line):
        m = re.match(r"(\S+)\s+(\S+)\s+(\d+)/(\d+)\s+(\S+)\s+(\d+)"
                     r"(?:\s+\((\S+) ago\))?\s+(\S+)\s+(\S+)\s+(\S+)", line)
        if not m:
            raise ValueError(line)
        self.ns, self.name = m[1], m[2]
        self.ready, self.total, self.status = int(m[3]), int(m[4]), m[5]
        self.restarts, self.age, self.node = int(m[6]), m[8], m[10]
        self.last_restart = seconds(m[7]) if m[7] else None
        done = self.status in ("Completed", "Succeeded")
        young = (seconds(self.age) or 0) < GRACE
        healthy = self.status == "Running" and self.ready == self.total
        starting = young and self.status in (
            "Running", "Pending", "ContainerCreating", "PodInitializing") \
            or young and self.status.startswith("Init:")
        leftover = self.status in ("Error", "Evicted", "ContainerStatusUnknown") \
            and (seconds(self.age) or 0) > OLD
        self.ok = done or healthy
        self.bad = not (done or healthy or starting or leftover
                        or self.status == "Terminating")
        self.shaky = healthy and self.last_restart is not None \
            and self.last_restart < 1800


def search(pods, query):
    """Zoekt pods op naam, namespace, node of status. Elk woord moet ergens in voorkomen."""
    words = query.lower().split()
    return [p for p in pods if all(w in " ".join((p.name, p.ns, p.node, p.status)).lower() for w in words)]


class Snapshot:
    def __init__(self, sec):
        self.nodes, self.pods, self.work = [], [], []
        for line in sec.get("nodes", []):
            # Kolommen staan minstens drie spaties uit elkaar; "Ubuntu 26.04 LTS" blijft zo heel.
            f = re.split(r"\s{2,}", line.strip())
            if len(f) >= 5:
                self.nodes.append(Node(f))
        self.nodes.sort(key=lambda n: (not n.server, n.name))
        by_name = {n.name: n for n in self.nodes}
        for line in sec.get("top", []):
            f = line.split()
            if len(f) == 5 and f[0] in by_name:
                by_name[f[0]].cpu, by_name[f[0]].mem = percent(f[2]), percent(f[4])
        for line in sec.get("pods", []):
            try:
                p = Pod(line)
            except ValueError:
                continue
            self.pods.append(p)
            if p.node in by_name and p.status == "Running":
                by_name[p.node].pods += 1
        usage = {tuple(f[:2]): f[2:] for f in (x.split() for x in sec.get("podtop", []))
                 if len(f) == 4}
        for p in self.pods:
            p.cpu, p.mem = usage.get((p.ns, p.name), ("", ""))
        for line in sec.get("spec", []):
            f = line.split()
            if len(f) == 4 and f[0] in by_name:
                n = by_name[f[0]]
                n.cores, n.memory, n.arch = f[1], f[2], f[3]
        for line in sec.get("cpu", []):
            name, _, model = line.partition("|")
            if name in by_name:
                by_name[name].model = re.sub(r"\((R|TM|r|tm)\)|\bCPU\b|\s@.*", "", model)
                by_name[name].model = " ".join(by_name[name].model.split())
        for line in sec.get("work", []):
            f = line.split()
            if len(f) < 4 or "/" not in f[1]:
                continue
            kind, name = f[1].split("/", 1)
            if kind.startswith("daemonset"):
                if len(f) < 7 or not (f[2].isdigit() and f[4].isdigit()):
                    continue
                have, want = int(f[4]), int(f[2])
            else:
                m = re.fullmatch(r"(\d+)/(\d+)", f[2])
                if not m:
                    continue
                have, want = int(m[1]), int(m[2])
            self.work.append((f[0], name, have, want))
        self.hosts = sorted({h for h in (x.strip() for x in sec.get("hosts", []))
                             if "." in h and "*" not in h
                             and not h.endswith((".local", ".lan"))})
        self.events = []
        for line in sec.get("events", []):
            f = line.split(None, 5)
            if len(f) == 6:
                self.events.append((f[1], f[0], f[3], f[4], f[5]))
        self.metrics(" ".join(sec.get("metrics", [])))

    def metrics(self, text):
        try:
            rows = json.loads(text)["data"]["result"]
        except (ValueError, KeyError, TypeError):
            return
        for row in rows:
            lab = row.get("metric", {})
            host = lab.get("instance", "").rsplit(":", 1)[0]
            node = next((n for n in self.nodes if host in (n.ip, n.name)), None)
            if node is None:
                continue
            kind = lab.get("q")
            if kind == "dmi":
                words = [w for w in (lab.get("system_vendor", ""), lab.get("product_name", ""))
                         if w and "filled" not in w.lower() and w.lower() != "default string"
                         and "system manufacturer" not in w.lower() and "system product" not in w.lower()]
                node.computer = " ".join(words)
            elif kind == "mac":
                mac = lab.get("address", "").lower()
                if re.fullmatch(r"([0-9a-f]{2}:){5}[0-9a-f]{2}", mac) and mac.strip("0:"):
                    node.macs.append(mac)
            elif kind == "drive":
                node.drives.append((lab.get("device", ""), lab.get("model", "").replace("_", " ").strip()))
            else:
                try:
                    value = float(row["value"][1])
                except (ValueError, KeyError, IndexError):
                    continue
                if value == value:          # geen NaN
                    node.metrics[kind] = value
        for n in self.nodes:
            n.drives.sort()
            n.macs.sort()
            if "temp" in n.metrics:
                n.temp = round(n.metrics["temp"])


class NoRedirect(urllib.request.HTTPRedirectHandler):
    def redirect_request(self, *a, **k):
        return None


def check_site(host):
    """Geeft (goed, tekst, milliseconden)."""
    t0 = time.monotonic()
    req = urllib.request.Request("https://%s/" % host,
                                 headers={"User-Agent": "waakhond/1.0"})
    location = ""
    try:
        with urllib.request.build_opener(NoRedirect).open(req, timeout=15) as r:
            code = r.status
    except urllib.error.HTTPError as e:
        code, location = e.code, e.headers.get("Location") or ""
        e.close()
    except urllib.error.URLError as e:
        if isinstance(e.reason, ssl.SSLCertVerificationError):
            return False, "certificaat geweigerd (klok juist?)", None
        return False, "onbereikbaar", None
    except Exception:
        return False, "geen antwoord", None
    ms = int((time.monotonic() - t0) * 1000)
    if "cloudflareaccess.com" in location:
        return True, "achter login", ms     # zegt niets over de app erachter
    return code < 500, "HTTP %d" % code, ms


class State:
    def __init__(self):
        self.lock = threading.Lock()
        self.snap, self.seen, self.error = None, 0.0, "verbinden..."
        self.sites, self.fails = {}, {}
        self.log, self.known = [], None
        self.raw, self.confirmed = None, {}
        self.history, self.keep, self.last_sec = {}, {}, None
        self.version, self.started = 0, time.monotonic()
        self.proc, self.stop, self.guard = None, False, None
        try:
            with open(LOG, encoding="utf-8") as f:
                for line in f.readlines()[-60:]:
                    when, _, rest = line.rstrip("\n").partition("|")
                    good, _, text = rest.partition("|")
                    self.log.append((when, good == "1", text))
        except OSError:
            pass

    def note(self, good, text):
        row = (time.strftime("%d/%m %H:%M"), good, text)
        self.log = self.log[-200:] + [row]
        try:
            os.makedirs(os.path.dirname(LOG), exist_ok=True)
            if os.path.exists(LOG) and os.path.getsize(LOG) > 1000000:
                os.replace(LOG, LOG + ".1")
            with open(LOG, "a", encoding="utf-8") as f:
                f.write("%s|%d|%s\n" % (row[0], good, text))
        except OSError:
            pass

    def online(self):
        return self.snap is not None and time.monotonic() - self.seen < STALE

    def problems(self):
        """{sleutel: (ernst, tekst)}, ernst 2 = rood, 1 = geel."""
        out = {}
        if not self.online():
            out["link"] = (2, "Geen verbinding met de cluster: " + self.error)
        elif self.snap:
            out.update(self.confirmed)
        for h, (good, text, _) in self.sites.items():
            if not good and self.fails.get(h, 0) >= 2:
                out["site " + h] = (2, "%s: %s" % (h, text))
        return out

    def accept(self, snap):
        """Neemt een meting over. Diensten en pods tellen pas als probleem als ze
        twee metingen na elkaar fout zijn, anders meldt elke update een storing."""
        raw = self.inspect(snap)
        before = raw if self.raw is None else self.raw
        self.confirmed = {k: v for k, v in raw.items()
                          if k in before or k.startswith("node ")}
        self.raw, self.snap, self.seen = raw, snap, time.monotonic()
        for n in snap.nodes:                # een uur geschiedenis voor de grafieken
            self.history.setdefault(n.name, collections.deque(maxlen=3600 // EVERY)).append((n.cpu, n.mem))

    @staticmethod
    def inspect(s):
        out = {}
        if s:
            for n in s.nodes:
                if not n.ok:
                    out["node " + n.name] = (2, "Node %s is %s" % (n.name, n.status))
                elif "SchedulingDisabled" in n.status:
                    out["cordon " + n.name] = (1, "Node %s neemt geen nieuwe pods aan" % n.name)
                if n.temp is not None and n.temp >= 85:
                    out["temp " + n.name] = (1, "Node %s is %d graden" % (n.name, n.temp))
                if n.mem is not None and n.mem >= 90:
                    out["mem " + n.name] = (1, "Node %s: geheugen %d%% vol" % (n.name, n.mem))
            for ns, name, have, want in s.work:
                if have < want:
                    out["work %s/%s" % (ns, name)] = (
                        2 if have == 0 else 1,
                        "%s/%s: %d van %d draaien" % (ns, name, have, want))
            for p in s.pods:
                key = "pod %s/%s" % (p.ns, p.name)
                if p.bad:
                    out[key] = (1, "Pod %s/%s: %s" % (
                        p.ns, p.name, p.status if p.status != "Running" else "niet klaar"))
                elif p.shaky:
                    out[key] = (1, "Pod %s/%s herstartte onlangs (%dx)" % (
                        p.ns, p.name, p.restarts))
        return out

    def update_log(self):
        """Schrijft alleen veranderingen op, niet elke meting."""
        if self.snap is None:
            return
        now = self.problems()
        if self.known is None:
            self.known = {}
            self.note(True, "Waakhond gestart")
        # Zonder verbinding weten we niets over de rest: laat die staan.
        blind = "link" in now
        for k, (_, text) in now.items():
            if k not in self.known:
                self.note(False, text)
        for k, (_, text) in list(self.known.items()):
            if k not in now:
                if blind and not k.startswith("site "):
                    now[k] = self.known[k]
                else:
                    self.note(True, "Opgelost: " + text)
        self.known = now

    def reader(self):
        custom = os.environ.get("WAAKHOND_CMD")
        script = "bash -c " + shlex.quote(REMOTE)
        cmd = shlex.split(custom) + [script] if custom else [
            "ssh", "-T", "-o", "BatchMode=yes", "-o", "ConnectTimeout=25",
            "-o", "ServerAliveInterval=15", "-o", "ServerAliveCountMax=3",
            HOST, script]
        wait = 5
        while not self.stop:
            try:
                proc = subprocess.Popen(
                    cmd, stdin=subprocess.PIPE, stdout=subprocess.PIPE,
                    stderr=subprocess.PIPE, encoding="utf-8", errors="replace",
                    start_new_session=True)
            except OSError as e:
                with self.lock:
                    self.error = "kan ssh niet starten: %s" % e.strerror
                time.sleep(30)
                continue
            self.proc, self.started = proc, time.monotonic()
            last_err = []

            def drain(pipe=proc.stderr, keep=last_err):
                for line in pipe:
                    if line.strip():
                        keep[:] = [line.strip()]
            t = threading.Thread(target=drain, daemon=True)
            t.start()
            sec, cur, failed = {}, None, False
            for line in proc.stdout:
                line = line.rstrip("\r\n")
                if line == "@@end":
                    with self.lock:
                        if failed or not sec.get("nodes"):
                            self.error = (sec.get("nodes") or ["geen antwoord van kubectl"])[-1]
                        else:
                            self.last_sec = dict(sec)
                            self.accept(Snapshot(dict(sec, **self.keep)))
                            self.error, wait = "", 5
                        self.update_log()
                        self.version += 1
                    sec, cur, failed = {}, None, False
                elif line == "@@specend":
                    with self.lock:
                        self.keep.update({k: v for k, v in sec.items() if v})
                        if self.snap and self.last_sec:
                            self.snap = Snapshot(dict(self.last_sec, **self.keep))
                            self.version += 1
                    sec, cur = {}, None
                elif line == "@@fail":
                    failed = True
                elif line.startswith("@@"):
                    cur = sec.setdefault(line[2:], [])
                elif cur is not None and line:
                    cur.append(line)
            proc.wait()
            t.join(2)
            with self.lock:
                self.error = last_err[0] if last_err else "verbinding gesloten"
                self.version += 1
            for _ in range(wait):
                if self.stop:
                    return
                time.sleep(1)
            wait = min(wait * 2, 60)

    def minder(self):
        """Breekt een verbinding af die blijft hangen."""
        while not self.stop:
            time.sleep(5)
            p = self.proc
            if p and p.poll() is None:
                fresh = max(self.seen, self.started)
                if time.monotonic() - fresh > STALE:
                    p.kill()
            with self.lock:
                self.update_log()

    def checker(self):
        while not self.stop:
            with self.lock:
                hosts = list(self.snap.hosts) if self.snap else []
            res = {}

            def work(h):
                res[h] = check_site(h)
            for i in range(0, len(hosts), 4):
                ts = [threading.Thread(target=work, args=(h,), daemon=True)
                      for h in hosts[i:i + 4]]
                for t in ts:
                    t.start()
                for t in ts:
                    t.join(40)
            with self.lock:
                self.sites = {h: res.get(h, (False, "geen antwoord", None)) for h in hosts}
                self.fails = {h: 0 if self.sites[h][0] else self.fails.get(h, 0) + 1
                              for h in hosts}
                self.update_log()
                self.version += 1
            for _ in range(SITES_EVERY if hosts else 3):
                if self.stop:
                    return
                time.sleep(1)

    def start(self):
        for job in (self.reader, self.minder, self.checker):
            threading.Thread(target=job, daemon=True).start()

    def close(self):
        self.stop = True
        if self.proc and self.proc.poll() is None:
            self.proc.terminate()

    def refresh(self):
        try:
            self.proc.stdin.write("\n")
            self.proc.stdin.flush()
        except (AttributeError, OSError, ValueError):
            pass


def own_status():
    bits = [os.uname().nodename]
    try:
        bits.append("load %.2f" % os.getloadavg()[0])
        with open("/proc/meminfo") as f:
            mem = {l.split(":")[0]: int(l.split()[1]) for l in f}
        bits.append("RAM %d/%d MB" % ((mem["MemTotal"] - mem["MemAvailable"]) // 1024,
                                      mem["MemTotal"] // 1024))
        with open("/proc/uptime") as f:
            up = int(float(f.read().split()[0]))
        bits.append("aan sinds %dd %02du%02d" % (up // 86400, up % 86400 // 3600, up % 3600 // 60))
    except (OSError, KeyError, ValueError):
        pass
    return "      ".join(bits)


def summary(state):
    """Geeft (ernst, titel, problemen) voor bovenaan het scherm."""
    probs = sorted(state.problems().values(), key=lambda p: (-p[0], p[1]))
    if state.snap is None and state.error == "verbinden...":
        return 1, "Verbinden", []
    if not state.online():
        return 2, "Geen verbinding", probs
    if not probs:
        return 0, "Alles draait", []
    return probs[0][0], "%d %s" % (len(probs), "probleem" if len(probs) == 1 else "problemen"), probs
