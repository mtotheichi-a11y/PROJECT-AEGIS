using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEngine;

namespace DeadWorld
{
    internal static class Progress
    {
        public static string Folder => Path.Combine(Application.persistentDataPath, "DEAD-WORLD");
        private static string Current => Path.Combine(Folder, "campaign.json");
        private static string Previous => Path.Combine(Folder, "campaign.previous.json");

        public static Campaign Load(out string notice)
        {
            notice = "";
            foreach (string path in new[] { Current, Previous })
            {
                if (!File.Exists(path)) continue;
                try
                {
                    Campaign campaign = JsonUtility.FromJson<Campaign>(Read(path));
                    if (campaign == null) throw new FormatException("Leere Kampagne.");
                    campaign.Validate();
                    if (path == Previous) notice = "Vorherige Sicherung geladen.";
                    return campaign;
                }
                catch (Exception ex) when (IsReadFailure(ex))
                {
                    notice = "Spielstand konnte nicht gelesen werden: " + ex.Message;
                }
            }
            return new Campaign();
        }

        public static void Save(Campaign campaign)
        {
            campaign.Validate();
            Directory.CreateDirectory(Folder);
            string pending = Current + ".pending";
            File.WriteAllText(pending, JsonUtility.ToJson(campaign, true));
            if (File.Exists(Current))
            {
                string backup = Previous;
                try
                {
                    Campaign existing = JsonUtility.FromJson<Campaign>(Read(Current));
                    if (existing == null) throw new FormatException("Leere Kampagne.");
                    existing.Validate();
                }
                catch (Exception ex) when (IsReadFailure(ex)) { backup = Current + ".corrupt"; }
                File.Replace(pending, Current, backup);
            }
            else File.Move(pending, Current);
        }

