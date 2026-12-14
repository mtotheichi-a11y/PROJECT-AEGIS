# PROJECT AEGIS BETA 1.1 unter Windows

1. Vollständige Projektkopie verwenden. Der reine Git-Stand ohne Binärdateien reicht für den Spieltest nicht aus. Fehlende FBX-Dateien sind ein Importproblem. Bei Safe Mode zuerst die erste rote Compiler- oder Paketmeldung in der Console prüfen. Das Protokoll liegt unter `%LOCALAPPDATA%\Unity\Editor\Editor.log`.
2. Mit Unity 6000.0.23f1 öffnen. Paketauflösung für URP 17.0.3 und Kompilierung abwarten. Erst bei fehlerfreier Console weitergehen.
3. `Assets/Scenes/DeadWorld.unity` öffnen und **AEGIS → Import prüfen** ausführen. Die Szene enthält den Einstieg für Studio, HQ und Arena. Sie muss im Windows-x64-Buildprofil an erster Stelle aktiviert sein.
4. Linear als Farbraum wählen, **AEGIS → URP einrichten** ausführen, Szene speichern und im Play Mode prüfen.
5. **AEGIS → EXE bauen (Windows 64-bit)** führt die Importprüfung erneut aus. Das Ziel ist `Builds/Windows/PROJECT-AEGIS_BETA_1.1.exe`. Zum Test den gesamten Ausgabeordner zusammenlassen. Bei einem fehlgeschlagenen Build kann eine ältere EXE im Ordner liegen.
6. Unity schließen, EXE starten und nach dem Test `%USERPROFILE%\AppData\LocalLow\DefaultCompany\PROJECT AEGIS\Player.log` prüfen.

## Test-Checkliste EXE
- [ ] Startet ohne Fehler, Studio lädt.
- [ ] Alle 8 Chars sichtbar, Outline/Rim sitzt, keine rosa Materialien (Shader-Fehler).
- [ ] HQ und Arena laden, Level-Texturen/Trim-Sheet korrekt, Warn-Gelb bleibt gelb.
- [ ] FPS stabil (Ziel 60), keine Ruckler beim Szenenwechsel.
- [ ] Mission starten, Save anlegen, Spiel neu starten, Save lädt.
- [ ] Screenshots: Studio-Char nah, HQ, Arena.
- Bis Charlie bleibt der Testumfang auf Windows beschränkt.
