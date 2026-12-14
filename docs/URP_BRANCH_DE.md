# AEGIS URP-Branch (`grafik-urp`)

Stand: AEGIS 8.9.6, Unity **6000.0.23f1**. Reihenfolge bleibt: **erst Windows-EXE
fertig bauen und testen, dann Android-APK.** Dieser Branch stellt nur die
Grafik-Basis von Built-in auf URP um. `main` bleibt unverändert (Rollback).

## Was geändert wurde

- `Packages/manifest.json`: `com.unity.render-pipelines.universal` **17.0.3**
  ergänzt. Begründung: URP 17.0 ist die Unity-6.0-Linie (6000.0); 17.0.3 ist
  ein Patch dieser Linie. **Zu verifizieren:** Falls Unity 6000.0.23f1 diese
  Version nicht auflöst, im Package Manager die für 6000.0 angebotene
  17.0.x-Version installieren und `manifest.json` anpassen. Keine neuere
  Linie (17.1+) mit diesem Editor mischen.
- Neu: `Assets/AEGIS_Graphics/Scripts/Editor/AegisUrpSetup.cs` mit Menü
  **AEGIS → URP einrichten (Pipeline + Volume, PC-EXE)**. Erzeugt per Code
  `AEGIS_URP_Renderer.asset` + `AEGIS_URP_Pipeline.asset` unter
  `Assets/AEGIS_Graphics/Settings/`, trägt die Pipeline in GraphicsSettings
  und alle Quality-Stufen ein, setzt PC-Werte (MSAA 4×, Render Scale 1.0,
  HDR an, Schatten 2048, Distanz 55 m, 4 Cascades) und legt ein globales
  Volume mit `AEGIS_VolumeProfile` (ACES, Bloom, Vignette) an. Prüft den
  Color Space und warnt bei Gamma, stellt ihn aber nicht automatisch um.
- `Assets/Scripts/CharacterMaterials.cs`: unter URP jetzt
  `AEGIS/CharacterCelURP` (Fallback URP Lit), `_BaseColor`/`_BaseMap` inkl.
  Scale/Offset gesetzt. Der Built-in-Shader `Aegis/Archive` wird nur noch
  ohne Pipeline benutzt (unter URP wäre er pink).
- `Assets/Scripts/Actors.cs` (`Paint`): unter URP `AEGIS/CharacterCelURP`
  statt Built-in-Surface-Shader `Aegis/Silk`; Palette-Farbe, Haut-Textur,
  Smoothness, Metallic, Glow und Accent werden auf die URP-Properties
  gemappt. Ohne Pipeline bleibt das alte Verhalten.
- `Studio.cs`, `Headquarters.cs`, `PassDrive.cs`, `World.cs`:
  Laufzeit-Materialien nutzen unter URP `Universal Render Pipeline/Lit`
  statt `Standard`, inkl. `_BaseColor`/`_Smoothness`. Ambient ist jetzt
  Trilight statt Flat (Studio/HQ/Welt), Farben unverändert übernommen.
- `Assets/Resources/Aegis/Skyline.shader` + `Assets/Resources/Nordpass/Machine.shader`:
  URP-SubShader ergänzt (Neon-Hintergrund bzw. Vertex-Farben-Metall mit
  Glow/`_Flash`, Licht, Schatten, Fog), Built-in-Original als Fallback.
- Neu: `AegisTrimTextureGenerator.cs`, Menü **AEGIS → Trim-Texturen
  erzeugen (falls fehlend)**: erzeugt Albedo/Normal/Roughness 1024² mit
  sechs Bändern prozedural, überschreibt nichts Vorhandenes.
- Keine Gameplay-Logik geändert, keine Binärdateien angefasst.

## Bekannte Risiken / noch offen

- **Nicht kompiliert/getestet:** Hier gibt es keinen Unity-Editor. Shader-
  Kompilierung, URP-Asset-Erzeugung und Material-Look sind erst in Unity
  6000.0.23f1 auf dem PC prüfbar.
- Erledigt: `Aegis/Skyline` (Studio-Neon-Hintergrund, Shader `AEGIS/Neon`)
  und `Nordpass/Machine` (Maschinen, Vertex-Farben + `_Flash`) haben jetzt
  einen URP-SubShader mit Licht/Schatten und das Built-in-Original als
  zweiten SubShader. Gleicher Shader-Name, gleiche Properties, kein
  Codewechsel nötig. Look ungetestet (kein Unity-Compile hier).
