#!/usr/bin/env python3
"""Ergänzt den Welt-Export (husum_lowfi.json) um die Texturliste des Unity-Projekts.

Welche Textur ein Material zeigt, ist eine Darstellungsfrage des Spiels. Deshalb steht
die Zuordnung hier (unity/Assets/Husum/Texturen/herkunft.yaml) und nicht in der Welt.

Aufruf:  uv run --with pyyaml tools/texturen_einbinden.py unity/Assets/Husum/Generiert/husum_lowfi.json
"""

import json
import sys
from pathlib import Path

import yaml

WURZEL = Path(__file__).resolve().parent.parent
HERKUNFT = WURZEL / "unity/Assets/Husum/Texturen/herkunft.yaml"


def main() -> int:
    ziel = Path(sys.argv[1])
    daten = json.loads(ziel.read_text(encoding="utf-8"))
    texturen = yaml.safe_load(HERKUNFT.read_text(encoding="utf-8"))["texturen"]
    daten["texturen"] = [
        {"material": verwendung, "id": t["id"], "kachel_m": t["kachel_m"],
         "kachel_y_m": t.get("kachel_y_m", t["kachel_m"]), "toenung": toenung}
        for t in texturen
        for verwendung, toenung in [(t["verwendung"], t.get("toenung", "#ffffff"))]
        + list((t.get("weitere_verwendung") or {}).items())
    ]
    ziel.write_text(json.dumps(daten, ensure_ascii=False, separators=(",", ":")), encoding="utf-8")
    print(f"{len(daten['texturen'])} Texturzuordnungen → {ziel}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
