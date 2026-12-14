# AEGIS Grafik-Integration (Stand 8.9.6)

## Befund

- Unity 6000.0.23f1, Produktversion 8.9.6, **Built-in Render Pipeline** (kein URP im `Packages/manifest.json`, nur Unity-Basismodule).
- Eine Bootstrap-Szene `Assets/Scenes/DeadWorld.unity`; Studio, HQ, Welt/Arena werden weitgehend per Code erzeugt (`Studio.cs`, `Headquarters.cs`, `World.cs`, `DeadWorldGame.cs`).
- Acht Chars (Viki, Sophia, Mara, Jonas, Alex, Lena, Erik, Tom) plus Night-Varianten (Viki/Sophia/Mara/Lena) und Refined-Modelle (erste fünf). Eigene Built-in-Shader: `Silk.shader`, `Archive.shader`, `Skyline.shader`, `Machine.shader`.
- `Assets/AEGIS_Graphics/` (Grafikpaket v1, URP + Built-in-Fallback) liegt bereits im Repo.

## Grafik-Schwachstellen

1. Kein Post-Processing: kein ACES-Tonemapping, kein Bloom, keine Farbkorrektur.
2. Flaches Ambient-Licht statt Umgebungslicht/Reflection Probes — Metall, Leder, Haar wirken matt.
3. Char-Texturen uneinheitlich: Refined-Diffuse meist 256×256, 2048er-Dermis nur für Viki/Sophia/Mara/Lena.
4. Keine Normal-/Mask-Maps im `CharacterMaterials`-System (nur Albedo/Tint/Smoothness/Metallic/Alpha).
5. Level aus flachen Farb-Primitiven (Standard-Material), ohne Trim-Sheet, Decals, Kantenabnutzung.
6. Licht je Bereich getrennt eingestellt (Studio Key/Edge/Fill, Welt Sonne/Rim, HQ nur Sonne) — kein einheitliches Rig.
7. Porträts uneinheitlich (294×202 vs. 180×132), fast keine `.meta`-Dateien (GUIDs/Import-Settings nicht gesichert), fast alles unter `Resources`.

## Entscheidung: Built-in verbessern oder URP-Wechsel?

| Weg | Vorteile | Nachteile |
|---|---|---|
| Built-in gezielt verbessern | Kein Pipeline-Umbau, bestehende Shader/Szenen laufen weiter, schnellster Weg zur testbaren EXE | Kein modernes Post-Processing ohne Zusatzpaket, begrenzte Licht-/Schattenqualität, Grafikpaket nur über Built-in-Fallback nutzbar |
| Wechsel auf URP | ACES, Bloom, Volume-Profil und URP-Shader aus `AEGIS_Graphics` voll nutzbar, besseres Licht, zukunftssicher für APK | Eigener Integrationsschritt: Paket installieren, Materialien konvertieren, alles in Unity testen, Risiko von Darstellungsfehlern |

**Empfehlung für EXE zuerst:** Erst die Windows-EXE mit Built-in lauffähig bauen und testen (Funktion sichern), dann auf einem eigenen Branch `grafik-urp` den URP-Wechsel mit dem Grafikpaket integrieren und per Screenshot/FPS-Vergleich entscheiden. So bleibt immer eine funktionierende EXE als Rückfall.

## Konkrete Integrationsschritte

1. `CharacterMaterials.cs`: Material-Erzeugung auf `AEGIS_Graphics`-Presets umstellen (Accent-Farben je Char), Normal-/Mask-Map-Slots ergänzen, Outline-Material als zweiten Slot.
2. `Studio.cs` / `Headquarters.cs` / `World.cs`: Licht-Erzeugung durch `AegisGraphicsRig`-Profile (Studio/HQ/Arena) ersetzen — warmes Key mit Soft Shadows, kühles Fill, türkises Rim, Ambient/Hemisphere statt flachem Ambient.
3. Level-Primitive in HQ/Welt: Standard-Material durch Level-Trim-Material (`AEGIS_Level_HQ/Arena/Studio`) ersetzen, Warn-Gelb bleibt erhalten.
4. Kamera: Post-Processing/Volume-Profil (ACES, Bloom dezent, Vignette) — bei Built-in nur mit Zusatzlösung, bei URP direkt aus dem Paket.
5. Texturen: Import-Settings setzen (sRGB/Normal/Linear, Mipmaps, Anisotropie 8, ASTC für APK), `.meta`-Dateien durch Unity-Import erzeugen und committen.
6. Player Settings vervollständigen: Company (statt `DefaultCompany`), Produktname, Icon, Auflösung/Fullscreen.

## Fehlende Binärdateien (63)

Diese Dateien kann der GitHub-Connector nicht übertragen. Michael ergänzt sie per GitHub Desktop/CLI oder Git LFS aus der Starter-EXE bzw. seinem Projektordner, Pfade relativ zur Repo-Wurzel:

