using System;
using UnityEngine;

namespace DeadWorld
{
    [Serializable]
    internal sealed partial class Campaign
    {
        public static readonly string[] Team = { "Viki", "Sophia", "Mara", "Jonas", "Alex", "Lena", "Erik", "Tom" };
        public static readonly string[] Roles = { "Sturm", "Sanität", "Aufklärung", "Technik", "Verteidigung", "Sturm", "Spezialkräfte", "Schutzschild" };
        public static readonly string[] Stations = { "Werkstatt", "Sanitätsstation", "Wachposten" };
        public static readonly string[] Places = { "Innenstadt", "Krankenhaus", "Werkstatt", "Wald", "Supermarkt", "Bahnhof" };
        public static readonly string[] Weather = { "Klar", "Regen", "Nebel" };
        private static readonly Vector3Int[] Supplies = {
            new(12,10,0), new(3,5,12), new(4,24,0), new(22,3,1), new(30,4,0), new(8,18,3)
        };
        private static readonly Vector3Int[] Cache = { new(4,2,0), new(2,1,1), new(3,0,1) };
        private static readonly int[] Specialists = { 3, 1, 4 };
        private static readonly int[] JobBase = { 8, 3, 9 };
        public int mission = 1, food = 80, metal = 100, med = 25, xp, day, weather, active;
        public int housing = 1, lastVisit = -1, lastPickup = -1;
        public bool automatic, lowQuality;
        public int[] levels = { 1, 1, 1 };
        public int[] gear = new int[Team.Length], trust = new int[Team.Length], mood = { 80, 80, 80, 80, 80, 80, 80, 80 };
        public int[] visits = { -10, -10, -10, -10, -10, -10 };
        public int[] member = { -1, -1, -1 }, due = { -1, -1, -1 }, yield = new int[3];
        public int[] talked = { -1, -1, -1, -1, -1, -1, -1, -1 }, choice = { -1, -1, -1, -1, -1, -1, -1, -1 };
        public bool[] squad = { true, true, true, true, true, false, false, false };
        public int[] looks = DefaultLooks(), accents = new int[Team.Length], builds = new int[Team.Length];
        public int[] muscle = MuscleDefaults();
        public static int[] MuscleDefaults() => new[] { 84, 55, 66, 0, 0, 92, 0, 0 };
        public static int[] DefaultLooks() => new int[Team.Length];
        // A shared equipment pool, distinct from each operator's saved level.
        public int hardwareSchema=1, obtained=1, worn=1;
        public bool Owns(int slot) => (obtained & (1<<slot))!=0;
        public bool Wears(int slot) => (worn & (1<<slot))!=0;
        public int ExtraHP => Wears(1)?30:Wears(0)?10:0;
        public int ExtraReserve => Wears(2)?30:0;
        public string ToggleEquipment(int slot)
        {
            if(slot<0||slot>=4||!Owns(slot))return "Noch nicht im Inventar.";
            bool remove=Wears(slot);
            if(slot<2)worn&=~3;
            if(remove)worn&=~(1<<slot);else worn|=1<<slot;
            return remove?"Ausrüstung abgelegt.":"Ausrüstung angelegt.";
        }
        public static bool HasNight(int index) => index == 0 || index == 1 || index == 2 || index == 5;
        // New team members share the existing class behaviours.
        public int RoleIndex => active == 5 ? 0 : active == 6 ? 2 : active == 7 ? 4 : active;

        public string StartMission()
        {
            if (mission > 100) return "Die Kampagne ist abgeschlossen.";
            if (food < 5) return "Für den Einsatz fehlen 5 Nahrung.";
            food -= 5;
            NextDay();
            return null;
        }

        public void Win()
        {
            metal += 22 + mission * 4;
            food += 8;
            med += 3;
            xp += partner==6 ? 45 : 35;
            obtained |= 1 << (mission==1?3:mission==2?2:1);
            for (int i = 0; i < Team.Length; i++)
            {
                if (!squad[i]) continue;
                trust[i]++;
                mood[i] = Mathf.Max(0, mood[i] - 8);
            }
            mission = Mathf.Min(101, mission + 1);
        }

        public string Explore(int index)
        {
            if (index<0 || index>=Places.Length || food < 5 || visits[index] == day) return "Heute ist diese Erkundung nicht möglich.";
            Receive(Supplies[index] - new Vector3Int(5, 0, 0));
            NextDay();
            visits[index] = day;
            weather = (day + index) % Weather.Length;
            return Places[index] + " erkundet. Vorräte geborgen.";
        }

        public string UpgradeStation(int station) => station<0||station>=levels.Length ? "Station unbekannt." : Upgrade(levels, station, levels[station] * 25, 10);
        public string UpgradeGear() => Upgrade(gear, active, 35 + gear[active] * 25, 8);

        private string Upgrade(int[] track, int index, int cost, int limit)
        {
            if (track[index] >= limit || metal < cost) return "Ausbau derzeit nicht verfügbar.";
            metal -= cost;
            track[index]++;
            return "Ausbau abgeschlossen.";
        }

        public string Assign(int station, int candidate)
        {
            if (member[station] >= 0 || Array.IndexOf(member, candidate) >= 0) return "Station oder Figur bereits belegt.";
            if (food < 3) return "Für die Schicht fehlen 3 Nahrung.";
            food -= 3;
            member[station] = candidate;
            due[station] = day + 1;
            yield[station] = JobBase[station] + levels[station] * 2 + (candidate == Specialists[station] ? 3 : 0);
            return $"{Team[candidate]} übernimmt. Fertig an Tag {due[station]}.";
        }

