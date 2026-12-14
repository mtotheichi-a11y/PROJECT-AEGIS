# Einheitliches Design und NATO-Terminologie

Stand: Branch `grafik-urp`, AEGIS 8.9.6, Unity 6000.0.23f1, URP.
Reihenfolge bleibt: erst Windows-EXE fertig und testen, dann Android-APK.

## Design-System

Alle Bildschirme zeichnen über `Assets/AEGIS_World/Scripts/AegisUiTheme.cs`.
Keine eigenen Farben oder Button-Stile in einzelnen Scripts anlegen.

- Farben: `Ink` Text, `Muted` Nebentext, `Accent` Türkis, `AccentDark`,
  `Panel`/`PanelLight` Flächen, `Warning`, `Danger`, `Gold` für Ziele/Belohnung.
- Lagefarben nach APP-6: `Friendly` blau (eigene Kräfte), `Hostile` rot (Feind),
  `Neutral` grün, `Unknown` gelb.
- Abstände: `SpaceXs/S/M/L` (4/8/14/22), Kopfzeile `HeaderHeight`, Accent-Linie 3 px.
- Stile: `Title`, `Heading`, `Body`, `Caption`, `Card`, `TextField`,
  `TableHeader`, `TableRow`.
- Layout-Helfer: `Button`, `TermButton` (mit Tooltip), `SectionHeader`,
  `PanelBackground`, `Bar`, `Notice`.
- Rect-Helfer für feste Koordinaten (Studio, Lagebild, Gefechtsstand, Kampf,
  Nordpass): `Fill`, `Plate`, `Text`, `Key`, `BarRect`.
  Die alten Helfer in `Nordpass.cs` und `Studio.cs` delegieren dorthin,
  Layout und Spiellogik sind unverändert.

Bildschirme im System: Hauptmenü/Team-Karten (`DeadWorldGame.cs`),
Charakterstudio (`Studio.cs`), Lagebild und Gefechtsstand (`Operations.cs`),
Kampf/Gegnerarchiv/Ausrüstung/Nordpass (`Nordpass.cs`, `Feedback.cs`),
HUD-Kopfzeile und Glossar (`AegisUiOverlay`).

## NATO-Terminologie-Datenbank

Datei: `Assets/Resources/AEGIS_Data/nato_terminology.json`
(Resources-Ladeweg wie Paletten/Texturen, offline, keine Abhängigkeiten).

- 120 Einträge in 11 Kategorien: Dienstgrade, Einheiten und Verbände,
  Stab und Führung, Aufklärung und Lage, Feuer und Kampf,
  Logistik und Versorgung, Sanität, Spezialkräfte und Unterstützung,
  Karte/Symbole/Lagezeichen, Befehle/Meldungen/Verfahren, Luft und See.
- Jeder Eintrag: `id`, `de`, `en`, `abkuerzung`, `kategorie`,
  `definition_de`, `verwendung` (wo der Begriff im Spiel auftaucht).
- Kuratiert für das Spiel, keine amtliche Vorschrift. STANAG-Nummern nur,
  wo sie sicher bekannt sind (APP-6, STANAG 2019, STANAG 6001),
  sonst generische Begriffe ohne Nummer.

Zugriff über `Assets/AEGIS_World/Scripts/AegisTerminology.cs`:

- `AegisTerminology.De("gefechtsstand")` – deutsche Bezeichnung
- `AegisTerminology.Tooltip("einsatzbefehl")` – Tooltip-Text
- `AegisTerminology.Content(id, fallback)` – GUIContent mit Tooltip
- `AegisTerminology.Search(suche, kategorie)` – Suche/Filter
- `AegisUiTheme.TermButton(id, label)` – Button mit Begriff + Tooltip

Im Spiel sichtbar: HUD-Kopfzeile „Gefechtsstand Nord“, Button
„Begriffe [F2]“ oben rechts, Glossar-Panel mit Suche und Kategorie-Filtern,
Tabs „Lagebild / Stützpunkt / Ausrüstung“, „Einsatz starten (OPORD)“,
„Gefechtsstand (CP)“, „Versorgung (S4)“, SITREP im Einsatzprotokoll,
Lagebild-Beschriftung auf dem Radar.

### Begriffe pflegen oder erweitern

1. Eintrag in `nato_terminology.json` ergänzen, `id` eindeutig und klein
   mit Bindestrichen, alle Felder ausfüllen.
2. Keine erfundenen STANAG-Nummern oder Dienstgrad-Entsprechungen als
   sicher verkaufen; im Zweifel generisch formulieren.
3. In der UI neue Begriffe über `TermButton` oder `De(id)` einhängen,
   damit Tooltip und Glossar automatisch stimmen.

## Prüfschritte in Unity

1. Branch `grafik-urp` ziehen oder Komplett-ZIP v3 entpacken.
2. Unity 6000.0.23f1 öffnen, Linear Color Space, `AEGIS → URP einrichten`.
3. Play: Hauptmenü (Tabs, Team-Karten), Studio, Lagebild, Gefechtsstand,
   Kampf (SITREP, Radar-Lagebild), Gegnerarchiv, Ausrüstung.
4. F2 drücken: Glossar öffnet, Suche z. B. „MEDEVAC“, Kategorie-Filter testen,
   Tooltip über „Einsatz starten (OPORD)“ prüfen.
5. Screenshots Studio/HQ/Arena plus FPS an Flocke, Console-Fehler dazu.
6. `AEGIS → EXE bauen`, EXE testen. APK erst danach.

Grenzen: Kein Unity-Compile außerhalb von Michaels PC — Kompilierung,
Look und Positionen sind bis zum Play-Test ungetestet.
