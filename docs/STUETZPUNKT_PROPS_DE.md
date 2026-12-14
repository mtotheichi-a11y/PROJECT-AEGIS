# Stützpunkt-Füllung / Props

Stand: Patch v7 auf Branch `grafik-urp`. Alles prozedural, keine externen
Assets, URP-Materialien mit CC0-Texturen (siehe TEXTUR_QUELLEN_DE.md),
Collider bei Deko aus, keine Gameplay-/Interaktionspunkte verschoben.

## Compile-Fix (dringend)
`AegisCombatFx.cs` nutzt `ParticleSystem`, das Modul fehlte im Manifest
(CS1069). `Packages/manifest.json` enthält jetzt zusätzlich
`com.unity.modules.particlesystem: 1.0.0` (Built-in-Modul, Version wie die
übrigen Module, passend zu Unity 6000.0). Alle Scripts geprüft: Audio,
Physics, Animation, IMGUI, JSON, ImageConversion waren vorhanden; Terrain,
Video, XR, Cloth, Vehicles, Wind, Tilemap, UnityWebRequest, AI, Director
und UIElements werden nirgends genutzt und bleiben draußen (kleinere EXE/APK).
Nach dem Patch Unity fokussieren und Package-Auflösung/Kompilierung abwarten.

## Stationen erkennbar
Jede Station hat Überdachung, Schild mit Namen, Accent-Licht und Details:
- Werkstatt: Werkbank, Schraubstock, Werkzeugwand, Reifenstapel, Fässer
- Sanitätsstation: rotes Kreuz, Liege, Sanitätsschrank, Schild „SANITÄT · MEDEVAC“
- Wachposten: Sandsackstellung, Scheinwerfer, Munitionskisten, Funkgerät
- Einsatzterminal: Lagebild-Bildschirm (Freund blau / Feind rot), Antennenmast
- Vorratsecke: Kistenstapel, Fässer, Säcke, Schild „VERSORGUNG · S4“
- Vikis Quartier: Tür, warmes Fenster, Blumenkasten, Bank, Busch

## Props / Füllung
Kistenstapel, Fässer, Sandsackstellungen, Munitionskisten, Reifenstapel,
Generatoren, Antennenmasten (CIS), Sanitätszelt mit Kreuz und Trage,
weitere Zelte, Zäune hinter den Stationen, Schilder mit NATO-Begriffen
(Stützpunkt Nord, Gefechtsstand CP, Versorgung S4, Sanität MEDEVAC,
Aufklärung ISTAR, Werkstatt), Büsche und Bäume, Bodenmarkierungen
(Stations-Zonen, Laufweg, Warnstreifen) und Pfützen. Auch der
Gefechtsstand (HQ-Bauansicht) bekommt Props am Rand.

Laufbereich (x -7,7..7,7 / z -7..-2,9) bleibt begehbar: große Props an
Rändern, hinter den Stationen oder außerhalb, im Laufbereich nur flache
Markierungen/Pfützen. Alle Deko ohne Collider.

## Prüfen
Play stoppen, Patch entpacken/ersetzen, Unity fokussieren, Kompilierung
abwarten (CS1069 muss weg sein), Console leeren, Play, Stützpunkt betreten:
Stationen lesbar, Schilder sichtbar, Laufweg frei, Screenshot + FPS.
Grenzen: kein Unity-Compile hier; Schild-Text (TextMesh), Positionen und
Performance entscheidet der Play-Test.
