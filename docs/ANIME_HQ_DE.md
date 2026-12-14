# AEGIS Anime-HQ – Grafikziel und nächster Modell-Schritt

Stand: Patch v13 (Anime-HQ-Pass). Ziel von Michael: **Anime, aber hochwertiger** –
fotorealistische Licht- und Materialqualität, detaillierte Haut, Haare, Stoff
und Leder, natürliche Proportionen und Foto-Kamera, aber die Chars bleiben
Anime. Realistischere Chars und After-Dark-Outfits sind zusätzlich gewünscht,
soweit mit den vorhandenen Modellen möglich. Keine explizite Nacktheit.

## Was Patch v13 macht

### Char-Shader (`AEGIS/CharacterCelURP`)
- Weiche Cel-Bänder mit 28 % kontinuierlichem Licht statt harter Stufen
  (`_CelBlend` steuert Anime ↔ weich/realistisch).
- Haut: Wrap-Licht, warmer Terminator und Transmission gegen das Licht
  (SSS-Anmutung), eigener Schatten-Tint.
- Haar: anisotropes Glanzband mit zwei versetzten Bändern, Strähnen-Detail.
- Auge: eigenes Material mit scharfem Catchlight und nassem Fresnel-Saum.
- Stoff mit Sheen, Leder mit breitem Glanz, Rüstung/Metall mit
  Umgebungsreflexion und getöntem Specular.
- Detail-Normal- und Detail-Roughness-Maps (1024) werden jetzt mit eigener
  Skalierung pro Oberfläche gesampelt statt unskaliert.
- Feinerer Rim (Power 4,5), Outline dünner (0,0011 m) und weicher.

### Material-Klassifizierung (`CharacterMaterials`)
Refined-Materialien liefen vorher alle als „Stoff“. Jetzt erkennt der Code
Oberflächen am Namen und vergibt eigenes Licht:

| Name enthält | Typ | Detail |
|---|---|---|
| eyeball, iris, pupil | Auge | – |
| hair, fringe, eyelash, brow | Haar | HairDetail |
| skin, face, hand, body, teeth | Haut | SkinDetail |
| leather, boot, glove, harness | Leder | LeatherDetail |
| armor, metal, plate, shell, binding, brass, gunmetal, pewter | Rüstung | ArmorDetail |
| alles andere | Stoff | FabricDetail |

**Wichtig für neue Exporte:** Materialnamen so wählen, dass diese Regeln
greifen (z. B. `Viki Skin`, `Viki Hair`, `Boot Leather`, `Gunmetal Shell`).

### Studio als Foto-Set
- Warmes Hauptlicht, dezenter Saum, Füllung plus neues Haarlicht von oben
  hinten; weiche Schatten, HDR-Kamera.
- Eigenes Studio-Volume (nur im Studio aktiv): Tiefenschärfe mit Fokus auf
  den Char (Porträt stärker als Ganzkörper), Farbgrade, Bloom, Vignette,
  SMAA an der Studiokamera. Hintergrund dunkler für Tiefentrennung.
- Globales Volume-Profil: etwas mehr Sättigung/Kontrast, Bloom und Vignette
  feinjustiert.

### Realismus-Regler im Studio
Leiste unter der Kopfzeile: **Anime ↔ Realistischer** als Slider plus
Profil-Button (Anime / Realistisch 78 %).
- Weicheres Licht statt Cel-Stufen (`_CelBlend` 0,78 → 0,16), mehr
  Wrap/SSS/Detail/Umgebungsreflexion, weniger Rim.
- Licht wird wärmer und gerichteter, Ambient sinkt, Kamera wird zum
  Teleobjektiv (FOV 28° → 23°, mehr Kompression wie ein Foto),
  Tiefenschärfe stärker.
- Proportionen nur dezent über Skalierung (schmaler/höher). Echte
  Proportionen und Gesichter brauchen neue Modelle, siehe Checkliste.
- Wirkt nur im Studio (Materialien werden geklont), Kampf und Kampagne
  bleiben unverändert.

### After-Dark-Outfits im Studio
Button **After Dark:** Aus → Leder Schwarz → Neon Nacht → Samt Weinrot.
- Material-/Farbvarianten pro Char mit eigener Accent-Farbe: dunkles
  Leder mit Glanz, Neon mit Accent-Rim und leichtem Emissive, Samt in
  Weinrot mit Sheen. Haut, Haare und Augen bleiben natürlich.
- Vorhandene After-Dark-Modelle (`_night`) bleiben über die Outfit-Buttons
  wählbar, wo vorhanden (Viki, Sophia, Mara, Lena). Für die übrigen Chars
  wirkt die Variante auf Einsatz-/Refined-Modellen.
- Keine Nacktheit, keine neuen Modelle in diesem Patch.

### Texturen
- Menü `AEGIS → Char-Qualität → Textur-Import optimieren`: Char-Albedo und
  Haut bis 2048, Porträts 512, Aniso 16, Mipmaps, Clamp statt Kacheln,
  HQ-Kompression, Android ASTC 6×6 max. 1024.
- Detail-Maps bleiben 1024 und werden im Shader stärker genutzt.

## Ehrliche Grenzen
- Die aktuellen Char-Texturen sind meist 256–1024 px. Der Shader holt mehr
  heraus, aber echte Haut-/Gesichtsdetails entstehen nicht aus dem Nichts.
- Foto-Realismus wie in der Referenz braucht neue Modelle und 2048er-
  Texturen. Der Realismus-Regler ist die Brücke dahin, kein Ersatz.
- Kein Unity-Compile in der Entwicklungsumgebung: Shader, Studio-Volume
  (Reflection) und Regler entscheidet der Play-Test bei Michael.

## Checkliste: nächster Modell-Schritt (VRoid 2048)
1. Char in VRoid Studio öffnen, Outfit und Haare finalisieren.
2. Texturen in **2048×2048** exportieren (Gesicht/Haut und Haupt-Outfit),
   Haare mindestens 1024 mit sauberer Alpha.
3. Materialnamen nach der Tabelle oben vergeben (Skin, Hair, Eye, Leather,
   Armor), damit die Klassifizierung automatisch greift.
4. Als VRM oder FBX exportieren, Knochennamen dokumentieren
   (Hand-Anker für Waffenlage).
5. In Unity importieren, Menü `AEGIS → Char-Qualität → Textur-Import
   optimieren` ausführen.
6. Im Studio prüfen: Ganzkörper, Halbnah, Porträt, Realismus 0 % / 50 % /
   100 %, After-Dark-Stile, Screenshot je Char.
7. Erst danach EXE bauen und testen, APK erst nach der EXE.

## Michael-Schritte für Patch v13
1. Play stoppen, Patch-ZIP in den Projektordner entpacken, alles ersetzen.
2. Unity fokussieren, Kompilierung abwarten, Console leeren.
3. Optional: `AEGIS → Char-Qualität → Textur-Import optimieren`.
4. Play, Charakterstudio: Viki/Jonas Porträt und Ganzkörper, Realismus-
   Slider bewegen, After-Dark-Stile durchschalten, Licht Aurora/Abend/Eis.
5. Screenshot Studio (Porträt + Ganzkörper) und Console an Flocke.
