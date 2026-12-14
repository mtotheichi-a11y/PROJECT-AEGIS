# Projekt ins Repo bekommen

Nur diese Schritte, mehr nicht:

1. **Repo auf GitHub anlegen:** Neues Repository, Name `PROJECT-AEGIS`, **privat**, leer lassen (kein README, keine .gitignore, keine Lizenz). Warum du? Die Muse-GitHub-App darf keine Repos anlegen (403) — das kann nur dein Account.
2. **Starter entpacken** und deinen Unity-Projektordner hineinkopieren: `Assets`, `Packages`, `ProjectSettings` aus deinem Projekt in den entpackten Starter-Ordner kopieren (vorhandene `Assets/AEGIS_Graphics` dabei behalten/nicht löschen). Nicht kopieren: `Library`, `Temp`, `Builds`, `Logs`.
3. **GitHub Desktop (einfachste Variante):** „Add local repository“ → Starter-Ordner wählen → Commit „AEGIS 8.9.1 + Grafikpaket“ → „Publish repository“ → `PROJECT-AEGIS`, privat.
   Oder per Kommandozeile im Starter-Ordner:
   ```
   git init
   git add .
   git commit -m "AEGIS 8.9.1 + Grafikpaket"
   git branch -M main
   git remote add origin https://github.com/mtotheichi-a11y/PROJECT-AEGIS.git
   git push -u origin main
   ```
4. **Repo für Muse freigeben:** In der GitHub-App-Auswahl `PROJECT-AEGIS` anhaken, dann im Chat kurz „Repo ist drin“ schreiben.
5. Danach: Grafik integrieren → EXE bauen/testen → erst dann APK (siehe `EXE_BUILD_DE.md`, `APK_UPDATE_DE.md`).
