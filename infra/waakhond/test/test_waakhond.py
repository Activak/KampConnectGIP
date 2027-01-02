"""Tests voor de waakhond. Uitvoeren: python3 -m unittest discover -s test"""
import pathlib
import sys
import tempfile
import unittest
from unittest import mock

sys.path.insert(0, str(pathlib.Path(__file__).resolve().parents[1] / "waakhond"))
import kern  # noqa: E402

NODES = ["server-1   Ready   control-plane   17d   v1.35.2+k3s1   10.0.0.1   <none>   Linux",
         "worker-1   Ready   <none>   17d   v1.35.2+k3s1   10.0.0.2   <none>   Linux"]


def pod(status, ready="1/1", age="3d2h", restarts="0", name="web-1"):
    return "demo   %s   %s   %s   %s   %s   10.1.0.7   worker-1   <none>   <none>" % (
        name, ready, status, restarts, age)


def snap(**sec):
    return kern.Snapshot(dict({"nodes": NODES}, **sec))


class Lezen(unittest.TestCase):
    def test_nodes_en_verbruik(self):
        s = snap(top=["server-1   412m   10%   3120Mi   41%", "worker-1   <unknown>   <unknown>   <unknown>   <unknown>"],
                 metrics=['{"data":{"result":[{"metric":{"instance":"10.0.0.2:9100","q":"temp"},"value":[1.5,"52.5"]}]}}'],
                 pods=[pod("Running")])
        self.assertEqual((s.nodes[0].cpu, s.nodes[0].mem, s.nodes[0].server), (10, 41, True))
        self.assertEqual((s.nodes[1].cpu, s.nodes[1].temp, s.nodes[1].pods), (None, 52, 1))

    def test_onderdelen(self):
        s = snap(nodes=[NODES[1].replace("Linux", "Ubuntu 26.04 LTS   7.0.0-15-generic   containerd://2"), NODES[0]],
                 spec=["worker-1   4   8048576Ki   amd64"], cpu=["worker-1| Intel(R) Core(TM) i5-6500 CPU @ 3.20GHz"],
                 pods=[pod("Running")], podtop=["demo   web-1   250m   120Mi"],
                 metrics=['{"data":{"result":[{"metric":{"instance":"10.0.0.2:9100","q":"dmi","system_vendor":"HP",'
                          '"product_name":"To be filled by O.E.M."},"value":[1,"1"]}]}}'])
        n = s.nodes[1]
        self.assertEqual([x.name for x in s.nodes], ["server-1", "worker-1"])
        self.assertEqual((n.system, n.kernel, n.cores, n.model, n.computer),
                         ("Ubuntu 26.04 LTS", "7.0.0-15-generic", "4", "Intel Core i5-6500", "HP"))
        self.assertEqual((s.pods[0].cpu, s.pods[0].mem), ("250m", "120Mi"))

    def test_diensten(self):
        s = snap(work=["demo   deployment.apps/web   0/1   1   0   6d", "demo   statefulset.apps/db   1/1   6d",
                       "demo   daemonset.apps/exp   5   5   4   5   4   <none>   12d"])
        self.assertEqual(s.work, [("demo", "web", 0, 1), ("demo", "db", 1, 1), ("demo", "exp", 4, 5)])

    def test_pods(self):
        goed = [pod("Running"), pod("Completed", "0/1"), pod("ContainerCreating", "0/1", "20s"),
                pod("Terminating", "0/1"), pod("Error", "0/1", "2d")]
        fout = [pod("CrashLoopBackOff", "0/1", "40m", "12 (2m10s ago)"), pod("Running", "0/1"),
                pod("ContainerCreating", "0/1", "30m"), pod("Error", "0/1", "10m")]
        self.assertEqual([kern.Pod(p).bad for p in goed + fout], [False] * 5 + [True] * 4)
        self.assertTrue(kern.Pod(pod("Running", restarts="3 (5m ago)")).shaky)
        self.assertFalse(kern.Pod(pod("Running", restarts="3 (5d ago)")).shaky)

    def test_zoeken(self):
        pods = snap(pods=[pod("Running", name="camp-1"), pod("CrashLoopBackOff", "0/1", name="camp-2"), pod("Running", name="web-1")]).pods
        zoek = lambda q: [p.name for p in kern.search(pods, q)]
        self.assertEqual(zoek("CAMP"), ["camp-1", "camp-2"])
        self.assertEqual(zoek("camp crash"), ["camp-2"])
        self.assertEqual(len(zoek("worker-1")), 3)
        self.assertEqual(zoek("niets"), [])

    def test_wildcards_worden_niet_gecontroleerd(self):
        self.assertEqual(snap(hosts=["app.example.com", "*.example.com", "db.local", ""]).hosts, ["app.example.com"])


