using System.Collections.Generic;
using UnityEngine;

namespace AegisWorld
{
    /// <summary>
    /// Einheitliches AEGIS-Design-System (IMGUI): dunkel, türkiser Accent, militärisch,
    /// lesbar auf 1080p und Handy. Alle Bildschirme (Menü, Studio, Gefechtsstand, Karte,
    /// Kampf, Nordpass) zeichnen über diese Farben, Abstände, Stile und Rect-Helfer.
    /// Regeln: docs/DESIGN_TERMINOLOGIE_DE.md
    /// </summary>
    public static class AegisUiTheme
    {
        // ---- Farb-Tokens ----
        public static readonly Color Ink = new Color(.88f, .96f, .97f);
        public static readonly Color Muted = new Color(.62f, .74f, .78f);
        public static readonly Color Accent = new Color(.18f, .83f, .80f);
        public static readonly Color AccentDark = new Color(.05f, .38f, .42f);
        public static readonly Color Panel = new Color(.035f, .07f, .09f, .92f);
        public static readonly Color PanelLight = new Color(.08f, .14f, .17f, .95f);
        public static readonly Color Warning = new Color(.98f, .62f, .16f);
        public static readonly Color Danger = new Color(.92f, .28f, .24f);
        public static readonly Color Gold = new Color(1f, .80f, .33f);

        // APP-6-Lagefarben: eigene Kräfte blau, Feind rot, neutral grün, unbekannt gelb.
        public static readonly Color Friendly = new Color(.35f, .65f, 1f);
        public static readonly Color Hostile = new Color(.95f, .25f, .22f);
        public static readonly Color Neutral = new Color(.35f, .85f, .45f);
        public static readonly Color Unknown = new Color(.98f, .85f, .25f);

        public static readonly Color[] CharacterAccents =
        {
            new Color(.42f,.78f,.85f), new Color(.85f,.66f,.46f), new Color(.47f,.81f,.75f),
            new Color(.58f,.73f,.51f), new Color(.81f,.55f,.62f), new Color(.40f,.48f,.32f),
            new Color(.33f,.39f,.32f), new Color(.45f,.46f,.35f)
        };

        // ---- Maß-Tokens (Design-Raster) ----
        public const float SpaceXs = 4f;
        public const float SpaceS = 8f;
        public const float SpaceM = 14f;
        public const float SpaceL = 22f;
        public const float HeaderHeight = 34f;
        public const float AccentLine = 3f;

        private static GUIStyle title, heading, body, caption, button, buttonSelected, card;
        private static GUIStyle primaryButton, tabButton, tabSelected, chip, chipValue;
        private static Texture2D hoverTex, chipTex;
        private static int builtHeight;
        private static GUIStyle textField, tableHeader, tableRow, rectLabel;
        private static Texture2D panelTex, panelLightTex, accentTex, accentDarkTex;
        private static float scale = 1f;
        private static Font uiFont, titleFont;
        private static bool fontsTried;

        // OFL-Schriften aus Resources/AEGIS_Fonts (Rajdhani/Orbitron), Fallback Standardschrift.
        private static void EnsureFonts()
        {
            if (fontsTried) return;
            fontsTried = true;
            uiFont = Resources.Load<Font>("AEGIS_Fonts/Rajdhani-SemiBold");
            titleFont = Resources.Load<Font>("AEGIS_Fonts/Orbitron-Bold") ?? uiFont;
        }

        public static float Scale { get { Ensure(); return scale; } }

        private static Texture2D Tex(Color c)
        {
            var t = new Texture2D(1, 1) { hideFlags = HideFlags.HideAndDontSave };
            t.SetPixel(0, 0, c); t.Apply();
            return t;
        }