- Binärdateien fehlen weiterhin im Repo (63 Projekt-Dateien; die 3
  Trim-PNGs kann jetzt das Menü **AEGIS → Trim-Texturen erzeugen
  (falls fehlend)** prozedural in Unity erzeugen, vorhandene .meta/GUIDs
  bleiben erhalten):
  FBX, Texturen, `.bytes`. Ohne sie startet das Projekt nicht vollständig.
- Fast keine `.meta`-Dateien im Projekt: Unity erzeugt sie beim ersten
  Import; danach bitte mit committen, damit GUIDs stabil bleiben.
- URP-Lichtintensitäten wirken anders als Built-in: Studio/HQ/Arena können
  zu hell/dunkel sein. Erst Screenshot, dann feintunen — nicht blind raten.

## Was Michael in Unity tun muss

1. Branch ziehen: `git fetch && git checkout grafik-urp`
   (oder in GitHub Desktop den Branch `grafik-urp` auswählen).
2. Binärdateien ergänzen: `Assets/Resources/...` (FBX/Texturen/`.bytes`)
   ins Projekt kopieren, committen (Trim-PNGs alternativ per Menü
   **AEGIS → Trim-Texturen erzeugen (falls fehlend)** erzeugen lassen)
   (ggf. Git LFS). Liste: `docs/GRAFIK_INTEGRATION_DE.md`.
3. Projekt mit **Unity 6000.0.23f1** öffnen, Paket-Import abwarten.
   Falls URP 17.0.3 nicht aufgelöst wird: Package Manager → Universal RP
   in der angebotenen 17.0.x-Version installieren, `manifest.json` prüfen.
4. Color Space auf **Linear** stellen, falls gewarnt wird
   (Project Settings → Player → Other Settings), Editor-Neustart abwarten.
5. Szene `Assets/Scenes/DeadWorld.unity` öffnen, Menü
   **AEGIS → URP einrichten (Pipeline + Volume, PC-EXE)** ausführen,
   Console auf Fehler prüfen (pink = Shader-Problem, bitte Screenshot).
6. **Play** drücken: Studio (alle 8 Chars), HQ und Arena/Welt ansehen,
   Screenshots machen, FPS notieren, Mission + Save kurz testen.
7. EXE bauen: **AEGIS → EXE bauen (Windows 64-bit)**, Build starten und
   dieselben Punkte in der EXE prüfen.
8. Erst wenn die EXE sitzt: APK als Update (gleiches Package/Signatur,
   versionCode erhöhen, leichtere URP-Werte fürs S26 FE).

## Rollback

`git checkout main` — dort ist der unveränderte Built-in-Stand 8.9.6
plus Grafikpaket. Nichts auf `main` wurde für diesen Branch angefasst.

## Play-Test-Fix (Stützpunkt leer / überzeichnet / IndexOutOfRange)

- Ursache leerer Stützpunkt: Laufbereich ist z -7 bis -2,9, Dekoration stand
  erst ab z 10 hinter den grauen Blöcken. Gebäude/Fahrzeuge stehen jetzt
  sichtbar an der Straße (z -3,5 bis 21), Laufbereich bleibt frei.
- Spawner findet Wurzeln auch inaktiv (GameObject.Find findet keine
  inaktiven Objekte), Namensvarianten, Fehler werden geloggt statt still
  abzubrechen. Erfolg steht in der Console: „Stützpunkt dekoriert“.
- Index-Zugriffe gehärtet (Actors id/look/tint, Palette linear, World
  weather, CharacterMaterials, Defense, Campaign). Bleibt ein
  IndexOutOfRangeException, bitte Console-Fehler anklicken und den
  kompletten Stacktrace als Screenshot schicken.
- Weniger überzeichnet/dunkel: Outline 0,0016 m und heller, Rim/Accent/
  Glow zurück, Ambient/Sonne/Exposure hoch, Kontrast/Sättigung/Bloom/
  Vignette runter, Boden/Straße heller.

- Gegnerarchiv-Fix: `Grades` (4 Farben) wurde mit 6 Gegner-Indizes gelesen
  (Nordpass.cs:295, 603 Fehler). Jetzt `Grades[i % Grades.Length]`,
  Galerie-Index und Beschreibung defensiv geclampft.
- Char-Qualitaets-Pass: weichere Cel-Baender, helleres Ambient/Schatten,
  Haut/Haar/Stoff/Ruestung eigene Smoothness/Specular-Werte, Catchlight
  (Augen-Highlight) staerker, Rim feiner. Menue
  `AEGIS -> Char-Qualitaet -> Textur-Import optimieren` setzt Aniso 16,
  Mipmaps und HQ-Kompression. Groessere Albedo-Texturen bleiben der
  naechste Schritt, keine neuen Binaer-Texturen in diesem Patch.