class Problemen(unittest.TestCase):
    def setUp(self):
        self.tmp = tempfile.TemporaryDirectory()
        self.addCleanup(self.tmp.cleanup)
        p = mock.patch.object(kern, "LOG", self.tmp.name + "/log")
        p.start()
        self.addCleanup(p.stop)
        self.st = kern.State()
        self.goed = {"work": ["demo   deployment.apps/web   1/1   1   1   6d"]}
        self.fout = {"work": ["demo   deployment.apps/web   0/1   1   0   6d"]}

    def meet(self, **sec):
        self.st.accept(snap(**sec))
        self.st.update_log()
        return list(self.st.problems())

    def test_korte_onderbreking_is_geen_probleem(self):
        self.assertEqual(self.meet(**self.goed), [])
        self.assertEqual(self.meet(**self.fout), [])
        self.assertEqual(self.meet(**self.goed), [])
        self.assertEqual(len(self.st.log), 1)

    def test_blijvende_storing_en_herstel(self):
        self.meet(**self.goed)
        self.meet(**self.fout)
        self.assertEqual(self.meet(**self.fout), ["work demo/web"])
        self.assertEqual(self.meet(**self.goed), [])
        self.assertEqual([e[1] for e in self.st.log], [True, False, True])

    def test_node_weg_telt_meteen(self):
        self.meet()
        self.assertEqual(self.meet(nodes=[NODES[0], NODES[1].replace("Ready", "NotReady")]), ["node worker-1"])

    def test_zonder_verbinding_geen_vals_herstel(self):
        self.meet(**self.fout)
        self.st.seen -= kern.STALE + 1
        self.st.update_log()
        self.assertIn("work demo/web", self.st.known)
        self.assertFalse(any("Opgelost" in e[2] for e in self.st.log))


class Bewaking(unittest.TestCase):
    def setUp(self):
        import bewaking
        self.b = bewaking
        conf = dict(push=True, sound=False, wake=True, quiet=[22, 8], topic="x", server="", macs={"worker-1": ["aa:bb:cc:dd:ee:ff"]})
        self.g = bewaking.Guard(None, conf)
        self.nodes = snap(nodes=[NODES[0], NODES[1].replace("Ready", "NotReady")]).nodes
        self.weg = {"node worker-1": (2, "Node worker-1 is NotReady")}

    def doe(self, t, known, nodes=None, online=True):
        return self.g.decide(t, known, nodes or self.nodes, online)

    def test_korte_herstart_geeft_niets(self):
        self.assertEqual(self.doe(0, self.weg), ([], [], []))
        self.assertEqual(self.doe(60, {}), ([], [], []))
        self.assertEqual(self.doe(130, self.weg), ([], [], []))

    def test_melden_wekken_en_herstel(self):
        self.doe(0, self.weg)
        new, _, rise = self.doe(120, self.weg)
        self.assertEqual((len(new), rise), (1, [("worker-1", 1)]))
        self.assertEqual(self.doe(125, self.weg), ([], [], []))
        gewekt = [self.doe(t, self.weg)[2] for t in range(420, 3000, 60)]
        self.assertEqual([r for r in gewekt if r], [[("worker-1", 2)], [("worker-1", 3)]])
        self.assertEqual(self.doe(3000, {})[1], [])
        self.assertEqual(len(self.doe(3060, {})[1]), 1)
        self.assertEqual(self.doe(3120, {}), ([], [], []))

    def test_pauze_of_uitgezet_wekt_niet(self):
        pauze = snap(nodes=[NODES[1].replace("Ready", "NotReady,SchedulingDisabled")]).nodes
        self.doe(0, self.weg, pauze)
        self.assertEqual(self.doe(200, self.weg, pauze)[2], [])
        self.g.config["wake"] = False
        self.assertEqual(self.doe(300, self.weg)[2], [])

    def test_gele_problemen_tellen_niet(self):
        geel = {"pod a/b": (1, "Pod a/b: CrashLoopBackOff")}
        self.doe(0, geel)
        self.assertEqual(self.doe(999, geel), ([], [], []))

    def test_stille_uren(self):
        stil = [u for u in range(24) if self.b.quiet_now({"quiet": [22, 8]}, u)]
        self.assertEqual(stil, [0, 1, 2, 3, 4, 5, 6, 7, 22, 23])
        self.assertFalse(self.b.quiet_now({"quiet": [0, 0]}, 0))

    def test_geluid_is_geldige_wav(self):
        import io
        import wave
        with wave.open(io.BytesIO(self.b.tune([(440, .1)]))) as w:
            self.assertEqual((w.getnchannels(), w.getsampwidth(), w.getnframes()), (2, 2, 4410))


