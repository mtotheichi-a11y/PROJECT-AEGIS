using System;
using System.Collections.Generic;
using UnityEngine;

namespace AegisWorld
{
    /// <summary>
    /// NATO-Terminologie-Datenbank im Hintergrund.
    /// Quelle: Assets/Resources/AEGIS_Data/nato_terminology.json (offline, JsonUtility).
    /// Einträge pflegen: JSON erweitern, id eindeutig halten, keine erfundenen STANAG-Nummern.
    /// </summary>
    public static class AegisTerminology
    {
        [Serializable]
        public sealed class Entry
        {
            public string id = "";
            public string de = "";
            public string en = "";
            public string abkuerzung = "";
            public string kategorie = "";
            public string definition_de = "";
            public string verwendung = "";

            public string Tooltip =>
                de + (string.IsNullOrEmpty(abkuerzung) ? "" : " (" + abkuerzung + ")") +
                " — " + en + "\n" + definition_de;
        }

        [Serializable]
        private sealed class Database
        {
            public int version = 0;
            public string stand = "";
            public string quelle = "";
            public Entry[] eintraege = Array.Empty<Entry>();
        }

        private static Entry[] entries;
        private static readonly Dictionary<string, Entry> byId = new Dictionary<string, Entry>();
        private static string[] categories;

        public static IReadOnlyList<Entry> Entries { get { EnsureLoaded(); return entries; } }
        public static IReadOnlyList<string> Categories { get { EnsureLoaded(); return categories; } }
        public static bool Loaded => entries != null && entries.Length > 0;

        public static void EnsureLoaded()
        {
            if (entries != null) return;
            entries = Array.Empty<Entry>();
            categories = Array.Empty<string>();
            try
            {
                var asset = Resources.Load<TextAsset>("AEGIS_Data/nato_terminology");
                if (asset == null)
                {
                    Debug.LogWarning("[AEGIS] NATO-Terminologie nicht gefunden: Resources/AEGIS_Data/nato_terminology.json");
                    return;
                }
                var db = JsonUtility.FromJson<Database>(asset.text);
                if (db?.eintraege == null) return;
                entries = db.eintraege;
                var cats = new List<string>();
                foreach (var e in entries)
                {
                    if (e == null || string.IsNullOrEmpty(e.id)) continue;
                    byId[e.id] = e;
                    if (!string.IsNullOrEmpty(e.kategorie) && !cats.Contains(e.kategorie))
                        cats.Add(e.kategorie);
                }
                categories = cats.ToArray();
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[AEGIS] NATO-Terminologie konnte nicht geladen werden: " + ex.Message);
            }
        }

        public static Entry ById(string id)
        {
            EnsureLoaded();
            return id != null && byId.TryGetValue(id, out var e) ? e : null;
        }

        /// <summary>Deutsche Bezeichnung zu einer id, sonst der übergebene Ersatztext.</summary>
        public static string De(string id, string fallback = "")
        {
            var e = ById(id);
            return e != null && !string.IsNullOrEmpty(e.de) ? e.de : fallback;
        }

        /// <summary>Tooltip-Text zu einer id (für GUIContent), sonst leer.</summary>
        public static string Tooltip(string id)
        {
            var e = ById(id);
            return e != null ? e.Tooltip : "";
        }

        /// <summary>GUIContent mit Begriff + Tooltip aus der Datenbank.</summary>
        public static GUIContent Content(string id, string fallbackLabel)
        {
            var e = ById(id);
            return e == null
                ? new GUIContent(fallbackLabel)
                : new GUIContent(e.de, e.Tooltip);
        }

        /// <summary>Suche über de/en/abkuerzung/definition, optional auf eine Kategorie begrenzt.</summary>
        public static List<Entry> Search(string query, string category = null)
        {
            EnsureLoaded();
            var result = new List<Entry>();
            string q = (query ?? "").Trim().ToLowerInvariant();
            foreach (var e in entries)
            {
                if (e == null) continue;
                if (!string.IsNullOrEmpty(category) &&
                    !string.Equals(e.kategorie, category, StringComparison.OrdinalIgnoreCase))
                    continue;
                if (q.Length == 0 ||
                    Contains(e.de, q) || Contains(e.en, q) ||
                    Contains(e.abkuerzung, q) || Contains(e.definition_de, q) ||
                    Contains(e.id, q))
                    result.Add(e);
            }
            return result;
        }

        private static bool Contains(string text, string queryLower) =>
            !string.IsNullOrEmpty(text) &&
            text.ToLowerInvariant().Contains(queryLower);
    }
}
