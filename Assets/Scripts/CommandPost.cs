using System;
using UnityEngine;

namespace DeadWorld
{
    internal sealed partial class Campaign
    {
        public static readonly string[] Partners={"Deutschland","Frankreich","Schweden","Japan","Kanada","Brasilien"};
        public static readonly string[] Flags={"DE","FR","SE","JP","CA","BR"};
        public static readonly string[] Benefits={"+4 Metall pro Tag","+2 Medizin pro Tag","+15 Leben","+15 % Spezialenergie beim Start","+5 Nahrung pro Tag","10 zusätzliche EP pro Sieg"};
        public static readonly string[] Facilities={"Recyclinghof","Gewächshaus","Lazarett","Garage","Relais","Schutzfeld"};
        public static readonly string[] Effects={"+6 Metall pro Tag","+8 Nahrung pro Tag","+2 Medizin pro Tag","+5 % Beschleunigung","+8 % Startenergie","+8 Leben"};
        public static readonly int[] Price={20,18,24,24,28,30};
        // Zero always means "empty" so pre-8.9.6 saves and newly deserialized arrays agree.
        public bool mute;
        public int postSchema=1, command=1, partner, treatyDay=-1, vibration=1;
        public int[] plots=new int[6], ranks=new int[6];
        public int Rank(int kind)
        {
            int i=Array.IndexOf(plots,kind+1);
            return i<0?0:ranks[i];
        }
        public int BuildLimit=>Math.Min(5,command+1);
        public int CommandCost=>40*command;
        public int ProductionMetal=>6*Rank(0)+(partner==1?4:0);
        public int ProductionFood=>8*Rank(1)+(partner==5?5:0);
        public int ProductionMed=>2*Rank(2)+(partner==2?2:0);
        public int InitialCharge=>Rank(4)*8+(partner==4?15:0);
        public int Fortification=>Rank(5)*8+(partner==3?15:0)+5*(command-1);
        public int Support(int slot)
        {
            if(slot<0)return -1;
            for(int i=0;i<Team.Length;i++) if(i!=active&&squad[i]&&slot--==0)return i;
            return -1;
        }
        public static Vector3Int YieldFor(int i)=>Supplies[i];
        private void NextDay()
        {
            day++;
            metal+=ProductionMetal; food+=ProductionFood; med+=ProductionMed;
        }
        public string Treaty(int id)
        {
            if(id<1||id>Partners.Length||partner==id)return "Keine Änderung.";
            if(treatyDay==day)return "Wechsel erst am nächsten Tag.";
            partner=id;treatyDay=day;
            return Partners[id-1]+" unterstützt den Stützpunkt.";
        }
        public string UpgradePost()
        {
            if(command>=5)return "Zentrale vollständig ausgebaut.";
            if(metal<CommandCost)return "Nicht genug Metall.";
            metal-=CommandCost;
            command++;
            return "Zentrale auf Stufe "+command+" ausgebaut.";
        }
        public string Develop(int plot,int kind)
        {
            if(plot<0||plot>=plots.Length||kind<0||kind>=Facilities.Length)return "Bauplan ungültig.";
            if(plots[plot]!=0&&plots[plot]!=kind+1)return "Bauplatz belegt.";
            if(plots[plot]==0&&Rank(kind)>0)return "Gebäude bereits vorhanden.";
            if(ranks[plot]>=5)return "Höchste Stufe erreicht.";
            if(ranks[plot]>=BuildLimit)return "Zuerst die Zentrale ausbauen.";
            int cost=Price[kind]*(ranks[plot]+1);
            if(metal<cost)return "Nicht genug Metall.";
            metal-=cost;plots[plot]=kind+1;ranks[plot]++;
            return Facilities[kind]+" auf Stufe "+ranks[plot]+".";
        }
        public string MovePlot(int from,int to)
        {
            if(from<0||to<0||from>=6||to>=6||from==to||plots[from]==0)return "Bauplatz unverändert.";
            (plots[from],plots[to])=(plots[to],plots[from]);
            (ranks[from],ranks[to])=(ranks[to],ranks[from]);
            return "Standort geändert. Alle Stufen bleiben erhalten.";
        }
        public int Refund(int i)=>plots[i]==0?0:Price[plots[i]-1]*ranks[i]*(ranks[i]+1)/4;
        public string Dismantle(int i)
        {
            if(i<0||i>=plots.Length||plots[i]==0)return "Bauplatz ist frei.";
            int refund=Refund(i);
            metal+=refund;
            plots[i]=ranks[i]=0;
            return "Rückbau abgeschlossen. "+refund+" Metall geborgen.";
        }
        private void ValidatePost()
        {
            if(postSchema==0)
            {
                postSchema=command=vibration=1;partner=0;treatyDay=-1;plots=new int[6];ranks=new int[6];
            }
            if(postSchema!=1||command<1||command>5||partner<0||partner>Partners.Length||
                treatyDay < -1||treatyDay>day||vibration<0||vibration>2)
                throw new FormatException("Ungültige Stützpunktdaten.");
            Check(plots,6,0,6);Check(ranks,6,0,BuildLimit);
            for(int i=0;i<6;i++)
                if((plots[i]==0)!=(ranks[i]==0)||(plots[i]>0&&Array.IndexOf(plots,plots[i])!=i))
                    throw new FormatException("Ungültiger Bauplatz.");
        }
    }
}