class Beheer(unittest.TestCase):
    def setUp(self):
        import beheer
        self.b = beheer

    def test_logs_lezen(self):
        rows = self.b.parse("[pod/camp-1/camp] 2027-01-02T10:00:00.123Z \x1b[32minfo\x1b[0m: Start[0]\n"
                            "[pod/camp-1/camp] 2027-01-02T10:00:01.1Z fail: Camp.Service[1]\n"
                            "[pod/camp-1/camp] 2027-01-02T10:00:01.1Z       Geen verbinding met postgres\n"
                            "[pod/camp-1/camp] 2027-01-02T10:00:02Z warn: Traag\n"
                            "[pod/camp-1/camp] 2027-01-02T10:00:03Z klaar, 0 errors\n")
        self.assertEqual([r[2] for r in rows], [0, 2, 2, 1, 0])
        self.assertEqual((rows[0][1], rows[0][3]), ("camp", "info: Start[0]"))

    def test_reden_van_crash(self):
        r = self.b.reasons("camp|139|Error|2027-01-02T10:00:00Z|CrashLoopBackOff|back-off\nweb||||ImagePullBackOff|geen image\nok|||||")
        self.assertEqual(len(r), 2)
        self.assertIn("code 139", r[0])
        self.assertIn("ImagePullBackOff", r[1])

    def test_geen_rare_namen(self):
        for naam in ("-n", "a b", "x;reboot", "$(id)", "../x"):
            with self.assertRaises(ValueError):
                self.b.Logs("demo", naam)


class Toegang(unittest.TestCase):
    def setUp(self):
        import toegang
        self.t = toegang

        class Conf(dict):
            def save(self):
                pass
        self.a = toegang.Access(Conf(badges=[], salt=""))

    def test_nummers(self):
        n = self.t.normalise
        self.assertEqual(n("0012345678\n"), "0012345678")
        self.assertEqual(n("\u00e0\u00e0&\u00e9\"'(\u00a7\u00e8!\n"), "0012345678")     # azerty
        self.assertEqual(n("04:A3:1B:9F\n"), "04a31b9f")
        for geen in ("dddddddddd", "1", "12345", "hallo daar", "\x1b[A"):
            self.assertIsNone(n(geen))

    def test_badge_opent_en_sluit_vanzelf(self):
        self.a.add("0012345678", "Xander")
        self.assertNotIn("0012345678", repr(self.a.config))
        self.assertEqual(self.a.tap("0012345678", 100), "Xander")
        self.assertTrue(self.a.open(399))
        self.assertFalse(self.a.open(401))

    def test_te_veel_foute_badges(self):
        self.a.add("0012345678", "Xander")
        for _ in range(5):
            self.assertIsNone(self.a.tap("0099999999", 100))
        self.assertIsNone(self.a.tap("0012345678", 130))
        self.assertEqual(self.a.tap("0012345678", 161), "Xander")

    def test_toetsen_splitsen(self):
        try:
            import beeld
        except ImportError:
            self.skipTest("Pillow niet beschikbaar")
        self.assertEqual(beeld.split_keys("a\x1b[[B\x1b[A\x1b[17~\x1bOPb\x1b"),
                         ["a", "\x1b[[B", "\x1b[A", "\x1b[17~", "\x1bOP", "b", "\x1b"])


class Kleuren(unittest.TestCase):
    def test_bytevolgorde(self):
        try:
            import beeld
        except ImportError:
            self.skipTest("Pillow of framebuffer niet beschikbaar")
        fb = object.__new__(beeld.Framebuffer)
        fb.shift = 16, 8, 0
        for soort, orde in (("little", "BGRX"), ("big", "XRGB")):
            with mock.patch.object(beeld.sys, "byteorder", soort):
                self.assertEqual(fb.order(), orde)
        im = beeld.Image.new("RGB", (1, 1), (1, 2, 3))
        self.assertEqual(beeld.pack(im, "XRGB"), bytes((0, 1, 2, 3)))


if __name__ == "__main__":
    unittest.main()
