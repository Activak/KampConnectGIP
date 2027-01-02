"""Pods beheren: logs ophalen, zien waarom iets crashte, en diensten herstarten."""
import calendar
import os
import re
import shlex
import subprocess
import time

from kern import HOST

LINES = 400
NAME = re.compile(r"[a-z0-9]([a-z0-9.-]{0,251}[a-z0-9])?")
ANSI = re.compile(r"\x1b\[[0-9;?]*[A-Za-z]")
LINE = re.compile(r"(?:\[pod/[^/\]]+/([^\]]+)\] )?(\d{4}-\d\d-\d\dT\d\d:\d\d:\d\d)\S* ?(.*)", re.S)
ERROR = re.compile(r"(?<!0 )\b(errors?|fail(ed|ure)?|fatal|critical|crit|panic|unhandled)\b(?!\s*[=:]\s*(0|null|none|false)\b)"
                   r"|\w*Exception\b", re.I)
WARN = re.compile(r"\bwarn(ing)?\b", re.I)


def remote(script, timeout=60):
    """Voert een bash-script uit op de server. Geeft (gelukt, uitvoer, fout)."""
    script = "bash -c " + shlex.quote('K="sudo -n kubectl"\n' + script)
    custom = os.environ.get("WAAKHOND_CMD")
    cmd = shlex.split(custom) + [script] if custom else [
        "ssh", "-T", "-o", "BatchMode=yes", "-o", "ConnectTimeout=25", HOST, script]
    try:
        r = subprocess.run(cmd, stdin=subprocess.DEVNULL, capture_output=True, timeout=timeout)
    except subprocess.TimeoutExpired:
        return False, "", "de server antwoordt niet op tijd"
    except OSError as e:
        return False, "", "ssh start niet: %s" % e.strerror
    out, err = (b.decode("utf-8", "replace").strip("\n") for b in (r.stdout, r.stderr))
    return r.returncode == 0, out, (err.splitlines() or ["onbekende fout"])[-1]


def check(*names):
    for n in names:
        if not NAME.fullmatch(n):
            raise ValueError("ongeldige naam: %r" % n)


def parse(text):
    """Maakt van ruwe logs een lijst (tijd, container, ernst, tekst). Ingesprongen regels,
    zoals een stacktrace of het bericht onder "fail:", krijgen de ernst van de regel erboven."""
    rows, level = [], 0
    for raw in ANSI.sub("", text).splitlines():
        m = LINE.match(raw)
        box, when, body = (m[1] or "", m[2], m[3]) if m else ("", "", raw)
        body = body.replace("\t", "    ").rstrip()
        if not body:
            continue
        if when:
            when = time.strftime("%H:%M:%S", time.localtime(calendar.timegm(time.strptime(when, "%Y-%m-%dT%H:%M:%S"))))
        own = 2 if ERROR.search(body) else 1 if WARN.search(body) else 0
        level = max(own, level) if body[0] == " " and rows else own
        rows.append((when, box, level, body))
    return rows


def reasons(text):
    """Leest uit de status waarom containers wachten of laatst stopten."""
    out = []
    for line in text.splitlines():
        f = line.split("|", 5)
        if len(f) < 6:
            continue
        name, code, why, when, waiting, message = (v.strip() for v in f)
        if code and code != "0" or why == "OOMKilled":
            extra = {"OOMKilled": "te weinig geheugen", "Error": "fout in het programma"}.get(why, why)
            stamp = ""
            try:
                stamp = time.strftime(" op %d/%m om %H:%M", time.localtime(
                    calendar.timegm(time.strptime(when, "%Y-%m-%dT%H:%M:%SZ"))))
            except ValueError:
                pass
            out.append("%s stopte%s met code %s (%s)" % (name, stamp, code, extra))
        if waiting and waiting not in ("CrashLoopBackOff", "ContainerCreating", "PodInitializing"):
            out.append("%s wacht: %s %s" % (name, waiting, message))
    return out


STATUS = ('{range .status.%s[*]}{.name}|{.lastState.terminated.exitCode}|{.lastState.terminated.reason}|'
          '{.lastState.terminated.finishedAt}|{.state.waiting.reason}|{.state.waiting.message}{"\\n"}{end}')


class Logs:
    """De logs van een pod, nu en van voor de laatste crash."""

    def __init__(self, ns, name):
        check(ns, name)
        self.ns, self.name = ns, name
        self.now, self.before, self.why = [], [], []
        self.old, self.only, self.back = False, False, 0
        self.at = ""

    def load(self):
        """Haalt alles in een keer op. Geeft None, of de fout."""
        ok, out, err = remote('''
echo @@why; $K get pod -n NS POD -o jsonpath='%s%s' || exit 1
echo; echo @@now; $K logs -n NS POD --all-containers --prefix --timestamps --tail=%d --limit-bytes=300000 2>&1
echo; echo @@before; $K logs -n NS POD --all-containers --prefix --timestamps --tail=%d --limit-bytes=300000 --previous 2>/dev/null
exit 0''' .replace("NS", shlex.quote(self.ns)).replace("POD", shlex.quote(self.name))
                              % (STATUS % "initContainerStatuses", STATUS % "containerStatuses", LINES, LINES))
        if not ok:
            return "Die pod bestaat niet meer." if "not found" in err.lower() else "Dat lukte niet: " + err
        part = re.split(r"^@@(why|now|before)$", out, flags=re.M)
        part = dict(zip(part[1::2], part[2::2]))
        self.why = reasons(part.get("why", ""))
        self.now, self.before = parse(part.get("now", "")), parse(part.get("before", ""))
        self.at, self.back = time.strftime("%H:%M:%S"), 0
        return None

    def rows(self):
        rows = self.before if self.old else self.now
        return [r for r in rows if r[2] == 2] if self.only else rows


def restart(pods):
    """Herstart de diensten achter deze pods, elke dienst een keer.
    Geeft (herstarte diensten, fouten)."""
    for ns, name in pods:
        check(ns, name)
    words = " ".join(shlex.quote("%s/%s" % p) for p in pods)
    ok, out, err = remote(r'''
seen=" "
owner() { $K get -n "$1" "$2" -o jsonpath='{.metadata.ownerReferences[0].kind}/{.metadata.ownerReferences[0].name}' 2>/dev/null; }
for item in WORDS; do
  ns=${item%%/*}; pod=${item#*/}
  o=$(owner "$ns" "pod/$pod")
  case $o in ReplicaSet/*) o=$(owner "$ns" "$o");; esac
  case $o in
    Deployment/*|StatefulSet/*|DaemonSet/*)
      case $seen in *" $ns/$o "*) continue;; esac
      seen="$seen$ns/$o "
      if e=$($K rollout restart -n "$ns" "$o" 2>&1); then echo "ok|$ns/${o#*/}"; else echo "fout|${o#*/}: $e" | head -1; fi;;
    *) echo "fout|$pod hoort niet bij een dienst, dus die herstart ik niet";;
  esac
done'''.replace("WORDS", words), 120)
    done = [l[3:] for l in out.splitlines() if l.startswith("ok|")]
    bad = [l[5:] for l in out.splitlines() if l.startswith("fout|")]
    if not ok and not done and not bad:
        bad = [err]
    return done, bad


def follow(ns, name):
    """Opdracht om de logs live te volgen, in een terminal."""
    check(ns, name)
    return ["ssh", "-t", HOST, "sudo -n kubectl logs -f -n %s %s --all-containers --tail=60" % (ns, name)]
