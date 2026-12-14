# Waffenlage-Fix (Patch v12)

Stand: Patch v12 auf Branch `grafik-urp`. Nur Darstellung, keine Gameplay-Werte.

## Problem
Im Charakterstudio schwebte Viki Sturmgewehr seitlich neben der Hand und zeigte
quer: Das Rig mischte die Handposition zu 45 % mit einem Brustanker und hielt
die Waffe immer waagerecht in Blickrichtung, auch bei haengendem Arm.

## Fix
- Der Griffpunkt der Waffe (`Grip`, Mitte des Griffstuecks) liegt jetzt exakt
  an der Hand statt der Waffenursprung in der Naehe der Hand.
- Pose aus der Handhoehe: Arm haengt (Studio/Idle, Hand ~0,80 m) -> Waffe wird
  mit gesenkter Muendung getragen; Hand gehoben (Kampf, ~1,30 m) -> Waffe zeigt
  waagerecht nach vorn. Ueberblendung geglaettet, kein Zittern pro Frame.
- `lowerarm02.R`/`forearm` ist kein echter Handknochen: Griff wird um
  (0, -0,055, +0,02) m Richtung Handgelenk verschoben.
- Sicherheitsnetz: Griff bleibt innerhalb von 0,58 m um die Koerperachse.

## Korrekturwerte
Alle Werte stehen als Konstanten in `AegisCombatFx.WeaponTunings`
(`Assets/AEGIS_World/Scripts/AegisCombatFx.cs`), Reihenfolge Viki, Sophia,
Mara, Jonas, Alex, Lena, Erik, Tom. Pro Waffe:
- `Grip` lokaler Griffpunkt, `HandOffset` (rechts/hoch/vor, Meter)
- `CarryPitch`/`AimPitch` Muendungsneigung Studio/Kampf (Grad)
- `CarryYaw`/`AimYaw` seitliches Ausschwenken, `Roll` Verkanten (Grad)
- `AimHandHeight` Handhoehe fuer volle Zielpose (Meter)

Aktuelle Trage-Neigung: Viki 60, Sophia 34, Mara 66, Jonas 56, Alex 46,
Lena 52, Erik 62, Tom 10 (Schild bleibt fast senkrecht). Ziel-Neigung 0-3.

Feinjustierung nach Screenshot: Waffe zu weit aussen -> `HandOffset.x` kleiner;
Griff ueber/unter der Hand -> `HandOffset.y`; Muendung im Studio zu hoch/tief
-> `CarryPitch` groesser/kleiner; im Kampf zu hoch/tief -> `AimPitch`;
Waffe schwenkt zu frueh/spaet in Zielpose -> `AimHandHeight`.

## Pruefen in Unity
1. Play stoppen, Patch entpacken, ersetzen, Unity fokussieren, Kompilierung abwarten.
2. Studio: Viki und alle Chars durchschalten, Griff in der Hand, Muendung gesenkt?
3. Kampf/Einsatz: Waffe waagerecht nach vorn, Muendungsfeuer/Tracer am Lauf?
4. Screenshot Studio (Viki) + Kampf + Console an Flocke.

## Grenzen
Kein Unity-Compile in Flockes Umgebung, nur Klammer-/Member-Scan. Exakte
Handposition des `lowerarm02.R`-Knochens und Pose-Ueberblendung entscheidet
der Play-Test; Werte sind dann ueber die Konstanten oben schnell nachjustiert.
Keine eigene Ziel-Animation, Griffhaltung folgt der bestehenden Animation.