        public static void Ensure()
        {
            // Bei Auflösungswechsel (1080p/QHD/Handy) Stile neu skalieren.
            if (title != null && Mathf.Abs(Screen.height - builtHeight) < 40) return;
            builtHeight = Screen.height;
            EnsureFonts();
            panelTex = Tex(Panel); panelLightTex = Tex(PanelLight);
            accentTex = Tex(Accent); accentDarkTex = Tex(AccentDark);
            hoverTex = Tex(new Color(.13f, .24f, .28f, .98f));
            chipTex = Tex(new Color(.06f, .11f, .14f, .95f));
            float s = scale = Mathf.Clamp(Screen.height / 900f, .8f, 1.5f);
            title = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(40 * s), fontStyle = FontStyle.Bold, font = titleFont };
            title.normal.textColor = Ink;
            heading = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(19 * s), fontStyle = FontStyle.Bold, font = uiFont };
            heading.normal.textColor = Accent;
            body = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(17 * s), wordWrap = true, font = uiFont };
            body.normal.textColor = Ink;
            caption = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(15 * s), wordWrap = true, font = uiFont };
            caption.normal.textColor = Muted;
            button = new GUIStyle(GUI.skin.button)
            {
                fontSize = Mathf.RoundToInt(16 * s), fontStyle = FontStyle.Bold, wordWrap = true, font = uiFont,
                fixedHeight = 46 * s, padding = new RectOffset(14, 14, 8, 8),
                normal = { background = panelLightTex, textColor = Ink },
                hover = { background = hoverTex, textColor = Color.white },
                active = { background = accentTex, textColor = new Color(.02f, .08f, .09f) },
                focused = { background = accentDarkTex, textColor = Color.white }
            };
            buttonSelected = new GUIStyle(button)
            {
                normal = { background = accentDarkTex, textColor = Color.white },
                hover = { background = accentDarkTex, textColor = Color.white }
            };
            // Primäraktion: einzige voll türkise Fläche im Menü.
            primaryButton = new GUIStyle(button)
            {
                fontSize = Mathf.RoundToInt(19 * s), fixedHeight = 58 * s,
                normal = { background = accentTex, textColor = new Color(.02f, .08f, .09f) },
                hover = { background = Tex(new Color(.35f, .95f, .92f)), textColor = new Color(.02f, .08f, .09f) },
                active = { background = accentDarkTex, textColor = Color.white }
            };
            tabButton = new GUIStyle(button)
            {
                fontSize = Mathf.RoundToInt(15 * s), fixedHeight = 44 * s,
                padding = new RectOffset(6, 6, 6, 6),
                normal = { background = chipTex, textColor = Muted }
            };
            tabSelected = new GUIStyle(tabButton)
            {
                normal = { background = accentDarkTex, textColor = Color.white },
                hover = { background = accentDarkTex, textColor = Color.white }
            };
            chip = new GUIStyle(GUI.skin.box)
            {
                fontSize = Mathf.RoundToInt(14 * s), fontStyle = FontStyle.Bold,
                padding = new RectOffset(10, 10, 6, 6), alignment = TextAnchor.MiddleCenter,
                normal = { background = chipTex, textColor = Ink }
            };
            chipValue = new GUIStyle(chip) { normal = { background = chipTex, textColor = Accent } };
            card = new GUIStyle(GUI.skin.box)
            {
                padding = new RectOffset(10, 10, 8, 8),
                normal = { background = panelTex, textColor = Ink }
            };
            textField = new GUIStyle(GUI.skin.textField)
            {
                fontSize = Mathf.RoundToInt(16 * s),
                fixedHeight = 42 * s, padding = new RectOffset(10, 10, 6, 6),
                normal = { background = panelLightTex, textColor = Ink },
                focused = { background = panelLightTex, textColor = Color.white }
            };
            tableHeader = new GUIStyle(GUI.skin.label)
            {
                fontSize = Mathf.RoundToInt(13 * s), fontStyle = FontStyle.Bold,
                padding = new RectOffset(8, 8, 4, 4)
            };
            tableHeader.normal.textColor = Accent;
            tableRow = new GUIStyle(GUI.skin.label)
            {
                fontSize = Mathf.RoundToInt(14 * s), wordWrap = true,
                padding = new RectOffset(8, 8, 4, 4)
            };
            tableRow.normal.textColor = Ink;
            rectLabel = new GUIStyle(GUI.skin.label)
            {
                padding = new RectOffset(), clipping = TextClipping.Clip, font = uiFont
            };
        }

        public static GUIStyle Title { get { Ensure(); return title; } }
        public static GUIStyle Heading { get { Ensure(); return heading; } }
        public static GUIStyle Body { get { Ensure(); return body; } }
        public static GUIStyle Caption { get { Ensure(); return caption; } }
        public static GUIStyle Card { get { Ensure(); return card; } }
        public static GUIStyle TextField { get { Ensure(); return textField; } }
        public static GUIStyle TableHeader { get { Ensure(); return tableHeader; } }
        public static GUIStyle TableRow { get { Ensure(); return tableRow; } }

        // ---- Layout-Helfer ----
        public static bool Button(string label, bool selected = false, params GUILayoutOption[] options)
        {
            Ensure();
            bool hit = GUILayout.Button(label, selected ? buttonSelected : button, options);
            if (hit) AegisAudio.UiClick();
            return hit;
        }

        /// <summary>Button mit NATO-Begriff + Tooltip aus der Terminologie-Datenbank.</summary>
        public static bool TermButton(string termId, string fallbackLabel, bool selected = false,
            params GUILayoutOption[] options)
        {
            Ensure();
            bool hit = GUILayout.Button(AegisTerminology.Content(termId, fallbackLabel),
                selected ? buttonSelected : button, options);
            if (hit) AegisAudio.UiClick();
            return hit;
        }

        /// <summary>Große Primäraktion (Einsatz starten, Stützpunkt betreten).</summary>
        public static bool PrimaryButton(string label, params GUILayoutOption[] options)
        {
            Ensure();
            bool hit = GUILayout.Button(label, primaryButton, options);
            if (hit) AegisAudio.Play(AegisAudio.Sfx.UiConfirm, .6f);
            return hit;
        }

        public static bool TermPrimaryButton(string termId, string fallbackLabel,
            params GUILayoutOption[] options)
        {
            Ensure();
            return GUILayout.Button(AegisTerminology.Content(termId, fallbackLabel),
                primaryButton, options);
        }

        /// <summary>Tab in der Menü-Leiste: ausgewählt dunkel-türkis, sonst dezent.</summary>
        public static bool TabButton(string label, bool selected)
        {
            Ensure();
            bool hit = GUILayout.Button(label, selected ? tabSelected : tabButton,
                GUILayout.ExpandWidth(true));
            if (hit) AegisAudio.UiClick();
            return hit;
        }

        /// <summary>Status-Chip, z. B. Chip("Tag", "6") oder Chip("Nahrung", "94").</summary>
        public static void Chip(string label, string value)
        {
            Ensure();
            GUILayout.BeginVertical(chip, GUILayout.ExpandWidth(true));
            GUILayout.Label(label.ToUpperInvariant(), caption);
            GUILayout.Label(value, chipValue);
            GUILayout.EndVertical();
        }

        public static void Divider()
        {
            Ensure();
            GUILayout.Space(SpaceS);
            Rect r = GUILayoutUtility.GetRect(10, 1, GUILayout.ExpandWidth(true));
            Fill(r, new Color(Accent.r, Accent.g, Accent.b, .3f));
            GUILayout.Space(SpaceS);
        }

        public static void SectionHeader(string text)
        {
            Ensure();
            GUILayout.Space(SpaceS);
            GUILayout.Label(text, heading);
            Rect r = GUILayoutUtility.GetRect(10, AccentLine, GUILayout.ExpandWidth(true));
            Fill(r, Accent);
            GUILayout.Space(SpaceXs);
        }

        /// <summary>Dunkles Panel mit türkiser Oberkante hinter einer IMGUI-Area zeichnen.</summary>
        public static void PanelBackground(Rect r)
        {
            Ensure();
            Fill(r, Panel);
            Fill(new Rect(r.x, r.y, r.width, AccentLine), Accent);
            Fill(new Rect(r.x, r.y, 2, r.height), new Color(Accent.r, Accent.g, Accent.b, .5f));
            Fill(new Rect(r.xMax - 1, r.y, 1, r.height), new Color(Accent.r, Accent.g, Accent.b, .25f));
            Fill(new Rect(r.x, r.y + r.height - 1, r.width, 1),
                new Color(Accent.r, Accent.g, Accent.b, .35f));
        }

        public static void Bar(float fraction, Color color, float height = 8)
        {
            Ensure();
            Rect r = GUILayoutUtility.GetRect(10, height, GUILayout.ExpandWidth(true));
            BarRect(r, fraction, color);
        }

        public static void Notice(string text, bool error = false)
        {
            if (string.IsNullOrEmpty(text)) return;
            Ensure();
            Color prior = GUI.color;
            GUI.color = error ? Danger : Accent;
            GUILayout.Label((error ? "⚠ " : "▸ ") + text, body);
            GUI.color = prior;
        }

        // ---- Rect-Helfer (Studio / Karte / Kampf / Nordpass zeichnen in festen Koordinaten) ----
        public static void Fill(Rect r, Color color)
        {
            Color prior = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = prior;
        }

        /// <summary>Einheitliche Platte: dunkles Panel, Kante in der übergebenen Farbe, Accent-Linie oben.</summary>
        public static void Plate(Rect r, Color edge)
        {
            Ensure();
            Fill(r, Panel);
            Fill(new Rect(r.x, r.y, r.width, AccentLine), edge);
            Fill(new Rect(r.x, r.y + r.height - 1, r.width, 1),
                new Color(edge.r, edge.g, edge.b, .55f));
            Fill(new Rect(r.x, r.y, 1, r.height), new Color(edge.r, edge.g, edge.b, .35f));
            Fill(new Rect(r.xMax - 1, r.y, 1, r.height), new Color(edge.r, edge.g, edge.b, .35f));
        }

        public static void Text(Rect r, string value, int px, Color tint,
            bool center = false, bool bold = true, bool wrap = false)
        {
            Ensure();
            rectLabel.fontSize = px;
            rectLabel.alignment = center ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
            rectLabel.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            rectLabel.wordWrap = wrap;
            rectLabel.normal.textColor = new Color(0, 0, 0, tint.a);
            GUI.Label(new Rect(r.x + 1, r.y + 1, r.width, r.height), value, rectLabel);
            rectLabel.normal.textColor = tint;
            GUI.Label(r, value, rectLabel);
            rectLabel.wordWrap = false;
        }

        /// <summary>Rect-Button im AEGIS-Design, gibt true bei Klick.</summary>
        public static bool Key(Rect r, string value, Color edge, bool selected = false, int px = 15)
        {
            Ensure();
            Plate(r, selected ? Accent : edge);
            bool over = r.Contains(Event.current.mousePosition);
            if (selected) Fill(new Rect(r.x + 3, r.y + AccentLine, r.width - 6, r.height - AccentLine - 3), Accent);
            else if (over) Fill(new Rect(r.x + 3, r.y + AccentLine, r.width - 6, r.height - AccentLine - 3),
                new Color(AccentDark.r, AccentDark.g, AccentDark.b, .65f));
            Text(r, value, px, selected ? new Color(.02f, .08f, .09f) : Ink, center: true);
            bool hit = GUI.Button(r, GUIContent.none, GUIStyle.none);
            if (hit) AegisAudio.UiClick();
            return hit;
        }

        public static void BarRect(Rect r, float fraction, Color color)
        {
            Fill(r, new Color(1, 1, 1, .14f));
            float w = (r.width - 2) * Mathf.Clamp01(fraction);
            Fill(new Rect(r.x + 1, r.y + 1, w, r.height - 2), color);
            Fill(new Rect(r.x + 1, r.y + 2, w, Mathf.Min(2, r.height * .25f)),
                new Color(1, 1, 1, .43f));
        }
    }

    /// <summary>
    /// HUD-Rahmen oben, hängt sich automatisch ein, ersetzt keine bestehende UI.
    /// F1 blendet ein/aus, F2 oder Button „Begriffe“ öffnet das NATO-Glossar.
    /// </summary>
    public sealed class AegisUiOverlay : MonoBehaviour
    {
        private bool visible = true;
        private bool glossary;
        private float fps;
        private string query = "";
        private string category = "";
        private Vector2 scroll;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (FindFirstObjectByType<AegisUiOverlay>() != null) return;
            var go = new GameObject("AEGIS UI Overlay");
            DontDestroyOnLoad(go);
            go.AddComponent<AegisUiOverlay>();
            go.AddComponent<AegisWorldSpawner>();
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.F1)) visible = !visible;
            if (Input.GetKeyDown(KeyCode.F2)) { glossary = !glossary; visible = true; }
            fps = Mathf.Lerp(fps, 1f / Mathf.Max(Time.unscaledDeltaTime, .0001f), .05f);
        }

        private void OnGUI()
        {
            if (!visible) return;
            AegisUiTheme.Ensure();
            var top = new Rect(0, 0, Screen.width, AegisUiTheme.HeaderHeight);
            AegisUiTheme.PanelBackground(top);
            GUI.Label(new Rect(14, 5, 420, 24),
                "PROJECT AEGIS BETA 1.1  ·  " + AegisTerminology.De("gefechtsstand", "Gefechtsstand").ToUpperInvariant() + " NORD",
                AegisUiTheme.Heading);
            string right = $"{Mathf.RoundToInt(fps)} FPS   ·   F1 UI";
            GUI.Label(new Rect(Screen.width - 340, 7, 190, 22), right, AegisUiTheme.Caption);
            if (AegisUiTheme.Key(new Rect(Screen.width - 140, 4, 126, 26),
                    glossary ? "Begriffe ✕" : "Begriffe [F2]", AegisUiTheme.Accent, glossary, 13))
                glossary = !glossary;
            if (glossary) DrawGlossary();
            if (!string.IsNullOrEmpty(GUI.tooltip))
            {
                var tip = new Rect(14, Screen.height - 74, Mathf.Min(520, Screen.width - 28), 60);
                AegisUiTheme.PanelBackground(tip);
                GUI.Label(new Rect(tip.x + 10, tip.y + 6, tip.width - 20, tip.height - 12),
                    GUI.tooltip, AegisUiTheme.Caption);
            }
        }

        private void DrawGlossary()
        {
            float w = Mathf.Min(760, Screen.width - 28);
            float h = Mathf.Min(560, Screen.height - 70);
            var area = new Rect((Screen.width - w) / 2f, 46, w, h);
            AegisUiTheme.PanelBackground(area);
            GUILayout.BeginArea(new Rect(area.x + 14, area.y + 10, w - 28, h - 20));
            GUILayout.Label("NATO-Begriffe", AegisUiTheme.Title);
            GUILayout.Label(AegisTerminology.Loaded
                ? AegisTerminology.Entries.Count + " Einträge · Deutsch / Englisch · Suche und Kategorie filtern"
                : "Datenbank nicht gefunden: Resources/AEGIS_Data/nato_terminology.json",
                AegisUiTheme.Caption);
            query = GUILayout.TextField(query, AegisUiTheme.TextField);
            GUILayout.BeginHorizontal();
            if (AegisUiTheme.Button("Alle", category == "")) category = "";
            int col = 1;
            foreach (var cat in AegisTerminology.Categories)
            {
                if (col >= 4) { GUILayout.EndHorizontal(); GUILayout.BeginHorizontal(); col = 0; }
                if (AegisUiTheme.Button(cat, category == cat)) category = cat;
                col++;
            }
            GUILayout.EndHorizontal();
            List<AegisTerminology.Entry> hits = AegisTerminology.Search(query, category);
            GUILayout.Label(hits.Count + " Treffer", AegisUiTheme.Caption);
            scroll = GUILayout.BeginScrollView(scroll);
            foreach (var e in hits)
            {
                GUILayout.BeginVertical(AegisUiTheme.Card);
                GUILayout.Label(e.de + (string.IsNullOrEmpty(e.abkuerzung) ? "" : "  (" + e.abkuerzung + ")") +
                                "  ·  " + e.en, AegisUiTheme.Heading);
                GUILayout.Label(e.kategorie + " — " + e.definition_de, AegisUiTheme.Body);
                if (!string.IsNullOrEmpty(e.verwendung))
                    GUILayout.Label("Im Spiel: " + e.verwendung, AegisUiTheme.Caption);
                GUILayout.EndVertical();
            }
            GUILayout.EndScrollView();
            if (AegisUiTheme.Button("Schließen [F2]")) glossary = false;
            GUILayout.EndArea();
        }
    }
}