```
Assets/Resources/Aegis/Neon.jpg
Assets/Resources/Aegis/alex.fbx
Assets/Resources/Aegis/erik.fbx
Assets/Resources/Aegis/jonas.fbx
Assets/Resources/Aegis/lena.fbx
Assets/Resources/Aegis/lena_dermis.png
Assets/Resources/Aegis/lena_night.fbx
Assets/Resources/Aegis/mara.fbx
Assets/Resources/Aegis/mara_dermis.png
Assets/Resources/Aegis/mara_night.fbx
Assets/Resources/Aegis/sophia.fbx
Assets/Resources/Aegis/sophia_dermis.png
Assets/Resources/Aegis/sophia_night.fbx
Assets/Resources/Aegis/tom.fbx
Assets/Resources/Aegis/viki.fbx
Assets/Resources/Aegis/viki_dermis.png
Assets/Resources/Aegis/viki_night.fbx
Assets/Resources/CharacterTextures/alex_refined/diffuse_0.png
Assets/Resources/CharacterTextures/alex_refined/diffuse_1.png
Assets/Resources/CharacterTextures/alex_refined/diffuse_2.png
Assets/Resources/CharacterTextures/alex_refined/diffuse_3.png
Assets/Resources/CharacterTextures/jonas_refined/diffuse_0.png
Assets/Resources/CharacterTextures/jonas_refined/diffuse_1.png
Assets/Resources/CharacterTextures/jonas_refined/diffuse_2.png
Assets/Resources/CharacterTextures/jonas_refined/diffuse_3.png
Assets/Resources/CharacterTextures/mara_refined/diffuse_0.png
Assets/Resources/CharacterTextures/mara_refined/diffuse_1.png
Assets/Resources/CharacterTextures/mara_refined/diffuse_2.png
Assets/Resources/CharacterTextures/mara_refined/diffuse_3.png
Assets/Resources/CharacterTextures/sophia_refined/diffuse_0.png
Assets/Resources/CharacterTextures/sophia_refined/diffuse_1.png
Assets/Resources/CharacterTextures/sophia_refined/diffuse_2.png
Assets/Resources/CharacterTextures/sophia_refined/diffuse_3.png
Assets/Resources/CharacterTextures/viki_refined/diffuse_1.jpg
Assets/Resources/CharacterTextures/viki_refined/diffuse_10.png
Assets/Resources/CharacterTextures/viki_refined/diffuse_11.png
Assets/Resources/CharacterTextures/viki_refined/diffuse_12.png
Assets/Resources/CharacterTextures/viki_refined/diffuse_13.png
Assets/Resources/CharacterTextures/viki_refined/diffuse_4.jpg
Assets/Resources/CharacterTextures/viki_refined/diffuse_7.jpg
Assets/Resources/CharacterTextures/viki_refined/diffuse_9.png
Assets/Resources/Characters/alex_refined.fbx
Assets/Resources/Characters/jonas_refined.fbx
Assets/Resources/Characters/mara_refined.fbx
Assets/Resources/Characters/sophia_refined.fbx
Assets/Resources/Characters/viki_refined.fbx
Assets/Resources/Nordpass/Bezirk.png
Assets/Resources/Nordpass/bastion.bytes
Assets/Resources/Nordpass/colossus.bytes
Assets/Resources/Nordpass/gear.png
Assets/Resources/Nordpass/manta.bytes
Assets/Resources/Nordpass/runner.bytes
Assets/Resources/Nordpass/sentinel.bytes
Assets/Resources/Nordpass/spore.bytes
Assets/Resources/Nordpass/team.png
Assets/Resources/Portraits/alex.png
Assets/Resources/Portraits/erik.png
Assets/Resources/Portraits/jonas.png
Assets/Resources/Portraits/lena.png
Assets/Resources/Portraits/mara.png
Assets/Resources/Portraits/sophia.png
Assets/Resources/Portraits/tom.png
Assets/Resources/Portraits/viki.png
```

Zusätzlich fehlen die drei Trim-Texturen aus dem Grafikpaket:
`Assets/AEGIS_Graphics/Textures/AEGIS_Trim_Albedo.png`, `AEGIS_Trim_Normal.png`, `AEGIS_Trim_Roughness.png` (liegen in `PROJECT-AEGIS_Repo-Starter.zip`).

## EXE-Test-Checkliste (vor APK)

- [ ] Projekt mit Unity 6000.0.23f1 öffnen, Import ohne Fehler, `.meta` erzeugt
- [ ] Windows-Build über Editor-Menü / `AEGIS → EXE bauen (Windows 64-bit)`
- [ ] Start, Studio: alle acht Chars, Licht/Schatten, Texturen
- [ ] HQ und Arena/Welt: Level-Material, FPS, Schatten
- [ ] Missionen und Saves funktionieren
- [ ] UI/Porträts scharf, Auflösung/Fullscreen korrekt
- [ ] Erst danach APK: gleiches Package/Signatur, versionCode erhöhen, Update statt Neuinstallation, S26-FE-Test
