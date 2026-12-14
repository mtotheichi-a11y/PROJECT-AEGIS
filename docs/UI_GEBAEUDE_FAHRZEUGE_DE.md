# AEGIS UI, Gebäude und Fahrzeuge

Stand: Branch `grafik-urp`, AEGIS 8.9.6, Unity 6000.0.23f1, URP 17.0.3.
Reihenfolge bleibt: erst Windows-EXE fertig machen und testen, dann APK.

## UI-Befund (Bestand)

- Die gesamte UI ist **IMGUI** (`OnGUI`/`GUILayout`), kein uGUI-Canvas, kein TextMeshPro im Manifest.
- Hauptmenü, Team/Basis/Inventar/Story/Optionen, Pause und Stützpunkt-HUD liegen in `Assets/Scripts/DeadWorldGame.cs`.
- Weitere IMGUI-Flächen: Studio (`Studio.cs`), Gefechtsstand (`CommandPost.cs`), Karte (`Operations.cs`), Kampf-HUD (`Nordpass.cs`), Ausrüstung (`Feedback.cs`).
- Bisher: helle Standard-Buttons, `GUI.skin.box`-Panels, keine Portraits in der Teamliste.

## Neu: UI-System

- `Assets/AEGIS_World/Scripts/AegisUiTheme.cs`
  - Einheitliches Design: dunkle Panels, türkiser Accent, militärisch, skaliert mit Bildschirmhöhe (1080p + Handy).
  - Buttons mit Hover/Pressed/Selected-Zuständen, Panels mit Accent-Oberkante, Fortschrittsbalken, Hinweis-/Fehlerzeile.
  - Acht Char-Accent-Farben (Viki bis Tom).
  - `AegisUiOverlay`: HUD-Kopfzeile mit Titel und FPS, automatisch aktiv, **F1** blendet sie ein/aus. Ersetzt keine bestehende UI.
- `DeadWorldGame.cs` hängt jetzt am Theme: Hauptmenü-, Stützpunkt- und Pause-Panel dunkel mit Accent-Kante,
  alle Buttons im neuen Stil, Hinweise gestylt.
- Teamliste ist jetzt eine Kartenliste: Portrait aus `Resources/Portraits/<name>.png`, Name/Rolle,
  Trupp-Button und Accent-Balken pro Char. Auswahl-/Trupp-Logik unverändert.

## Neu: Gebäude (prozedural, keine externen Assets)

`Assets/AEGIS_World/Scripts/AegisBuildings.cs` — URP-Materialien, Emissive-Fenster/Lichter, Collider aus:

- **HQ-Gebäude**: Fassade, Fensterreihen warm/kalt, Glaseingang, Vordach mit Säulen, Leuchtschild, Dach mit Klimaanlage, Antenne mit Warnlicht, Solarmodul.
- **Baracke**: Satteldach, Fenster, Tür mit Stufe, Klimageräte.
- **Hangar**: Bogenhalle mit Torsektionen, Warnstreifen, Hangarlicht.
- **Wachturm**: Beine/Streben, Kabine mit Glasfronten, Suchscheinwerfer, Leiter.
- **Mauer mit Tor**: Betonmauer, Torpfosten mit Lichtern, Gittertor, Warnschild.
- **Straßenlampe**: Mast, Arm, warm leuchtende Leuchte.

## Neu: Fahrzeuge (prozedural, keine externen Modelle)

`Assets/AEGIS_World/Scripts/AegisVehicles.cs`:

- **Militär-LKW**: Fahrerhaus, Plane mit Spriegeln, 6 Räder, Scheinwerfer/Rücklichter, Spiegel, Trittbretter.
- **Geländewagen (Humvee-artig)**: Sandfarbe, Grillstäbe, Kotflügel, Ersatzrad, Antenne.
- **Schützenpanzer (APC)**: Ketten mit Laufrollen/Kettengliedern, Seitenschürzen, Turm mit Kanone, Mündungsbremse, Optik, Luke.
- Räder sind eigene Objekte (`AegisVehicle.Wheels`), Idle-/Fahr-Animation über `IdleSpeed` vorbereitet, geparkt steht alles still.

## Aktivierung

- Automatisch zur Laufzeit: `AegisWorldSpawner` sucht die Wurzeln `Stützpunkt Nord` (Welt/Arena)
  und `Gefechtsstand Nord` (HQ-Bauansicht) und dekoriert jede genau einmal:
  Gebäude beidseitig der Straße, Wachtürme, Tor, Straßenlampen, Fahrzeuge geparkt am Rand —
  Fahrbahn, Stationen und Gameplay bleiben frei, alles kollisionsfrei.
- Editor-Vorschau ohne Play: Menü **AEGIS → Gebäude und Fahrzeuge → Vorschau erzeugen / entfernen**.

## Was Michael in Unity prüfen soll

1. Branch `grafik-urp` ziehen oder Komplett-ZIP v2 entpacken, Unity 6000.0.23f1 öffnen, Import abwarten.
2. Linear Color Space, `AEGIS → URP einrichten`, Console auf Fehler prüfen.
3. Play: Hauptmenü (dunkles Panel, Buttons), Team-Tab (Karten mit Portraits), Stützpunkt betreten
   (Gebäude, Fahrzeuge, Lampen), Gefechtsstand (HQ-Kulisse). Screenshots Studio/HQ/Arena + FPS.
4. `AEGIS → EXE bauen (Windows 64-bit)`, EXE testen. APK erst danach.

## Ehrliche Grenzen

- Kein Unity-Compile hier möglich: Shader-/Script-Kompilierung, Look, Lichtintensitäten und
  Positionen sind ungetestet. Erster Play-Test entscheidet über Feintuning.
- Gebäude/Fahrzeuge sind detaillierte Bauteil-Modelle, keine handmodellierten FBX-Assets.
- Studio-, Karten- und Kampf-IMGUI nutzen noch ihre eigenen Stile; Theme ist dort der nächste Schritt.
