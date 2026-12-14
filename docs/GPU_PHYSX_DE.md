# AEGIS GPU + PhysX (Patch v15)

## Einrichten
1. Patch entpacken, Dateien ersetzen, Unity fokussieren.
2. Menü `AEGIS → GPU → Einrichten (GPU Skinning + Batching + PhysX)` ausführen.
3. Optional `AEGIS → GPU → Status anzeigen` (Console: Karte, VRAM, Compute).
4. Play: F9 Effekt-Qualität, F10 Performance-Anzeige, F11 Haar-/Stoff-Spring-Bones.

## Was neu ist
- **GPU Skinning** (PlayerSettings): Char-Animation auf der Grafikkarte statt CPU.
  Dazu Batching (Standalone statisch+dynamisch, Android statisch), SRP Batcher,
  SkinWeights 4, Anisotropie an.
- **Compute-Partikel:** Regen, Schnee und Funken laufen im Compute-Shader
  (`Assets/Resources/AEGIS_Gpu/AegisParticles.compute`, 8192 Partikel) und werden
  instanziert als Billboard-Quads gezeichnet. Qualität über F9 (Hoch/Niedrig/Aus).
  Ohne Compute-Unterstützung (ältere Android-Geräte) greift automatisch das
  bisherige ParticleSystem als Fallback, nichts geht kaputt.
- **PhysX:** Unity-Physik auf stabile 60 Hz, Solver genauer. Gegner zerfallen
  beim Tod in physikalische Trümmerstücke (Rigidbody + Collider, Impuls,
  verschwinden nach 2,6 s). Nur Darstellung, keine Gameplay-Werte geändert.
- **Fahrzeug-Federung:** Räder und Karosserie federn sichtbar, Stärke folgt der
  Geschwindigkeit. Standposition bleibt stabil.
- **Haar-/Stoff-Spring-Bones:** Knochen mit hair/ponytail/skirt/cloth/cape/
  ribbon/tail federn der Bewegung nach. Abschaltbar mit F11. Ohne passende
  Knochen im Modell passiert nichts.
- **Performance-Anzeige F10:** FPS, Frame-Zeit, Grafikkarte, VRAM,
  Compute-Status, FX-Qualität, Spring-Bones.

## NVIDIA / RTX 3060 Ti
- GPU Skinning, Compute und Instancing nutzt die Karte direkt. CUDA selbst
  läuft nicht in Unity, Compute Shader sind der Unity-Weg auf die GPU.
- **DLSS ist bewusst nicht eingebaut:** In URP braucht DLSS ein Zusatzpaket.
  Auf 1080p schafft die RTX 3060 Ti AEGIS nativ, DLSS wäre erst bei 1440p/4K
  oder schwächerer Karte sinnvoll.
- PhysX läuft in Unity auf der CPU (Unity-Physik), nicht als GPU-PhysX.
  GPU-PhysX gibt es in Unity nicht; die Solver-Einstellungen sind der Hebel.

## APK-Grenzen
- GPU Skinning und Compute gehen auf dem S26 FE, Partikelmenge ist über
  F9 dosierbar. Fallback ohne Compute ist eingebaut.
- Trümmer sind auf 7 (Niedrig) bzw. 14 (Hoch) Stücke begrenzt.
