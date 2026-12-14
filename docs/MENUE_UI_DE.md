# Menü-UI-Pass (Patch v4)

## Was neu ist
- Hauptmenü/Stützpunkt-Panel neu gestaltet: Titel + Untertitel, Status als Chips
  (Tag, Wetter, Mission, Nahrung (S4), Metall, Medizin, EP) statt Textzeilen.
- Klare Hierarchie: „Einsatz starten (OPORD)“ ist die einzige große, voll
  türkise Primäraktion. Charakterstudio/Gegnerarchiv sind sekundär.
  Tabs Team/Lagebild/Stützpunkt/Ausrüstung/Story/Optionen als eigene Tab-Leiste,
  ausgewählt dunkel-türkis statt alles türkis.
- Stützpunkt-Seite gruppiert: Führung, Stationen, Personal, Versorgung (S4),
  Vikis Quartier. Alle Buttons und Funktionen unverändert erhalten.
- Größere Schrift (Body 17, Buttons 16, Primär 19, skaliert mit Bildschirmhöhe),
  mehr Abstände, Hover/Pressed/Selected-Zustände, Team-Karten mit größeren
  Porträts, Pause- und Stützpunkt-Panel größer/responsive.
- NATO-Begriffe mit Tooltips bleiben (OPORD, Gefechtsstand (CP), S4),
  Fußzeile mit F1/F2/B/I-Hinweisen dezent.
- Responsive: Panelbreite und Schrift skalieren für 1080p/QHD/Handy,
  Stile werden bei Auflösungswechsel neu aufgebaut.

## Prüfen in Unity
Play stoppen, Patch entpacken und ersetzen, Unity fokussieren, Play:
Hauptmenü, alle Tabs, Stützpunkt betreten, Pause im Einsatz.
Screenshot vom Menü + FPS an Flocke.

## Grenzen
Kein Unity-Compile hier; Layout und Schriftgrößen entscheidet der Play-Test.
Studio/Karte/Kampf nutzen dasselbe Theme, ihre festen Layouts sind unverändert.
