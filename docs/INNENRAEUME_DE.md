# Betretbare Gebäude und Innenräume (Patch v11)

Annahme: Michaels „betreiber“ bedeutet **betretbar/begehbar**. Falls anders gemeint, bitte melden.

## Was neu ist
- Laufbereich im Stützpunkt erweitert: vorher x −7,7…7,7 / z −7…−2,9, jetzt x −13,4…13,4 / z −8,2…18,8.
  Damit sind Straße, Stationsplatz und die Gebäude beidseitig erreichbar.
- Fünf betretbare Gebäude mit Tür zur Straße, Innenraum, Dach wird ausgeblendet,
  sobald der Spieler innen steht (Kamera geht dann höher/steiler):
  - **Gefechtsstand · CP** (West, z −0,5): Lagebild-Wand mit APP-6-Punkten (Freund blau,
    Feind rot, Neutral grün), Besprechungstisch, zwei Funk-/Arbeitsplätze, Kartenwand,
    Regale, Schrank, zwei NPC-Standplätze.
  - **Sanität · MEDEVAC** (Ost, z −0,5): drei Betten/Liegen, rotes Kreuz, Sanitätsschränke,
    OP-Lampe, Gerätewagen mit Vital-Monitor, Trennvorhang, Arbeitsplatz, NPC.
  - **Werkstatt** (West, z 7,5): drei Werkbänke mit Werkzeugwänden, Hebebühne mit Fahrzeug,
    Regal, Reifenstapel, Fässer, Generator, NPC.
  - **Quartier** (Ost, z 7,5): drei Betten, Spinde, Esstisch, Sofaecke mit Teppich,
    Poster, Pflanze, Arbeitsplatz, NPC.
  - **Hangar** (Ost, z 15,5): Fahrzeug in der Halle, Regale, Kisten, Reifen, Fässer,
    Werkbank, Warnstreifen, Kranbalken mit Haken, NPC.
- Jedes Gebäude: Boden, Wände mit Fensterband, offene Türblätter, Türlicht, NATO-Schild
  am Eingang, Deckenlampen plus ein Innen-Punktlicht (ohne Schatten, Performance).
- Kollision: einfache AABB-Wandliste (`AegisInteriors.Resolve`), Türlücken bleiben frei,
  Möbel/Fahrzeuge/Stationsblöcke sind Hindernisse. Rein/raus ohne Festhängen.
  Interaktionspunkte der Stationen (E) sind unverändert.
- Leere Flächen gefüllt: Querwege zu allen Türen mit Accent-Markierungen, Stationsplatz,
  zwei Fahnenmasten, Bänke und Pflanzkübel entlang der Straße, Anschlagtafeln
  (Lagebild · COP, Einsatz · OPORD), Fahrradständer, zusätzliche Bäume/Büsche,
  Kisten/Fässer/Sandsäcke am Nordende.

## Steuerung
- Stützpunkt betreten, WASD/Pfeile laufen. Türen zeigen zur Straße (Ost/West).
- Innen: Dach verschwindet, Kamera steiler. Raus einfach durch die Tür zurück.
- ESC verlässt den Stützpunkt wie bisher, E öffnet Stationen wie bisher.

## Prüfung durch Michael
1. Play stoppen, Patch entpacken, alles ersetzen, Unity fokussieren, Kompilierung abwarten.
2. Console leeren, Play, Stützpunkt betreten.
3. Alle fünf Gebäude betreten und wieder verlassen, Innenausstattung und Licht prüfen.
4. Screenshot innen (Gefechtsstand + Sanität) und außen plus Console und FPS schicken.

## Grenzen
- Kein Unity-Compile in Flockes Umgebung: Positionen, Türbreiten, Kollision und
  Dach-Ausblendung entscheidet der Play-Test.
- NPCs sind Standplatz-Figuren ohne Dialog/Animation.
- Kollision ist AABB-basiert (kein Physik-Controller), Ecken können leicht „kleben“.
- Die Bauansicht (Gefechtsstand Nord, orthografisch) ist unverändert; betretbar ist
  der Laufbereich des Stützpunkts.
