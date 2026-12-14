using UnityEngine;

namespace AegisWorld
{
    /// <summary>Einheitliches AEGIS-IMGUI-Design: dunkel, türkiser Accent, militärisch, lesbar auf 1080p und Handy.</summary>
    public static class AegisUiTheme
    {
        public static readonly Color Ink = new Color(.88f, .96f, .97f);
        public static readonly Color Muted = new Color(.62f, .74f, .78f);
        public static readonly Color Accent = new Color(.18f, .83f, .80f);
        public static readonly Color AccentDark = new Color(.05f, .38f, .42f);
        public static readonly Color Panel = new Color(.035f, .07f, .09f, .92f);
        public static readonly Color PanelLight = new Color(.08f, .14f, .17f, .95f);
        public static readonly Color Warning = new Color(.98f, .62f, .16f);
        public static readonly Color Danger = new Color(.92f, .28f, .24f);

        public static readonly Color[] CharacterAccents =
        {
            new Color(.42f,.78f,.85f), new Color(.85f,.66f,.46f), new Color(.47f,.81f,.75f),
            new Color(.58f,.73f,.51f), new Color(.81f,.55f,.62f), new Color(.40f,.48f,.32f),
            new Color(.33f,.39f,.32f), new Color(.45f,.46f,.35f)
        };

        private static GUIStyle title, heading, body, caption, button, buttonSelected, card;
        private static Texture2D panelTex, panelLightTex, accentTex;

        private static Texture2D Tex(Color c)
        {
            var t = new Texture2D(1, 1) { hideFlags = HideFlags.HideAndDontSave };
            t.SetPixel(0, 0, c); t.Apply();
            return t;
        }

        public static void Ensure()
        {
            if (title != null) return;
            panelTex = Tex(Panel); panelLightTex = Tex(PanelLight); accentTex = Tex(AccentDark);
            float s = Mathf.Clamp(Screen.height / 900f, .85f, 1.35f);
            title = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(36 * s), fontStyle = FontStyle.Bold };
            title.normal.textColor = Ink;
            heading = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(17 * s), fontStyle = FontStyle.Bold };
            heading.normal.textColor = Accent;
            body = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(15 * s), wordWrap = true };
            body.normal.textColor = Ink;
            caption = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(13 * s), wordWrap = true };
            caption.normal.textColor = Muted;
            button = new GUIStyle(GUI.skin.button)
            {
                fontSize = Mathf.RoundToInt(14 * s), fontStyle = FontStyle.Bold, wordWrap = true,
                fixedHeight = 38 * s, padding = new RectOffset(12, 12, 6, 6),
                normal = { background = panelLightTex, textColor = Ink },
                hover = { background = accentTex, textColor = Color.white },
                active = { background = Tex(Accent), textColor = new Color(.02f, .08f, .09f) },
                focused = { background = accentTex, textColor = Color.white }
            };
            buttonSelected = new GUIStyle(button)
            {
                normal = { background = Tex(Accent), textColor = new Color(.02f, .08f, .09f) },
                hover = { background = Tex(Accent), textColor = new Color(.02f, .08f, .09f) }
            };
            card = new GUIStyle(GUI.skin.box)
            {
                padding = new RectOffset(10, 10, 8, 8),
                normal = { background = panelTex, textColor = Ink }
            };
        }

        public static GUIStyle Title { get { Ensure(); return title; } }
        public static GUIStyle Heading { get { Ensure(); return heading; } }
        public static GUIStyle Body { get { Ensure(); return body; } }
        public static GUIStyle Caption { get { Ensure(); return caption; } }
        public static GUIStyle Card { get { Ensure(); return card; } }

        public static bool Button(string label, bool selected = false, params GUILayoutOption[] options)
        {
            Ensure();
            return GUILayout.Button(label, selected ? buttonSelected : button, options);
        }

        /// <summary>Dunkles Panel mit türkiser Oberkante hinter einer IMGUI-Area zeichnen.</summary>
        public static void PanelBackground(Rect r)
        {
            Ensure();
            Color prior = GUI.color;
            GUI.color = Panel; GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = Accent; GUI.DrawTexture(new Rect(r.x, r.y, r.width, 3), Texture2D.whiteTexture);
            GUI.color = new Color(Accent.r, Accent.g, Accent.b, .35f);
            GUI.DrawTexture(new Rect(r.x, r.y + r.height - 1, r.width, 1), Texture2D.whiteTexture);
            GUI.color = prior;
        }

        public static void Bar(float fraction, Color color, float height = 8)
        {
            Ensure();
            Rect r = GUILayoutUtility.GetRect(10, height, GUILayout.ExpandWidth(true));
            Color prior = GUI.color;
            GUI.color = new Color(1, 1, 1, .14f); GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = color;
            GUI.DrawTexture(new Rect(r.x, r.y, r.width * Mathf.Clamp01(fraction), r.height), Texture2D.whiteTexture);
            GUI.color = prior;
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
    }

    /// <summary>HUD-Rahmen oben/unten, hängt sich automatisch ein, ersetzt keine bestehende UI. F1 blendet ein/aus.</summary>
    public sealed class AegisUiOverlay : MonoBehaviour
    {
        private bool visible = true;
        private float fps;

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
            fps = Mathf.Lerp(fps, 1f / Mathf.Max(Time.unscaledDeltaTime, .0001f), .05f);
        }

        private void OnGUI()
        {
            if (!visible) return;
            AegisUiTheme.Ensure();
            var top = new Rect(0, 0, Screen.width, 34);
            AegisUiTheme.PanelBackground(top);
            GUI.Label(new Rect(14, 5, 420, 24), "PROJECT AEGIS  ·  STÜTZPUNKT NORD", AegisUiTheme.Heading);
            string right = $"{Mathf.RoundToInt(fps)} FPS   ·   F1 UI";
            GUI.Label(new Rect(Screen.width - 220, 7, 206, 22), right, AegisUiTheme.Caption);
        }
    }
}
