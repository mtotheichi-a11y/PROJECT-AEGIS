# Grafiktest für AEGIS-Beta11-Fix

Der Patch enthält die Grafikänderungen ab dem Augen-Fix einschließlich GPU-Hotfix. Eigene Änderungen an den betroffenen Dateien vorher sichern. Unity schließen und den Inhalt des Patch-Ordners Assets mit Assets im Projekt zusammenführen. Die übrigen Projektdateien bleiben erhalten.

1. Projekt mit Unity 6000.0.23f1 öffnen und Import abwarten. Bei Safe Mode vor dem Test zuerst den ersten roten Fehler aus der Console sichern.
2. **AEGIS → Grafik testen (Studio, HQ, Arena)** wählen. Bei inaktivem URP fragt der Test, ob er die Pipeline einrichten und die Startszene speichern soll. Bei Bedarf vorher die Szene sichern.
3. Den Game-Tab sichtbar lassen. Der Test braucht eine aktive Spieleansicht. Er nutzt eine eigene Kampagne im Speicher und startet keinen Build.
4. Nach Play Mode öffnet Unity den Speicherort von Test.txt unter Logs/AEGIS. Bei Abbruch zuerst Fehler.txt und die Console prüfen.

Der Test prüft die aktive Pipeline, Shader, beide Augenknochen, deren Position im Kamerabild, das Iris-Material sowie grob einfarbige oder auffällig magentafarbene Bilder. Die 27 PNGs zeigen Start, acht Teammitglieder, Sophia mit hohem Realismus, Ganzkörperansicht, After Dark, Gefechtsstand, Besatzung im Innenraum, sechs Gegner, vier Fahrzeuge am Nordpass und die Arena bei klarem Himmel, Nebel und Regen. Die normale Menübedienung ist während des Tests deaktiviert.

Vor einem Windows-Build die PNGs auf scharfe Augen, natürliche Hautfarben, korrekten Bildausschnitt, sichtbare Materialien und Beleuchtung prüfen. Das Protokoll allein bestätigt keine visuelle Qualität. Die Dateien bleiben lokal.
