#!/usr/bin/env python3
"""Maakt waakhond.pyz: alles in één bestand, met logo en lettertypes uit de app."""
import pathlib
import shutil
import tempfile
import zipapp

here = pathlib.Path(__file__).resolve().parent
assets = here.parents[1] / "apps/mobile/assets"
with tempfile.TemporaryDirectory() as tmp:
    app = pathlib.Path(tmp, "app")
    shutil.copytree(here / "waakhond", app, ignore=shutil.ignore_patterns("__pycache__"))
    (app / "middelen").mkdir()
    (app / "middelen/__init__.py").touch()
    shutil.copy(assets / "images/logo_wide.png", app / "middelen")
    for font in (assets / "fonts").glob("*.ttf"):
        shutil.copy(font, app / "middelen")
    zipapp.create_archive(app, here / "waakhond.pyz", "/usr/bin/env python3", compressed=True)
print("Gemaakt:", here / "waakhond.pyz")
