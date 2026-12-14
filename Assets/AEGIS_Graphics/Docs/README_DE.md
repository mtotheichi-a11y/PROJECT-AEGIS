# AEGIS Unity-Grafikpaket v1

Grafik für Chars + Level in Unity 6 (6000.0.x), Zielgerät Galaxy S26 FE.
Acht Anime-Chars (Studio/HQ/Arena), bestehende Funktion bleibt erhalten:
Das Paket ersetzt keine Szenen, Skripte oder Spiel-Logik, es legt nur
Shader, Materialien, Licht und Post-Processing daneben.

## Ehrlicher Pipeline-Befund

Aus deinen vorhandenen Unity-ZIPs (Vorgänger-Schritte, nicht AEGIS 8.9.1):

- `DEAD-WORLD-14.9.2`: Unity 6000.0.23f1, Manifest **ohne URP**
  (nur Basis-Module), kein Pipeline-/GraphicsSettings-Asset.
  Der Code nutzt `Universal Render Pipeline/Lit`, wenn eine Pipeline
  aktiv ist, sonst Built-in `Standard`.
- `DEAD-WORLD-15.8`: Unity 6000.0.23f1, nur glTFast 6.0.0, kein URP.

Ob dein aktuelles AEGIS 8.9.1 auf URP oder Built-in läuft, ist hier
nicht bekannt. Deshalb:

- **Hauptziel URP** (Unity-6-Standard für Mobile): volle Shader,
  Volume mit ACES/Bloom/Vignette.
- **Built-in-Fallback liegt bei**: `AEGIS/CharacterCelBuiltIn`,
  `AEGIS/LevelTrimBuiltIn`, `AEGIS/OutlineBuiltIn` (Cel + Rim,
  kein Volume/Post-Processing). Das Setup-Script erkennt die Pipeline
  und tauscht die Shader automatisch.
- **Color Space:** In den ZIPs lag kein ProjectSettings-Asset vor,
  also unbekannt. Empfohlen: **Linear** (Project Settings → Player →
  Color Space). Mit Gamma wirken Cel-Bänder und ACES falsch/flach.

## Installation in 5 Schritten

1. ZIP entpacken, Ordner `Assets/AEGIS_Graphics` in dein Unity-Projekt
   ziehen (direkt unter `Assets`, Pfad nicht ändern).
2. Warten, bis Unity importiert hat. Console: keine roten Shader-Fehler?
   Falls doch: Screenshot der Console an Flocke.
3. Szene öffnen (Studio, HQ oder Arena), Menü
   **AEGIS → Grafik einrichten**. Dialog bestätigt die erkannte
   Pipeline. Es entstehen `AEGIS_GraphicsRig` und (nur URP)
   `AEGIS_GlobalVolume`. Alles per Undo rückgängig machbar.
4. Char im Hierarchy-Fenster auswählen →
   **AEGIS → Char-Preset auf Auswahl anwenden**. Preset wird am
   Objekt-Namen erkannt (Viki/Sophia/Mara/Jonas/Alex/Lena/Erik/Tom),
   alte Albedo/Normal-Texturen werden übernommen, Outline-Slot kommt dazu.
   Level-Objekte auswählen → **AEGIS → Level-Material auf Auswahl anwenden**.
5. Play drücken, Screenshots machen (Checkliste unten), Rückmeldung geben.

Danach optional: Am `AEGIS_GraphicsRig` das Profil wählen
(Studio/HQ/Arena), Schatten-Distanz und Lichtfarben feintunen.
Am Char kann `AegisCharacterGraphics` Accent/Rim/Outline live regeln,
ohne Materialien zu kopieren.

## Inhalt

- `Shaders/AEGIS_CharacterCelURP` – Cel 2–3 Tonstufen, Rim-Light,
  Normal-Map, Mask-Map (R=Accent, G=Smoothness, B=Emissive, A=AO),
  Surface-Typ Stoff/Haut/Haar/Rüstung, Schatten werfen/empfangen,
  Alpha-Clip für Haarsträhnen.
- `Shaders/AEGIS_OutlineURP` – Inverted-Hull-Outline als eigenes
  Material (zweiter Slot, dünn: 0,0035 m). Separates Material statt
  zweitem Pass, weil URP pro Renderer nur einen UniversalForward-Pass
  zuverlässig ausführt.
- `Shaders/AEGIS_LevelTrimURP` – Trim-Sheet (Albedo/Normal/Roughness,
  1024², wiederverwendet), Panel-Fugen, Abnutzung, Wetness/Pfützen,
  Emissive für Statuslichter/Bildschirme. **Nur graue Struktur wird
  getönt**, gesättigte Farben wie Warn-Gelb bleiben erhalten
  (`_TrimColorStrength`, 0 = altes Verhalten).
- `Shaders/AEGIS_EveningSky` – Abendhimmel mit Sonnen-Glow,
  pipeline-unabhängig.
- Built-in-Fallback-Shader (siehe oben).
- `Materials/Characters/` – 8 Presets mit Accent-Farben:
  Viki `#6cc6d8`, Sophia `#daa876`, Mara `#79cfbe`, Jonas `#93b982`,
  Alex `#ce8d9f`, Lena `#657a52`, Erik `#536451`, Tom `#74765a`,
  plus `AEGIS_Outline`.
