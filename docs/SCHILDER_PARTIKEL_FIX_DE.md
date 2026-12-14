# Schilder- und Partikel-Fix v10

## Ursache Riesenschilder
Unity rechnet die Welthöhe von TextMesh als `characterSize * fontSize / 10`.
Mit `characterSize = 0.16` und `fontSize = 64` waren die Buchstaben rund 1 m hoch,
lange Begriffe wie GEFECHTSSTAND · CP mehrere Meter breit. Dazu war die Beschriftung
nur einseitig und je nach Schild-Rotation spiegelverkehrt zur Kamera.

## Fix
- `AegisProps.Text`: `size` ist jetzt die gewünschte Buchstabenhöhe in Metern
  (0,13 m), `characterSize` wird daraus berechnet und zusätzlich auf die
  Tafelbreite eingepasst (lange Begriffe werden kleiner statt breiter).
- Beschriftung beidseitig: Vorder- und Rückseite der Tafel, jeweils korrekt
  ausgerichtet, nie spiegelverkehrt – Stützpunkt, Stationen, Gefechtsstand,
  Nordpass-Streckenschilder und Tunnelportal.
- Straßenschilder kleiner (Tafel 1,45 × 0,44 m, Höhe 1,32 m) und aus der
  Kampfbahn an den Rand verschoben (x ±8,1 statt ±6,4).
- Stationsschilder dezenter (0,13 m Buchstabenhöhe, auf 1,72 m eingepasst).

## Runde Partikel
- Neues `AegisCombatFx.ParticleMat()`: prozedurale radiale Soft-Textur
  (64×64, Smoothstep-Rand) auf URP Particles/Unlit, Alpha-Blending, kein Z-Write.
- Eingesetzt für Schneefall, Schnee-Spritzer, Abgas, Kampffunken und Regen –
  vorher texturloses Material, daher eckige Quads.
- Schneeflocken kleiner (0,03–0,08 m statt 0,05–0,13 m).

## Prüfung
Play: Kampf im Stützpunkt (Schilder lesbar, klein, Sicht frei), Stationen,
Nordpass fahren (Schilder beidseitig lesbar, runde Flocken), Regen-Einsatz.
