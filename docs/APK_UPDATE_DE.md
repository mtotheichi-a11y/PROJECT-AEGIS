# Android-APK als Update (erst nach der EXE)

## Regeln, damit es ein Update wird
- Gleiches Package (Application Identifier) wie die installierte Version.
- Gleiche Signatur/Keystore wie bisher — Keystore niemals wechseln, sonst muss deinstalliert werden und Saves sind weg.
- `versionCode` (Bundle Version Code) bei jeder neuen APK erhöhen, `versionName` mitziehen.
- Michael installiert nur drüber („Aktualisieren“), kein eigener Neubau.

## Build
- [ ] Plattform Android, Architektur ARM64, IL2CPP.
- [ ] Szenenreihenfolge wie EXE: Studio, HQ, Arena.
- [ ] Qualität mobil: Render Scale 0,85–1,0, MSAA 2×, Schatten 2048/1024, Shadow Distance ca. 45 m, Texturen ASTC 6×6.
- [ ] Ausgabe als APK (Test) bzw. AAB (Store, falls später nötig).

## Testpunkte Galaxy S26 FE
- [ ] Update installiert sich über die alte Version, Saves bleiben.
- [ ] Start, Studio/HQ/Arena laden, alle 8 Chars korrekt.
- [ ] Touch-Steuerung, FPS stabil, Gerät wird nicht heiß.
- [ ] Licht/Schatten sitzen, nicht zu dunkel/hell, Warn-Gelb korrekt.
- [ ] Mission + Save/Load auf dem Gerät.
