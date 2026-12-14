# Textur-Quellen (CC0 + prozedural)

Download-Datum: 14.12.2026. Alle externen Texturen sind CC0 (Public Domain), keine Namensnennung nötig, kommerzielle Nutzung erlaubt.

## ambientCG (CC0)
- Asphalt001 – Asphalt/Boden – https://ambientcg.com/a/Asphalt001 – Lizenz CC0 – 2K JPG (Color, NormalGL, Roughness), im Projekt als Asphalt_Albedo/Normal 2048, Roughness 1024.
- Concrete034 – Beton/Wand – https://ambientcg.com/a/Concrete034 – CC0 – 2K JPG, als Concrete_*.
- MetalPlates006 – Metallplatten – https://ambientcg.com/a/MetalPlates006 – CC0 – 2K JPG inkl. Metalness, als Metal_*.
- RoofingTiles001 – Dachziegel – https://ambientcg.com/a/RoofingTiles001 – CC0 – 2K JPG, als Roof_*.
- Ground054 – Boden/Erde – https://ambientcg.com/a/Ground054 – CC0 – 2K JPG, als Ground_*.
Lizenzseite: https://ambientcg.com/license (CC0 1.0). Normal-Maps: NormalGL-Variante (Unity/OpenGL), nicht NormalDX.

## Prozedural (eigene Erzeugung, keine Lizenzfrage)
- Trim-Sheet 2048 (sechs Bänder), Fahrzeug-Tarnung 1024, Char-Detail-Normals 1024 (Stoff, Leder, Rüstung, Haut, Haar) – per Python/PIL erzeugt.
- Char-Diffuse 256→1024 hochskaliert/geschärft, Porträts auf 512 Breite hochskaliert/geschärft. Ehrlich: Hochskalieren erzeugt keine neuen Details; echte 2048-Char-Albedo braucht neue Quelltexturen oder Backen aus den Modellen.

## Import
- Albedo/Normal 2048, Roughness/MetallicSmoothness 1024, Aniso 16, Mipmaps, Repeat.
- Android/APK später: ASTC 6x6, max 1024 (per Menü AEGIS → Texturen → Import optimieren gesetzt).
