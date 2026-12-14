# PROJECT AEGIS – BETA 1.1 Release-Notes

Stand: alle Patches v1 bis v15 in einem Komplettstand. Version in
PlayerSettings (bundleVersion BETA 1.1), im Menü, in der Kopfzeile und im
EXE-Dateinamen `PROJECT-AEGIS_BETA_1.1.exe`.

## Grafik
- URP statt Built-in, einheitliches dunkles AEGIS-Design in allen Bildschirmen
- Anime hochwertiger: weiche Cel-Bänder, warme Haut, Haar-Glanz, Augen-Catchlight,
  Stoff/Leder/Rüstung getrennt, Studio als Foto-Set mit Tiefenschärfe
- Realismus-Slider Anime ↔ Realistischer, After-Dark-Outfits
  (Leder Schwarz, Neon Nacht, Samt Weinrot)
- CC0-Texturen 1K/2K (ambientCG) für Asphalt, Beton, Metall, Dach, Boden,
  Schnee, Fels, Stoff, Leder; Trim-Sheet 2048; Char-Detail-Normals
- Gebäude, Fahrzeuge, Props, betretbare Innenräume, Nordpass-Landschaft
- Waffen pro Char in der Hand, Mündungsfeuer, Leuchtspuren, Trefferfunken,
  Fähigkeits-Effekte, Regen und Schneefall

## GPU + PhysX
- GPU Skinning, Batching, SRP Batcher (Menü AEGIS/GPU/Einrichten)
- Compute-Partikel für Regen/Schnee/Funken mit ParticleSystem-Fallback (APK)
- PhysX 60 Hz, Gegner-Trümmer, Fahrzeug-Federung, Haar-/Stoff-Spring-Bones
- F9 Effekt-Qualität, F10 Performance-Anzeige, F11 Spring-Bones

## UI + Inhalt
- Neues Hauptmenü mit Status-Chips, Tabs, Team-Karten mit Porträts
- NATO-Terminologie-Datenbank: 120 Begriffe, Glossar mit F2, Tooltips
- Schrift Rajdhani/Orbitron, 34 Sounds (CC0), Musik-Loop, Lautstärke-Optionen
- Schilder klein, beidseitig lesbar; runde Partikel

## Bekannte Grenzen
- Echte Foto-Charaktere brauchen neue Modelle und 2048er-Texturen
  (VRoid-Export, Checkliste in docs/ANIME_HQ_DE.md)
- DLSS nicht eingebaut (URP-Zusatzpaket nötig, 1080p nativ auf RTX 3060 Ti)
- Mixamo-Animationen noch nicht importiert (Liste in docs/ASSET_QUELLEN_DE.md)
- APK erst nach bestandener EXE-Checkliste (docs/BETA_1_1_TEST_DE.md)
