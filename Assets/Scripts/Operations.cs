using UnityEngine;

namespace DeadWorld
{
    public sealed partial class DeadWorldGame
    {
        private Texture2D city;
        private Headquarters baseView;
        private int movingPlot=-1, district=6, plot=6, proposal;
        private bool nations,confirmRemoval;
        private static readonly Vector2[] Pins={
            new(.492f,.41f),new(.828f,.212f),new(.32f,.78f),new(.219f,.16f),new(.811f,.681f),new(.176f,.462f),new(.565f,.14f)};
        private static readonly string[] Destinations={"Innenstadt","Krankenhaus","Werkstatt","Wald","Supermarkt","Bahnhof","Stützpunkt Nord"};
        private static readonly string[] PlaceText={
            "Am Dom lagern Vorräte und verwertbare Bauteile.",
            "Im Nordflügel der Klinik liegen dringend benötigte Medikamente.",
            "Die alten Montagehallen sind die beste Quelle für Metall.",
            "Der Forstposten verwaltet Lebensmittel für die Bergdörfer.",
            "Im Verteilzentrum am Südring sind noch große Vorräte eingelagert.",
            "Die Güterhallen bieten einen Mix aus Ersatzteilen und Medizin.",
            "Schütze die Zentrale und halte die Zufahrt zum Nordpass frei."};
        private void OpenPost()
        {
            world.Root.gameObject.SetActive(false);
            baseView=new Headquarters(state);
            plot=6;movingPlot=-1;nations=false;confirmRemoval=false;notice="";
        }
        private void ExitPost()
        {
            baseView.Dispose();baseView=null;
            world.Root.gameObject.SetActive(true);
            page=Page.Map;district=6;notice="";
        }
        private void NewDrive()
        {
            world.Root.gameObject.SetActive(false);
            drive=new PassDrive(state.Rank(3));
        }
        private void Header(bool post)
        {
            Plate(new Rect(0,0,1280,62),Steel);
            Text(new Rect(20,5,280,50),"PROJECT  AEGIS",26,Color.white);
            Text(new Rect(289,10,306,39),post?"GEFECHTSSTAND (CP)":"LAGEBILD   /   NORDPASS",16,Blue);
            Text(new Rect(584,10,660,39),$"TAG  {state.day}       NAHRUNG  {state.food}       METALL  {state.metal}       MEDIZIN  {state.med}",16,Soft,true);
        }
        private void Info(string text,float y,float height=52)
        {
            label.wordWrap=true;
            Text(new Rect(934,y,319,height),text,15,Soft,false,false);
            label.wordWrap=false;
        }
        private void DrawMap()
        {
            BeginOverlay();
            if(!city)city=Resources.Load<Texture2D>("Nordpass/Bezirk");
            Fill(new Rect(0,0,1280,720),new Color(.025f,.055f,.1f));
            var area=new Rect(0,62,908,598);
            GUI.DrawTexture(area,city,ScaleMode.StretchToFill);
            Fill(area,new Color(.015f,.046f,.095f,.14f));
            Header(false);
            // Locations are anchored to the corresponding landmarks in the illustration.
            Vector2 Point(int i)=>new(Pins[i].x*area.width,area.y+Pins[i].y*area.height);
            if(district!=6)
            {
                var a=Point(6);var b=Point(district);
                int dots=Mathf.CeilToInt((a-b).magnitude/13);
                for(int j=1;j<dots;j++)
                {
                    var q=Vector2.Lerp(a,b,(j+Mathf.Repeat(Time.unscaledTime,1))/dots);
                    Fill(new Rect(q.x-3,q.y-3,6,6),Panel);
                    Fill(new Rect(q.x-2,q.y-2,4,4),Gold);
                }
            }
            for(int i=0;i<7;i++)
            {
                bool active=district==i;
                var point=Point(i);
                Color ink=active?Gold:i<6&&state.visits[i]==state.day?Steel:Blue;
                float size=active?23+2*Mathf.Sin(3*Time.unscaledTime):17;
                var mx=GUI.matrix;
                GUIUtility.RotateAroundPivot(45,point);
                Fill(new Rect(point.x-size/2,point.y-size/2,size,size),ink);
                Fill(new Rect(point.x-5,point.y-5,10,10),Panel);
                GUI.matrix=mx;
                float w=i==6?176:146;
                var tag=new Rect(point.x-w/2,point.y+19,w,32);
                if(Key(tag,Destinations[i],ink,active)||GUI.Button(new Rect(point.x-19,point.y-19,38,38),GUIContent.none,GUIStyle.none))
                {district=i;notice="";}
            }
            Plate(new Rect(908,62,372,598),Steel);
            bool hq=district==6;
            Text(new Rect(934,78,311,32),$"{Campaign.Weather[state.weather].ToUpperInvariant()}    /    MISSION {Mathf.Min(100,state.mission):00}",15,Gold);
            Text(new Rect(934,110,330,43),Destinations[district],26,Color.white);
            Info(PlaceText[district],157,62);
            if(hq)
            {
                Text(new Rect(934,223,322,35),$"Zentrale  ·  Stufe {state.command}      +{state.Fortification} LP",17,Blue);
                Info(state.partner==0?"Noch keine Partnernation":Campaign.Partners[state.partner-1]+"   /   "+Campaign.Benefits[state.partner-1],261);
            }
            else
            {
                Vector3Int loot=Campaign.YieldFor(district);
                Text(new Rect(934,223,322,28),"BERGUNG   /   1 TAG",14,Blue);
                Info($"+{loot.x} Nahrung     +{loot.y} Metall     +{loot.z} Medizin",255);
            }
            Text(new Rect(934,310,320,26),"TRUPP   /   "+Campaign.Team[state.active].ToUpperInvariant(),14,Soft);
            for(int n=0;n<4;n++)
            {
                int id=n==0?state.active:state.Support(n-1);
                var tile=new Rect(934+n*80,343,72,72);
                if(id>=0)Art(portraits,id,tile,n==0?Gold:Steel);else Plate(tile,Steel);
            }
            bool available=hq?state.mission<=100:state.visits[district]!=state.day;
            string action=!available?(hq?"KAMPAGNE ABGESCHLOSSEN":"HEUTE BEREITS ERKUNDET"):
                state.food<5?"NAHRUNG FEHLT":hq?"EINSATZ STARTEN   /   5 NAHRUNG":"ERKUNDEN   /   5 NAHRUNG";
            GUI.enabled=available&&state.food>=5;
            if(Key(new Rect(930,436,327,51),action,Gold,true))
            {
                if(hq){StartMission();EndOverlay();return;}
                Persist(state.Explore(district));
                world.SetWeather(state.weather,state.lowQuality);
            }
            GUI.enabled=true;
            if(Key(new Rect(930,497,327,43),"GEFECHTSSTAND (CP)  [B]",Blue)){OpenPost();EndOverlay();return;}
            if(Key(new Rect(930,548,327,42),"NORDPASS FAHREN",Blue)){NewDrive();EndOverlay();return;}
            if(Key(new Rect(930,598,159,42),"STUDIO",Soft)){OpenStudio();EndOverlay();return;}
            if(Key(new Rect(1096,598,161,42),"GEGNER  /  3D",Soft)){OpenGallery();EndOverlay();return;}
            Plate(new Rect(0,660,1280,60),Steel);
            for(int i=0;i<Tabs.Length;i++)
                if(Key(new Rect(11+i*110,670,104,39),Tabs[i],Soft,i==1)){page=(Page)i;scroll=Vector2.zero;}
            if(Key(new Rect(677,670,172,39),"AUSRÜSTUNG  [I]",Soft))showGear=true;
            label.wordWrap=true;
            Text(new Rect(865,664,404,51),string.IsNullOrEmpty(notice)?"Wähle ein Ziel auf der Karte.":notice,14,Gold,true);
            label.wordWrap=false;
            EndOverlay();
        }
        private void DrawPost()
        {
            BeginOverlay();
            Header(true);
            Plate(new Rect(908,62,372,598),Steel);
            for(int i=0;i<7;i++)
            {
                Vector2 q=baseView.Label(i);
                bool empty=i<6&&state.plots[i]==0;
                string name=i==6?"Zentrale  "+state.command:empty?"+   Bauplatz "+(i+1):Campaign.Facilities[state.plots[i]-1]+"  "+state.ranks[i];
                if(Key(new Rect(Mathf.Clamp(q.x-91,6,720),Mathf.Clamp(q.y-8,80,610),182,33),name,i==plot?Gold:Soft,i==plot))
                {
                    if(movingPlot>=0&&i!=6)
                    {
                        Persist(state.MovePlot(movingPlot,i));
                        baseView.Refresh(movingPlot);
                        baseView.Refresh(i);
                        movingPlot=-1;plot=i;break;
                    }
                    plot=i;movingPlot=-1;nations=confirmRemoval=false;notice="";
                    if(empty){proposal=0;while(proposal<5&&state.Rank(proposal)>0)proposal++;}
                }
            }
            if(Key(new Rect(927,81,158,43),"BAUPLAN",Blue,!nations)){nations=false;confirmRemoval=false;movingPlot=-1;}
            if(Key(new Rect(1092,81,167,43),"NATIONEN",Blue,nations)){nations=true;confirmRemoval=false;movingPlot=-1;}
            if(movingPlot>=0)
            {
                Info("Wähle ein freies Feld zum Verschieben oder ein bebautes Feld zum Tauschen. Ausbau und Kosten bleiben erhalten.",180,127);
                if(Key(new Rect(928,357,329,46),"ABBRECHEN",Soft))movingPlot=-1;
            }
            else if(nations)
            {
                Text(new Rect(935,142,320,34),"Partnernation",22,Color.white);
                for(int i=0;i<Campaign.Partners.Length;i++)
                {
                    int id=i+1;
                    GUI.enabled=state.treatyDay!=state.day||state.partner==id;
                    if(Key(new Rect(928,187+i*54,329,46),Campaign.Flags[i]+"     "+Campaign.Partners[i]+"   /   "+Campaign.Benefits[i],state.partner==id?Gold:Steel,state.partner==id))
                        Persist(state.Treaty(id));
                }
                GUI.enabled=true;
                Info("Eine Partnerschaft gleichzeitig. Die Auswahl kann einmal pro Spieltag wechseln.",520,72);
            }
            else if(plot==6)
            {
                Text(new Rect(934,147,317,42),"Zentrale   /   Stufe "+state.command,23,Color.white);
                Info("Jede Stufe verstärkt den Trupp um 5 LP und erhöht die mögliche Gebäudestufe bis maximal 5.",195,85);
                Info("Gebäudelimit   "+state.BuildLimit+"      Schutz   +"+state.Fortification+" LP",288);
                GUI.enabled=state.command<5&&state.metal>=state.CommandCost;
                if(Key(new Rect(929,356,328,50),state.command==5?"MAXIMALSTUFE":"AUSBAUEN   /   "+state.CommandCost+" METALL",Gold))
                {Persist(state.UpgradePost());baseView.Refresh(6);}
                GUI.enabled=true;
                Info("Bestehende Stationen, Quartiere und Aufträge findest du unter Basis.",417,72);
                if(Key(new Rect(929,508,328,44),"BASIS VERWALTEN",Soft)){ExitPost();page=Page.Base;EndOverlay();return;}
            }
            else if(state.plots[plot]==0)
            {
                for(int k=0;k<6;k++)
                {
                    bool exists=state.Rank(k)>0;
                    GUI.enabled=!exists;
                    if(Key(new Rect(928,141+k*47,330,40),Campaign.Facilities[k]+(exists?"    /    gebaut":"    /    "+Campaign.Price[k]+" Metall"),Soft,k==proposal))proposal=k;
                }
                GUI.enabled=true;
                Info(Campaign.Effects[proposal]+" je Stufe",434);
                GUI.enabled=state.Rank(proposal)==0&&state.metal>=Campaign.Price[proposal];
                if(Key(new Rect(928,500,329,48),"AUF FELD "+(plot+1)+" BAUEN",Gold,true)){Persist(state.Develop(plot,proposal));baseView.Refresh(plot);}
                GUI.enabled=true;
            }
            else
            {
                int k=state.plots[plot]-1,lv=state.ranks[plot],cost=(lv+1)*Campaign.Price[k];
                Text(new Rect(934,149,326,42),Campaign.Facilities[k],24,Color.white);
                Info("Stufe "+lv+" von 5     /     "+Campaign.Effects[k]+" je Stufe",200,80);
                GUI.enabled=state.metal>=cost&&lv<state.BuildLimit;
                if(Key(new Rect(928,293,329,51),lv==5?"MAXIMALSTUFE":lv>=state.BuildLimit?"ZUERST ZENTRALE AUSBAUEN":"AUSBAUEN   /   "+cost+" METALL",Gold))
                {Persist(state.Develop(plot,k));baseView.Refresh(plot);confirmRemoval=false;}
                GUI.enabled=true;
                if(Key(new Rect(928,394,329,47),(confirmRemoval?"RÜCKBAU BESTÄTIGEN":"RÜCKBAU")+"   /   +"+state.Refund(plot)+" Metall",confirmRemoval?Color.red:Steel))
                {
                    if(confirmRemoval){Persist(state.Dismantle(plot));baseView.Refresh(plot);proposal=k;confirmRemoval=false;}
                    else confirmRemoval=true;
                }
                if(!confirmRemoval&&Key(new Rect(928,457,329,44),"VERSCHIEBEN  /  TAUSCHEN",Soft))movingPlot=plot;
                if(confirmRemoval&&Key(new Rect(928,457,329,44),"ABBRECHEN",Soft))confirmRemoval=false;
            }
            Info(string.IsNullOrEmpty(notice)?"Wähle ein Baufeld oder die Zentrale.":notice,577,66);
            Plate(new Rect(0,660,1280,60),Steel);
            if(Key(new Rect(15,669,65,41),"-10°",Soft))baseView.Angle(-1);
            if(Key(new Rect(88,669,65,41),"+10°",Soft))baseView.Angle(1);
            Text(new Rect(170,669,870,41),$"PRO TAG      +{state.ProductionFood} Nahrung        +{state.ProductionMetal} Metall        +{state.ProductionMed} Medizin       /       Energie beim Start   {state.InitialCharge} %",15,Blue);
            if(Key(new Rect(1032,669,226,41),"ZUR KARTE   [ESC]",Gold))ExitPost();
            EndOverlay();
        }
    }
}
