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
