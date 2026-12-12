# Husum 1710 – Spiel

Begehbares Modell der Stadt Husum im Jahr 1710. Dieses Repository macht aus der
beschriebenen Welt ein Spiel. Derzeit: ein Low-Fi-Prototyp in Unity mit
Belegstufen-Modus. Die Entwicklung ruht vorerst; die Wahl der Engine (Unity oder
Unreal) ist offen.

## Drei Repositories

| Repository | Inhalt |
|---|---|
| [Forschung](https://github.com/smichaelsen/husum-1710-forschung) | Quellen, Auswertung, belegte Fakten (`gesichert`, `wahrscheinlich`) |
| [Welt](https://github.com/smichaelsen/husum-1710-welt) | ein mögliches, vollständiges Husum 1710: Forschung plus gekennzeichnete Erfindungen |
| **Spiel** (hier) | Engine-Projekt, Darstellung, Spielmechanik |

Daten fließen nur in diese Richtung. Das Spiel liest einen versionierten Export der
Welt (Release-Archiv eines Git-Tags) und verändert ihn nie. Jedes Bauteil trägt
Feature-ID, Attribut, Belegstufe und Autor, damit der Belegstufen-Modus zeigen kann,
was belegt und was erfunden ist.

## Bauen

```sh
tools/build_unity.sh [--test] [EXPORT]   # EXPORT: Export-Ordner oder Release-Archiv der Welt
```

Ohne Angabe wird `$HUSUM_WELT_EXPORT` verwendet, sonst das in `welt.lock` festgelegte
Release der [Welt](https://github.com/smichaelsen/husum-1710-welt) (heruntergeladen und über
die SHA-256 geprüft).

## Herkunft

Abgespalten am 2026-12-12 aus dem gemeinsamen Projekt-Repository, mit Historie
(Entscheidung E-040 dort). Texturen: ambientCG, CC0 1.0 (Nachweis in
`unity/Assets/Husum/Texturen/herkunft.yaml`).

## Lizenz

Code MIT, Texturen CC0 (ambientCG); Einzelheiten in `LIZENZ.md`.