- `Materials/Level/` – HQ (hell), Arena (dunkler, nass), Studio,
  plus Abendhimmel-Material.
- `Textures/` – Trim-Sheet mit Import-Settings (Albedo sRGB,
  Normal als Normal-Map, Roughness linear, ASTC 6×6 für Android,
  Mipmaps, Anisotropie 8).
- `Scripts/Runtime/AegisGraphicsRig` – warmes Key-Light (Soft Shadows),
  kühles Fill, türkises Rim, Ambient-Trilight, Nebel, Abendhimmel.
  Profile Studio/HQ/Arena. Kompiliert auch ohne URP-Paket.
- `Scripts/Runtime/AegisCharacterGraphics` – Accent/Rim/Outline
  per MaterialPropertyBlock.
- `Scripts/Editor/AegisGraphicsSetup` – Menü `AEGIS/…`:
  einrichten, Char-Preset, Level-Material, S26-FE-Qualitäts-Log.
  Nicht-destruktiv, mit Undo.
- `Settings/AEGIS_VolumeProfile.asset` – URP-Volume-Profil:
  ACES-Tonemapping, Color Adjustments (Exposure +0,15, Kontrast +8,
  Sättigung +10), Bloom dezent (Threshold 0,85, Intensität 0,35),
  Vignette leicht (0,22).

## Prefab-Anleitung (Rig)

Ein fertiges `.prefab` liegt bewusst nicht bei (GUID-/Szenen-Bindung
wäre ohne dein Projekt geraten). So wird das Rig zum Prefab:

1. Nach Schritt 3 `AEGIS_GraphicsRig` aus der Hierarchy in
   `Assets/AEGIS_Graphics/` ziehen → Prefab entsteht.
2. In Studio/HQ/Arena jeweils eine Instanz ablegen, Profil am
   Component wählen (Studio/HQ/Arena), fertig.
3. Gleiches für `AEGIS_GlobalVolume` (nur URP).

## Performance S26 FE (1080p, 60-fps-Ziel)

Menü **AEGIS → Qualität S26 FE vorschlagen** schreibt die Werte ins Log.
Kurzfassung:

- URP-Pipeline-Asset: Render Scale 0,85–1,0, **MSAA 2×**,
  HDR an, Schatten Hauptlicht 2048, Zusatzlicht 1024,
  Shadow Distance **45 m**, 2 Cascades, Soft Shadows an,
  Depth-/Opaque-Texture aus, wenn ungenutzt.
- Kamera: Post Processing an, Anti-Aliasing **SMAA**
  (oder MSAA 2× ohne SMAA – nicht beides maximal).
- Built-in: Anti Aliasing 2×, Shadow Distance 45,
  Pixel Light Count 2, Anisotropic Force Enable.
- Texturen Android: ASTC 6×6, Chars max. 1024–2048, Trim 1024.
- Nur das Key-Light wirft Schatten. Fill/Rim ohne Schatten lassen.
- Wenn es ruckelt, in dieser Reihenfolge senken: Render Scale 0,85 →
  MSAA aus + SMAA → Schatten 1024 → Bloom aus.

## Screenshot-Checkliste

1. **Studio:** ein Char nah (Gesicht + Oberkörper) – Cel-Bänder,
   Rim, Outline-Dicke, Haut/Haar nicht überstrahlt?
2. **HQ:** Raum-Übersicht mit Char – Trim-Bänder, Warnstreifen gelb
   statt matschig, Statuslichter leuchten?
3. **Arena:** Kampfansicht – Schatten sitzen, Nebel/Himmel,
   Pfützen/Wetness nicht übertrieben?
4. Dazu kurz: Pipeline (URP oder Built-in), fps-Gefühl auf dem S26 FE,
   zu dunkel/hell?

## Was ungetestet ist – ehrlich

- Hier läuft **kein Unity Editor** (keine Lizenz/Installation in dieser
  Umgebung). Das Paket ist **nicht in deinem AEGIS-Projekt kompiliert
  oder auf dem S26 FE getestet**.
- Geprüft wurden: Dateistruktur, GUID-Konsistenz Shader↔Material↔Meta,
  Shader-Properties gegen Material-YAML, C#-Syntax grob
  (Klammern/using, kein Unity-Compile), Volume-Profil-YAML gegen die
  bekannten URP-Override-GUIDs.
- Mögliche Reibung: URP-Version deines Projekts (Shader nutzen
  URP-ShaderLibrary von Unity 6), Volume-Profil-Asset-Format,
  Char-UVs/Mask-Maps (Presets starten ohne Maske, `_UseMask` aus),
  Level-UVs müssen auf die Trim-Bänder zeigen.

## Nächster Schritt

Für direkte Integration + APK-Update-Build (du installierst nur noch
als Update drüber): **Unity-Projekt als ZIP** (ohne `Library/`, `Temp/`,
`obj/`) hier hochladen oder GitHub-Zugang geben. Dann baue ich Grafik
direkt in AEGIS 8.9.1 ein, prüfe Pipeline/Color Space im echten Projekt
und bereite den Android-Build vor. Hinweis: Eine Unity-APK kann ich
hier ohne Unity Editor + Android Build Support + Lizenz nicht selbst
kompilieren – der Build läuft dann auf deinem PC oder per CI/GitHub
Actions, die Vorbereitung und Prüfung übernehme ich.
