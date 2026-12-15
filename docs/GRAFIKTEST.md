# Nordtor 03 · Grafiktest und Windows-Build

Unity 6000.0.23f1 mit URP 17.0.3. In der privaten Komplettfassung zuerst den Import prüfen. Im AEGIS-Menü „Charlie testen (Nordtor)“ wählen, bei Bedarf URP einrichten und den Game-Tab sichtbar lassen. Der Starter übernimmt den Aufruf bei Option 1. Der Test erzeugt eine eigene Runde und liest keine BETA-Spielstände.

Unter Logs/AEGIS im neuesten Zeitordner prüfen

- Je acht Porträts, Profilansichten und Deckungsposen. Auf Augen, Haaransatz, Nacken, Schulterplatten, Handschuhe, Becken und Sohlen achten.
- Nordtor bei klarem Himmel, Nebel und Regen. Sicht auf den Torbereich, Teamabstände und Boden prüfen.
- Test.txt muss den technischen Erfolg bestätigen. Fehler.txt oder fehlende Bilder bedeuten Abbruch. Der Farbtest erkennt auffällige Shader-Platzhalter und wiederholt Aufnahmen. Er erkennt keine geometrischen Überschneidungen.

Vor dem Build im Play-Modus in beide Richtungen laufen, die Kamera wechseln und jede Figur in Bewegung und Deckung betrachten. Die Runde gewinnen, verlieren und neu starten. Erst nach Sichtprüfung mit „EXE bauen (Windows 64-bit)“ oder dem Starter bauen. Den gesamten Ordner Builds/Windows behalten und PROJECT-AEGIS_CHARLIE.exe testen.

## Geometrieprüfung

Tools/CharlieBodies.py erzeugt die acht Einsatzmodelle einmalig aus den originalen BETA-FBX-Dateien mit Blender 4.3. Das private Paket enthält die fertigen Modelle. Die lokalen Volumenänderungen erfassen Uniform und Körper zusammen. Die Skelettstruktur, Bindematrizen und Animationen bleiben erhalten. Die Muskelformen sind statisch und beruhen auf der individuellen Knochenlage. Es gibt keine Simulation von Muskelkontraktionen.

Charlie-Meshes.txt enthält pro Modell Vertexzahl, Anzahl um mehr als 0,5 mm verschobener Punkte, größte Verschiebung in lokalen Millimetern sowie kleinste lokale Jacobi-Determinante an den geprüften Vertices. Charlie-Kontakt.txt listet pro Clip die minimale und maximale Sohlenabweichung relativ zur Ruhepose sowie beide Abweichungen nach einer hypothetischen Knöchelkorrektur in lokalen Millimetern. Pro Clip wurden 13 Zeitpunkte in Blender ausgewertet. Für die drei Tor-Posen verwendet Charlie einen eigenen Höhenversatz je Figur. Die alten Lauf- und Sprintclips dienen dem Vergleich und kommen am Tor nicht zum Einsatz.

Tools/GateCheck.cs und Assets/Scripts/GateRun.cs können gemeinsam als C#-Konsolenprogramm kompiliert werden. Der Test prüft die Wellensteuerung unabhängig von der Unity-Darstellung.
