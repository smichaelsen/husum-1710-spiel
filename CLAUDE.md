# CLAUDE.md – Husum 1710, Spiel

Dieses Repository macht aus der Welt von Husum 1710 ein Spiel (derzeit Unity-Prototyp).
Antworte und dokumentiere auf Deutsch.

## Regeln

1. **Die Welt ist maßgeblich.** Alle Inhalte (Gebäude, Straßen, Personen) kommen aus dem
   Export des Welt-Repositorys unter `unity/Assets/Husum/Generiert/`. Dort wird nichts
   von Hand geändert. Fehlt etwas oder ist etwas falsch, wird es in der Welt korrigiert.
2. **Belegstufen bleiben sichtbar.** Jedes erzeugte Objekt behält Feature-ID, Attribut,
   Belegstufe und Autor. Der Belegstufen-Modus und die Info-Anzeige dürfen nicht verloren
   gehen.
3. **Bewusste Upgrades.** Das Spiel baut gegen die Version der Welt in `welt.lock`
   (Release-Archiv eines Git-Tags, mit SHA-256). Ein Wechsel auf eine neue Version ist ein eigener
   Commit mit Changelog-Eintrag.
4. **Darstellung ist hier, Inhalt nicht.** Texturen, Licht, Steuerung und Spielmechanik
   gehören hierher. Abweichungen von der Welt aus Spielgründen (z. B. breitere Wege)
   werden dokumentiert und nie als historisch ausgegeben.
5. **Assets mit Herkunft.** Jede fremde Textur oder jedes Modell steht mit Quelle, Lizenz
   und Urheber in einer Herkunftsdatei (wie `unity/Assets/Husum/Texturen/herkunft.yaml`).
   Nur Lizenzen, die eine öffentliche Veröffentlichung erlauben.

## Werkzeuge

```sh
tools/build_unity.sh [--test] [EXPORT]  # Welt-Export übernehmen, Szene, Mac-App, optional Selbsttest
```
