# Windows-EXE bauen (Unity 6)

## Vor dem Build
- [ ] Projekt in Unity 6 öffnen, Konsolen-Fehler auf 0 bringen.
- [ ] Grafik einrichten: Menü `AEGIS → Grafik einrichten`, Char-Presets und Level-Materialien zuweisen (siehe `Assets/AEGIS_Graphics/Docs/README_DE.md`).
- [ ] Color Space: Linear (Project Settings → Player → Other Settings), wenn die Chars sonst ausgewaschen wirken.

## Build Settings (File → Build Settings / Build Profiles)
- [ ] Plattform: Windows, Architektur x86_64.
- [ ] Szenen in dieser Reihenfolge aktiv: 1. Studio (Start), 2. HQ, 3. Arena. Weitere Szenen danach.
- [ ] Development Build nur für Fehlersuche, für den Testbuild aus.

## Player Settings
- [ ] Company/Product Name gesetzt, Version = aktueller Testbuild (z. B. 8.9.2).
- [ ] Auflösung: Windowed + Fullscreen erlauben, 1920×1080 als Standard.
- [ ] Quality (PC): Schatten hoch/2048, MSAA 2×–4×, Anisotropie 8×, VSync an.

## Bauen
- Menü `AEGIS → EXE bauen (Windows 64-bit)` (Script liegt bei) **oder** Build Settings → Build.
- Ausgabe: `Builds/Windows/PROJECT-AEGIS.exe` (Builds-Ordner ist per .gitignore ausgeschlossen).

## Test-Checkliste EXE
- [ ] Startet ohne Fehler, Studio lädt.
- [ ] Alle 8 Chars sichtbar, Outline/Rim sitzt, keine rosa Materialien (Shader-Fehler).
- [ ] HQ und Arena laden, Level-Texturen/Trim-Sheet korrekt, Warn-Gelb bleibt gelb.
- [ ] FPS stabil (Ziel 60), keine Ruckler beim Szenenwechsel.
- [ ] Mission starten, Save anlegen, Spiel neu starten, Save lädt.
- [ ] Screenshots: Studio-Char nah, HQ, Arena.
- Erst wenn alles sitzt: weiter mit `APK_UPDATE_DE.md`.
