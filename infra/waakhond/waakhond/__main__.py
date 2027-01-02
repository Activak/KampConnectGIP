"""KampConnect Waakhond: statusscherm voor de cluster.

  waakhond                     start het scherm
  waakhond --tekst             tekstversie, bijvoorbeeld via SSH
  waakhond --png BESTAND [pods|meldingen|bewaking|badges|NODE] [licht]
                               bewaar het scherm als afbeelding
  waakhond --install [NAAM]    start vanzelf bij het opstarten (als root)
  waakhond --uninstall         zet dat weer uit (als root)
"""
import os
import sys
import time

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

from bewaking import Guard  # noqa: E402
from kern import State  # noqa: E402


def main():
    args = sys.argv[1:]
    if args[:1] in (["--install"], ["--uninstall"]):
        import installatie
        return installatie.install(args[1:]) if args[0] == "--install" else installatie.uninstall()
    if args[:1] == ["--png"] and len(args) in (2, 3, 4):
        import beeld
        state = State()
        state.guard = Guard(state)
        state.start()
        end = time.monotonic() + 60
        while time.monotonic() < end and not (state.snap and state.keep
                                                and (state.sites or not state.snap.hosts)):
            time.sleep(0.5)
        what = [a for a in args[2:] if a != "licht"]
        beeld.picture(state, args[1], view={"": 1, "pods": 2, "meldingen": 3, "bewaking": 4, "badges": 5}.get("".join(what), "".join(what)),
                      light="licht" in args[2:])
        return state.close()
    if args not in ([], ["--tekst"]):
        sys.exit(__doc__)
    if os.environ.get("WAAKHOND_TERMINAL") and not args:
        sys.exit("De waakhond draait al. Typ exit om ernaar terug te gaan.")
    if not sys.stdout.isatty():
        sys.exit("Start dit in een terminal.")
    state = State()
    # Alleen het echte scherm bewaakt. Anders meldt een tweede venster alles dubbel.
    guard = state.guard = Guard(state)
    state.start()
    try:
        if not args:
            try:
                import beeld
                if beeld.on_console():
                    guard.start()
                    return beeld.run(state)
            except (ImportError, OSError) as e:
                print("Geen grafisch scherm (%s), ik toon de tekstversie." % e)
                time.sleep(2)
        import tekst
        tekst.run(state)
    except KeyboardInterrupt:
        pass
    finally:
        state.close()


if __name__ == "__main__":
    main()
