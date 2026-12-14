# Asset-Quellen und Lizenzen (Patch v14)

Stand: 14.12.2026. Regel: Nur CC0 oder OFL mit dokumentierter Lizenz. Keine Assets mit unklarer Lizenz, keine Mixamo-Dateien im Repo (Account/ToS, siehe unten).

## Sounds (CC0)

### Kenney (kenney.nl) — CC0 1.0
Lizenzdatei liegt in jedem Paket (`License.txt`: Creative Commons Zero, kommerzielle Nutzung erlaubt, Namensnennung freiwillig). Download am 14.12.2026 über die offiziellen Paketseiten.

| Paket | Seite | Verwendete Dateien (Originalname) | Im Spiel als |
|---|---|---|---|
| Interface Sounds (1.0) | https://kenney.nl/assets/interface-sounds | click_001/002, select_001, confirmation_001, back_001, switch_001 | ui_click_*, ui_confirm, ui_back, empty_click |
| Impact Sounds (1.0) | https://kenney.nl/assets/impact-sounds | impactMetal_light_000/001, impactGeneric_light_000, impactPlate_heavy_000, impactPunch_medium_000, footstep_concrete/snow/grass_* | hit_*, kill_impact, hurt, step_* |
| RPG Audio | https://kenney.nl/assets/rpg-audio | metalClick, metalLatch | reload_click, reload_metal |
| Digital Audio | https://kenney.nl/assets/digital-audio | powerUp3/7, phaseJump1, zapThreeToneUp | ability, heal, ability_alt, special |
| Music Jingles | https://kenney.nl/assets/music-jingles | Steel jingles/jingles_STEEL00, Hit jingles/jingles_HIT00 | victory_jingle, defeat_jingle |

### OpenGameArt — CC0 1.0
| Asset | Autor | Seite | Datei | Verwendung |
|---|---|---|---|---|
| Basic Sound Effects | n4 | https://opengameart.org/content/basic-sound-effects | gunshot.mp3, explosion.mp3, explosion_distant.mp3 | shot_1/2, shot_heavy (Pitch-Varianten, gekürzt/normalisiert), explosion, explosion_distant (Tiefpass) |
| Rain (loopable) | Ylmir | https://opengameart.org/content/rain-loopable | Rain OGG.zip, darin 1.ogg | ambience_rain |
| wind whoosh loop | SketchMan3 | https://opengameart.org/content/wind-whoosh-loop | wind woosh loop.ogg | ambience_wind (Wetter + Nordpass-Fahrgeräusch) |
| Ambient Relaxing Loop | isaiah658 | https://opengameart.org/content/ambient-relaxing-loop | Ambient-Loop-isaiah658.ogg | music_loop |

Alle OpenGameArt-Einträge sind auf der jeweiligen Seite als CC0 ausgewiesen (geprüft 14.12.2026). CC0 = Public Domain, keine Namensnennung nötig, kommerzielle Nutzung erlaubt: https://creativecommons.org/publicdomain/zero/1.0/

### Sound-System
- `Assets/AEGIS_World/Scripts/AegisAudio.cs`: AudioSource-Pool (12 Quellen), Lautstärke + Musik-Lautstärke + Mute über PlayerPrefs, Optionen-Slider im Menü (Optionen → Ton/Lautstärke/Musik).
- Clips: `Assets/Resources/AEGIS_Audio/*.ogg`. Fehlende Clips werden still übersprungen; die alten synthetischen Treffertöne bleiben als Fallback bestehen.
- Angehängt an: Schuss/Team-Feuer/Treffer/Kill/Nachladen/leeres Magazin/Fähigkeiten F1–F8/Heilung/Spezial Q/Verletzung, UI-Buttons (Theme), Schritte (Stützpunkt + Kampf), Regen/Wind-Ambiente nach Wetter, Nordpass-Wind nach Tempo, Musik-Loop, Sieg-/Niederlage-Jingle.
- Audio-Modul `com.unity.modules.audio` ist im Manifest vorhanden.

## Schrift (OFL 1.1)

| Schrift | Designer | Quelle | Lizenz | Dateien |
|---|---|---|---|---|
| Rajdhani (Medium/SemiBold/Bold) | Indian Type Foundry | Google Fonts / Fontsource (latin-Subset, inkl. äöüÄÖÜß€) | SIL Open Font License 1.1 | Rajdhani-*.ttf |
| Orbitron (Bold) | Matt McInerney | Google Fonts / Fontsource (latin-Subset) | SIL Open Font License 1.1 | Orbitron-Bold.ttf |
| Share Tech Mono | Carrois Apostrophe | Google Fonts / Fontsource (latin-Subset) | SIL Open Font License 1.1 | ShareTechMono-Regular.ttf |

