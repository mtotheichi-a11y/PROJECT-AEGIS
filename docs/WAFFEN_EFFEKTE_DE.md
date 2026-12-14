# Waffen und Effekte

Stand: Patch v6 auf Branch `grafik-urp`. Alles prozedural, keine externen Assets,
keine Gameplay-Werte geaendert.

## Waffen pro Char
- Viki (Sturm): Sturmgewehr, tuerkiser Lichtstreifen
- Sophia (Sanitaet): Pistole + Sanitaetsgeraet mit leuchtendem Kreuz
- Mara (Aufklaerung): Scharfschuetzengewehr mit Zielfernrohr und Zweibein
- Jonas (Technik): Technik-Karabiner mit Antenne und Display
- Alex (Verteidigung): schweres Gewehr + Armschild
- Lena (Sturm): Kompakkarabiner
- Erik (Spezialkraefte): Spezial-MG mit Trommelmagazin
- Tom (Schutzschild): Großschild + Pistole

Anbindung: `Actors.Create` haengt die Waffe an jeden erzeugten Char
(Spieler, Team, Studio). Hand-Knochen werden gesucht
(`lowerarm02.R`, `hand13`, `hand.R` u. a.), Fallback ist ein Brustanker.
Die Waffe folgt der Handposition, zeigt aber immer in Blickrichtung der
Figur, damit unbekannte Knochen-Achsen nichts verdrehen. Alle Teile ohne
Collider, damit der Schuss-Raycast nicht blockiert wird.

## Effekte
- Muendungsfeuer mit Blitz-Quad und Punktlicht (nur Qualitaet Hoch)
- Leuchtspur/Tracer vom Lauf zum Trefferpunkt, auch bei Fehlschuss
- Trefferfunken und Blitz am Gegner, Gegner-Flash (`_Flash`) bleibt
- Tod: Funkenexplosion, Blitz und Bodenring statt stillem Verschwinden
- Team-Feuer: Tracer vom Unterstuetzer zum Ziel
- Faehigkeiten F1-F8: Schildblase, Impulsring, Stoerungsring, Scanring,
  Fokusfunken, Heilring/-funken, Vorratsfunken, Sprintring
- Spezial (Q): grosser Ring + Blitz
- Regen: Partikelregen um den Spieler, wenn Wetter = Regen

Anbindung an Bestand: `Defense.Fire/Hit/Use/Special/Heal/Tick/Clear`
und `Support.SupportTick`. Nur Darstellung, Schaden/Munition/Cooldowns
unveraendert.

## Qualitaet / Abschalten
Taste **F9** schaltet Hoch -> Niedrig -> Aus (wird gespeichert).
Niedrig: weniger Funken, kein Muendungslicht, duennerer Tracer, weniger Regen.
Effekte sind gepoolt (Tracer/Blitze/Ringe/Funken-Systeme).

## Pruefen in Unity
1. Play stoppen, Patch entpacken, ersetzen, Unity fokussieren.
2. Einsatz starten: Waffe in der Hand des Spielers und des Teams sichtbar?
3. Schiessen: Muendungsfeuer, Tracer, Funken am Gegner?
4. F1-F8 und Q testen, Gegner toeten (Explosion statt Verschwinden).
5. Wetter Regen abwarten oder Tag wechseln: Regen sichtbar?
6. Screenshot Kampf + Console an Flocke. In der Console steht pro Char
   `[AEGIS] Waffe ... (Hand: ...)` oder `(Fallback Brustanker)`.

## Grenzen
Kein Unity-Compile in Flockes Umgebung: Handposition, Waffenlage und
Effektstaerke entscheidet der Play-Test. Waffen sind detaillierte
Bauteil-Modelle, keine FBX-Assets; Griffhaltung folgt der bestehenden
Bereit-Animation, es gibt keine eigene Ziel-Animation.
