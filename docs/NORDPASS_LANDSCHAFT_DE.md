# Nordpass-Landschaft

Fahrmodus (Lynx/Atlas/Falke/Boreas) bekommt eine gefüllte Winterlandschaft.
Streckenführung, Fahrzeugwerte und Kamera sind unverändert, Fahrbahn bleibt frei.

## Neu
- Nadelbäume mit Schneekappen, Felsen mit Schnee, Schneeverwehungen am Straßenrand
- Reflektoren (rot außen, weiß innen), Schilder: NORDPASS, KURVE, GEFECHTSSTAND (CP),
  VORSICHT GLATTEIS, MEDEVAC, ISTAR, STÜTZPUNKT NORD, VERSORGUNG (S4)
- Strommasten mit Leitungen, Schneezäune, zwei Wachtürme, Baracke
- Tunnelportal mit Warnstreifen und Schild „TUNNEL NORDPASS“ (Durchfahrt frei)
- Entfernte Bergkette mit Schnee, Wolken, Nebel, Schneefall um die Kamera
- Fahrzeuge: Scheinwerfer als echtes Spot-Licht, Rücklicht-Glühen, Dachreling,
  Kennzeichen, Antenne, Ersatzrad (Atlas), Blaulichtbalken (Boreas),
  Schnee-Spritzer hinter den Rädern und Abgas, Stärke folgt der Geschwindigkeit

## Technik
- Neues Modul `Assets/AEGIS_World/Scripts/AegisNordpassLandscape.cs`,
  eingehängt in `PassDrive` (Dekoration, Fahrzeug-FX, Nebel-Restore beim Verlassen).
- Deterministisch platziert, Deko ohne Collider, Partikel gedeckelt
  (Schneefall 700, Spritzer 260, Abgas 90 je Fahrzeug, nur aktives Fahrzeug sichtbar).

## Prüfen
Play → Nordpass fahren: Bäume/Felsen/Schilder beidseitig, Tunnel durchfahren,
Scheinwerfer und Spritzer bei Tempo, Console ohne Rot, FPS notieren.