- OFL-Texte liegen daneben: `Assets/Resources/AEGIS_Fonts/*-OFL.txt`. OFL erlaubt Einbetten in Spiele, auch kommerziell; die Schriftdateien dürfen nicht einzeln verkauft werden.
- Einbindung: `AegisUiTheme` lädt Rajdhani-SemiBold für UI-Text/Buttons und Orbitron-Bold für Titel aus `Resources/AEGIS_Fonts`. Fehlt eine Datei, greift automatisch die Unity-Standardschrift (Fallback).
- Share Tech Mono liegt für Lagebild-/Terminal-Texte bereit (noch nicht überall verdrahtet).

## Texturen (CC0, ambientCG)

Download 14.12.2026, 1K JPG, NormalGL-Variante für Unity. Lizenz: CC0 1.0, https://docs.ambientcg.com/license/

| Asset | Seite | Im Projekt |
|---|---|---|
| Snow001 | https://ambientcg.com/view?id=Snow001 | Snow_Albedo/Normal/Roughness/MetallicSmoothness |
| Rock035 | https://ambientcg.com/view?id=Rock035 | Rock_* |
| Fabric060 | https://ambientcg.com/view?id=Fabric060 | Fabric_* |
| Leather011 | https://ambientcg.com/view?id=Leather011 | Leather_* |

- MetallicSmoothness wurde aus der Roughness-Map erzeugt (G = 1 − Roughness, R = 0), JPGs für den Patch komprimiert (Qualität 82–85), Import max. 1024, Aniso 16, Android ASTC über die bestehenden Meta-Einstellungen.
- Zuordnung über Farbrollen in `AegisBuildings.ApplyTexture` (Schnee-/Fels-/Stoff-/Leder-Farben). Bestehende Sets (Asphalt, Beton, Metall, Dach, Boden) siehe `docs/TEXTUR_QUELLEN_DE.md`.

## Animationen: Mixamo (kein Download, Account nötig)

Mixamo-Animationen brauchen einen kostenlosen Adobe/Mixamo-Account und dürfen nicht weitergegeben werden. Deshalb liegen **keine** Mixamo-Dateien im Repo/Patch. Michael lädt sie selbst herunter, Flocke bindet sie danach ein.

### Konkrete Animationsliste (Suchbegriffe auf mixamo.com)
Priorität 1 (Kampf):
1. `Rifle Aiming Idle` — Ziel-Idle Gewehr
2. `Firing Rifle` / `Shoot Rifle` — Schießen Gewehr
3. `Reloading` / `Rifle Reload` — Nachladen
4. `Pistol Idle` + `Shooting` (Pistole) — Sophia/Tom
5. `Crouching Idle` / `Crouch Walk` — Deckung
6. `Hit Reaction` / `Standing React Large` — Treffer
7. `Dying` / `Falling Back Death` — Tod
8. `Walking` + `Running` + `Strafe Left/Right` — Bewegung mit Waffe (`Rifle Walk`, `Rifle Run` wenn vorhanden)

Priorität 2 (Studio/Leben):
9. `Breathing Idle` / `Idle` — Studio-Stand
10. `Talking` / `Standing Talking` — Gespräche Quartier
11. `Sitting` / `Sitting Talking` — Quartier/Sanität
12. `Typing` / `Working On Device` — Gefechtsstand/Technik (Jonas)
13. `Kneeling` / `CPR` — Sanität (Sophia)
14. `Salute` — militärischer Gruß (Menü/Studio)
15. `Waving` — Begrüßung NPCs

### Import-Anleitung für Michael
1. mixamo.com öffnen, mit Adobe-Konto anmelden (kostenlos).
2. Optional: eigenes Char-Modell hochladen (Upload Character, FBX aus dem Projekt) — oder Standardfigur (z. B. X Bot/Y Bot) wählen; Animationen lassen sich in Unity per Humanoid-Rig übertragen.
3. Animation suchen, Vorschau prüfen, **Download**: Format **FBX Binary**, Skin **Without Skin** (nur Animation), Frames **30**, Keyframe Reduction **none**.
4. Dateien unverändert in einen Ordner legen (z. B. `Mixamo/` auf dem PC) und Flocke die Dateinamen/Liste schicken oder den Ordner als ZIP hochladen.
5. Flocke bindet ein: Unity Humanoid-Avatar, Animator/Clip-Zuordnung an Kampf (Zielen/Schießen/Nachladen/Treffer), Studio (Idle/Talking) und NPCs. Waffenlage wird danach neu justiert.
6. Wichtig: Mixamo-Dateien nicht ins öffentliche Repo pushen und nicht weitergeben (ToS); im Spiel selbst ist die Nutzung erlaubt.