        public static Campaign Import(string path)
        {
            string data = Read(path);
            Campaign campaign;
            if (Path.GetExtension(path).Equals(".cfg", StringComparison.OrdinalIgnoreCase))
                campaign=FromGodotConfig(data);
            else if (Regex.IsMatch(data, @"""mission_count""\s*:"))
                campaign=FromAegis(data);
            else if (Regex.IsMatch(data, @"""levels""\s*:") && Regex.IsMatch(data, @"""active""\s*:"))
                campaign=JsonUtility.FromJson<Campaign>(data);
            else campaign=FromBrowser(data);
            if (campaign == null) throw new FormatException("Ungültige Kampagnendaten.");
            campaign.Validate();
            return campaign;
        }

        private static Campaign FromGodotConfig(string text)
        {
            var fields = new Dictionary<string, int>();
            bool inside = false;
            foreach (string raw in text.Split('\n'))
            {
                string line = raw.Trim().TrimStart('\ufeff');
                if (line.StartsWith("[")) inside = line == "[campaign]";
                int equal = line.IndexOf('=');
                if (inside && equal > 0 && int.TryParse(line.Substring(equal + 1), out int value))
                    fields[line.Substring(0, equal).Trim()] = value;
            }
            foreach (string key in new[] { "mission", "food", "metal", "med", "xp" })
                if (!fields.ContainsKey(key)) throw new FormatException("Godot-Feld fehlt: " + key);

            int Get(string key, int fallback) => fields.TryGetValue(key, out int value) ? value : fallback;
            void Fill(string key, int[] array)
            {
                for (int i = 0; i < array.Length; i++) array[i] = Get(key + "_" + i, array[i]);
            }

            var result = new Campaign {
                mission = Get("mission", 1), food = Get("food", 80), metal = Get("metal", 100),
                med = Get("med", 25), xp = Get("xp", 0), day = Get("day", 0),
                active = Get("active", 0), weather = Get("weather", 0),
                automatic = Get("automatic", 0) == 1, lowQuality = Get("quality", 1) == 0,
                housing = Get("housing_level", 1), lastVisit = Get("housing_visit_day", -1),
                lastPickup = Get("supply_pickup_day", -1)
            };
            Fill("base", result.levels); Fill("gear", result.gear); Fill("trust", result.trust);
            Fill("mood", result.mood); Fill("visit", result.visits); Fill("job_member", result.member);
            Fill("job_due", result.due); Fill("job_yield", result.yield);
            Fill("conversation_day", result.talked); Fill("conversation_choice", result.choice);
            for (int i = 0; i < 5; i++) result.squad[i] = Get("squad_" + i, 1) == 1;
            return result;
        }

        #pragma warning disable CS0649 // Filled by the Unity JSON deserializer.
        [Serializable]
        private sealed class AegisSave
        {
            public int mission_count=-1, food=-1, metal=-1, med=-1, xp=-1, day=-1, active_member=-1, weather, housing_level=1;
            public int[] base_levels, gear, trust, mood, squad, member_outfits;
        }
        // Only progress represented in both campaigns can be transferred.
        private static Campaign FromAegis(string text)
        {
            var a=new AegisSave();
            JsonUtility.FromJsonOverwrite(text,a);
            int count=Campaign.Team.Length;
            if (a.mission_count<1 || a.base_levels?.Length!=3 || a.gear?.Length!=count ||
                a.trust?.Length!=count || a.mood?.Length!=count || a.squad==null || a.member_outfits?.Length!=count)
                throw new FormatException("Unvollständiger AEGIS-Spielstand.");
            var result=new Campaign {
                active=a.active_member, day=a.day, mission=Mathf.Min(a.mission_count,101),
                weather=a.weather, food=a.food, metal=a.metal, med=a.med, xp=a.xp,
                levels=a.base_levels, housing=a.housing_level, gear=a.gear, trust=a.trust,
                mood=a.mood, squad=new bool[count]
            };
            foreach(int id in a.squad)
            {
                if(id<0 || id>=count) throw new FormatException("Unbekannte Figur im AEGIS-Team.");
                result.squad[id]=true;
            }
            for(int i=0;i<count;i++)
                result.looks[i]=(Campaign.HasNight(i) && a.member_outfits[i]==4)?1:0;
            return result;
        }

        [Serializable]
        private sealed class Browser
        {
            public int mission = -1, food = -1, metal = -1, med = -1, xp = -1, day, team;
            public string weather;
            public int[] @base, gear, trust, mood, squad;
            public Hub hub;
        }

        [Serializable]
        private sealed class Hub
        {
            public int[] members, due, yields, talk_days, choices, housing, supply_pickup;
        }

        #pragma warning restore CS0649

        private static Campaign FromBrowser(string text)
        {
            var source = new Browser();
            JsonUtility.FromJsonOverwrite(text, source);
            if (source.mission < 1 || source.food < 0 || source.metal < 0 || source.med < 0 || source.xp < 0 ||
                source.@base?.Length != 3 || source.gear?.Length != 5 || source.trust?.Length != 5)
                throw new FormatException("Pflichtfelder im Browser-Spielstand fehlen.");
            var result = new Campaign {
                mission = source.mission, food = source.food, metal = source.metal, med = source.med,
                xp = source.xp, day = source.day, active = source.team,
                weather = Mathf.Max(0, Array.IndexOf(Campaign.Weather, source.weather)),
                levels = new[] { source.@base[1], source.@base[2], source.@base[0] },
                gear = source.gear, trust = source.trust
            };
            Copy(source.mood, result.mood);
            if (source.squad != null)
                for (int i = 0; i < 5; i++) result.squad[i] = Array.IndexOf(source.squad, i) >= 0;
            Match visits = Regex.Match(text, @"""visits""\s*:\s*\{([^{}]*)\}");
            if (visits.Success)
                foreach (Match entry in Regex.Matches(visits.Groups[1].Value, @"""([0-5])""\s*:\s*(-?\d+)"))
                    if (int.TryParse(entry.Groups[2].Value, out int day))
                        result.visits[int.Parse(entry.Groups[1].Value)] = day;
            Hub hub = source.hub;
            if (hub == null) return result;
            Copy(hub.members, result.member); Copy(hub.due, result.due); Copy(hub.yields, result.yield);
            Copy(hub.talk_days, result.talked); Copy(hub.choices, result.choice);
            if (hub.housing?.Length > 0) result.housing = hub.housing[0];
            if (hub.housing?.Length > 1) result.lastVisit = hub.housing[1];
            if (hub.supply_pickup?.Length > 0) result.lastPickup = hub.supply_pickup[0];
            return result;
        }

        private static void Copy(int[] source, int[] target)
        {
            if (source != null) Array.Copy(source, target, Math.Min(source.Length, target.Length));
        }

        private static string Read(string path)
        {
            if (new FileInfo(path).Length > 262144) throw new FormatException("Spielstand ist zu groß.");
            return File.ReadAllText(path);
        }

        public static bool IsReadFailure(Exception ex) =>
            ex is IOException || ex is UnauthorizedAccessException || ex is FormatException || ex is ArgumentException ||
            ex is NotSupportedException;
    }
}