        public string Collect(int station)
        {
            if (member[station] < 0 || day < due[station]) return "Der Auftrag ist noch nicht fertig.";
            int amount = yield[station];
            if (station == 0) metal += amount;
            if (station == 1) med += amount;
            if (station == 2) food += amount;
            trust[member[station]]++;
            member[station] = due[station] = -1;
            yield[station] = 0;
            return $"{amount} Einheiten abgeholt.";
        }

        public string Discuss(int response)
        {
            if (talked[active] == day) return "Ihr habt heute schon gesprochen.";
            talked[active] = day;
            choice[active] = response;
            trust[active] += response == 0 ? 2 : 1;
            Recover(active, response == 0 ? 6 : 14);
            return $"{Team[active]}: Danke, dass du dir Zeit nimmst.";
        }

        public string Rest()
        {
            if (food < 8) return "Zu wenig Nahrung.";
            food -= 8;
            NextDay();
            for (int i = 0; i < mood.Length; i++) Recover(i, 30);
            return "Die Gruppe hat sich erholt.";
        }

        public string Visit(bool tea)
        {
            if (lastVisit == day) return "Du hast Viki heute schon besucht.";
            if (tea && food < 2) return "Für den Tee fehlen 2 Nahrung.";
            if (tea) food -= 2;
            lastVisit = day;
            trust[0] += tea ? 3 : 1;
            Recover(0, 7 + housing * 3 + (tea ? 5 : 0));
            return tea ? "Viki: Ich habe zwei Tassen. Wie war es draußen?" : "Viki: Setz dich. Hier hört man die Generatoren kaum.";
        }

        public string UpgradeHousing()
        {
            if (housing >= 3 || metal < housing * 25) return "Ausbau derzeit nicht verfügbar.";
            metal -= housing * 25;
            return $"Vikis Quartier ist jetzt auf Stufe {++housing}.";
        }

        public string CollectCache()
        {
            if (lastPickup == day) return "Die Vorräte für heute wurden abgeholt.";
            lastPickup = day;
            Vector3Int stock = Cache[day % Cache.Length];
            Receive(stock);
            return $"Vorräte abgeholt · {stock.x} Nahrung · {stock.y} Metall · {stock.z} Medizin";
        }

        public string Trade()
        {
            if (metal < 10) return "Zu wenig Metall.";
            metal -= 10;
            food += 20;
            return "20 Nahrung eingetauscht.";
        }

        public string Bandage()
        {
            if (med < 2) return "Zu wenig Medizin.";
            med -= 2;
            trust[active]++;
            return $"Verband für {Team[active]} eingesetzt.";
        }

        private void Recover(int index, int amount) => mood[index] = Mathf.Min(100, mood[index] + amount);

        private void Receive(Vector3Int reward)
        {
            food += reward.x;
            metal += reward.y;
            med += reward.z;
        }

        private static void Expand<T>(ref T[] values, T initial)
        {
            if (values?.Length != 5) return;
            Array.Resize(ref values, Team.Length);
            for (int i = 5; i < Team.Length; ++i) values[i] = initial;
        }

        public void Validate()
        {
            ValidatePost();
            if(hardwareSchema==0) hardwareSchema=obtained=worn=1;
            if(hardwareSchema!=1 || obtained<1 || obtained>15 || worn<0 || (worn&~obtained)!=0 || (worn&3)==3)
                throw new FormatException("Ungültige Ausrüstung.");
            // Append new slots without renumbering jobs or altering existing values.
            bool legacy = squad?.Length == 5;
            if (legacy && (active > 4 || (member != null && Array.Exists(member, i => i > 4))))
                throw new FormatException("Ungültige Teamnummer im alten Spielstand.");
            Expand(ref gear, 0); Expand(ref trust, 0); Expand(ref mood, 80);
            Expand(ref talked, -1); Expand(ref choice, -1); Expand(ref squad, false);
            if (looks == null || looks.Length == 0) looks = DefaultLooks();
            if (accents == null || accents.Length == 0) accents = new int[Team.Length];
            if (builds == null || builds.Length == 0) builds = new int[Team.Length];
            if (muscle == null || muscle.Length == 0) muscle = MuscleDefaults();
            Check(muscle, Team.Length, 0, 100);
            Check(looks, Team.Length, 0, 3); Check(accents, Team.Length, 0, 4);
            Check(builds, Team.Length, -8, 12);
            for (int i = 0; i < Team.Length; i++)
                if ((looks[i] == 1 && !HasNight(i)) || (looks[i] == 2 && i >= 5)) looks[i] = 0;
            if (mission < 1 || mission > 101 || food < 0 || metal < 0 || med < 0 || xp < 0 || day < 0 || day > 1000000 ||
                active < 0 || active >= Team.Length || weather < 0 || weather >= 3 || housing < 1 || housing > 3 ||
                squad?.Length != Team.Length)
                throw new FormatException("Ungültige Kampagnendaten.");
            Check(levels, 3, 1, 10);
            Check(gear, Team.Length, 0, 8);
            Check(trust, Team.Length, 0, int.MaxValue);
            Check(mood, Team.Length, 0, 100);
            Check(visits, 6, -10, day);
            Check(member, 3, -1, Team.Length-1);
            Check(due, 3, -1, day + 1);
            Check(yield, 3, 0, 100);
            Check(talked, Team.Length, -1, day);
            Check(choice, Team.Length, -1, 1);
            Check(new[] { lastVisit, lastPickup }, 2, -1, day);
            for (int i = 0; i < member.Length; i++)
            {
                if (due[i] >= 0 && yield[i] > 0) continue;
                member[i] = due[i] = -1;
                yield[i] = 0;
            }
            squad[active] = true;
        }

        private static void Check(int[] values, int count, int low, int high)
        {
            if (values?.Length != count || Array.Exists(values, value => value < low || value > high))
                throw new FormatException("Ungültige Werte im Spielstand.");
        }
    }
}
