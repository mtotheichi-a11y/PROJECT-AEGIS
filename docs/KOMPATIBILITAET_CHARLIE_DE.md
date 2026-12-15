# PROJECT AEGIS Charlie – Kompatibilitaets-Paket

Basis: grafik-urp inkl. ChatGPT-Stand und Tor-Szene (Nordtor 03).
Unity 6000.0.23f1, URP 17.0.3, Windows bis Charlie, keine APK.
Alles Erreichte erhalten: URP, UI/NATO, Gebaeude/Fahrzeuge, Texturen,
Waffen/Effekte, Innenraeume, Nordpass, Anime-HQ, Assets/Sounds, GPU, Tor.

## Gefundene Probleme und Fixes (Code bereinigt, keine neuen Features)

1. Kein URP-Pipeline-Asset im Paket, Einrichtung nur manuell per Menue.
   Ohne diesen Schritt lief das Projekt in Built-in, URP-Shader/Materialien
   pink bzw. "funktioniert nicht". Jetzt: automatische, idempotente
   URP-Einrichtung beim ersten Oeffnen (AegisUrpSetup.AutoSetup),
   ohne Dialog, Fehler sichtbar im Log statt Exception.
2. 118 Dateien/Ordner ohne .meta (Modelle, Texturen, Scripts, Shader,
   Paletten, Portraits). Alle .meta erzeugt, GUIDs stabil, keine Duplikate.
3. EveningSky war reiner Built-in-CG-Shader. URP-SubShader (HLSL) davor
   gesetzt, Built-in als Fallback erhalten.
4. AegisModels warf Exceptions bei fehlendem Modell/Shader und brach die
   Szene ab. Jetzt: Fehler sichtbar loggen, Platzhalter/Ersatz-Himmel,
   Rest der Szene laeuft.
5. Globales Volume konnte Setup per Exception abbrechen; jetzt Guard.

## Statisch geprueft

- Unity 6000.0.23f1, Manifest URP 17.0.3, Module Audio/IMGUI/Physics/
  Animation/JsonSerialize/ImageConversion/ParticleSystem vollstaendig.
- 44 Scripts: keine echten Klassen-/Member-Duplikate (Partial Classes
  DeadWorldGame/Campaign/Defense geprueft), Editor-Code nur in
  Editor-Ordnern, Reflection nur mit Guard.
- .meta vollstaendig, keine GUID-Duplikate; einzige nicht lokale GUIDs
  sind die 5 URP-Paket-Scripts im VolumeProfile.
- Build-Szene DeadWorld.unity aktiviert, Script-GUID passt.
- Resources-Referenzen exakt; AvatarOverrides/Kulisse sind optionale,
  null-gepruefte Nutzer-Overrides.
- Visuals.bytes: 23 Modelle, alle Add-Schluessel vorhanden, Laenge exakt.
- Shader: URP-Includes inkl. CommonMaterial (LerpWhiteTo), Material-
  Shader-GUIDs loesen auf, keine leeren YAML-Mappings.

Ehrlich: hier kein Unity-Compile-Test. Michaels Oeffnen ist der echte Test.

## Start (minimal)

1. ZIP entpacken oder 3 Teile mit 7-Zip (Teil .001 oeffnen).
2. Ordner in Unity Hub hinzufuegen, mit 6000.0.23f1 oeffnen, Import abwarten.
3. Console: "[AEGIS] URP eingerichtet" muss erscheinen, kein Safe Mode, kein Rot.
4. Play, Tor-Szene pruefen, Screenshot Tor + Console schicken.
   Falls Fehler: Screenshot der roten Console-Zeilen schicken, nicht raten.
