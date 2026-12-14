# START HIER – AEGIS URP auf deinem PC

Stand: AEGIS 8.9.6, Unity **6000.0.23f1**, Branch `grafik-urp`.
Reihenfolge: **erst Windows-EXE fertig und testen, dann APK.**

Dieses Paket ist komplett: URP-Branch-Textdateien, Grafikpaket, alle
63 Binärdateien (FBX, Texturen, `.bytes`) und die drei Trim-PNGs.
Du musst nichts mehr zusammensuchen.

## Checkliste

- [ ] 1. ZIP entpacken, z. B. nach `C:\Projekte\PROJECT-AEGIS`.
      Alternativ Repo klonen und Branch `grafik-urp` auschecken,
      dann den ZIP-Inhalt in den Repo-Ordner kopieren (überschreiben).
- [ ] 2. Ordner in **GitHub Desktop** öffnen („Add local repository“,
      falls nötig), alle Änderungen committen und pushen.
      Damit kommen auch die Binärdateien ins Repo
      `mtotheichi-a11y/PROJECT-AEGIS`, Branch `grafik-urp`.
      Falls GitHub wegen Dateigröße meckert: Git LFS aktivieren
      (Hinweise stehen in `.gitattributes`).
- [ ] 3. Projekt mit **Unity 6000.0.23f1** öffnen (Unity Hub →
      „Add“ → entpackten Ordner wählen). Paket-Import abwarten.
      Löst Unity URP 17.0.3 nicht auf: im Package Manager die für
      6000.0 angebotene 17.0.x-Version installieren, keine 17.1+.
- [ ] 4. **Edit → Project Settings → Player → Color Space: Linear**
      einstellen, falls noch Gamma aktiv ist. Unity startet danach neu.
- [ ] 5. Szene `Assets/Scenes/DeadWorld.unity` öffnen.
- [ ] 6. Menü **AEGIS → URP einrichten (Pipeline + Volume, PC-EXE)**
      ausführen. Console danach auf rote Fehler prüfen.
- [ ] 7. Nur falls Trim-Texturen fehlen oder pink sind:
      **AEGIS → Trim-Texturen erzeugen (falls fehlend)** ausführen.
      Im ZIP sind sie bereits enthalten.
- [ ] 8. **Play** drücken und prüfen: Studio (alle 8 Chars),
      HQ, Arena/Welt. Nichts pink? Licht nicht zu hell/dunkel?
      Screenshots machen und FPS notieren (Game-Ansicht → Stats).
- [ ] 9. Mission starten und Spielstand speichern/laden testen.
- [ ] 10. Menü **AEGIS → EXE bauen (Windows 64-bit)** ausführen.
      Ausgabe: `Builds/Windows/PROJECT-AEGIS.exe`.
- [ ] 11. EXE außerhalb von Unity starten und kurz durchtesten:
      Start, Studio, HQ, Arena, Mission, Save.
- [ ] 12. Rückmeldung an Flocke: Screenshot Studio + HQ oder Arena,
      FPS, und falls vorhanden die ersten roten Console-Fehler
      (Screenshot oder Text). Danach feintunen wir Licht/Grafik
      und machen erst dann die APK als Update.

## Wenn etwas klemmt

- Pinke Flächen: Shader fehlt oder kompiliert nicht — Console-Fehler
  an Flocke schicken, nicht selbst Shader umschreiben.
- Zu hell/dunkel: Screenshot schicken, Licht wird zentral nachjustiert.
- Rollback: Branch `main` im Repo ist der unveränderte Built-in-Stand.
