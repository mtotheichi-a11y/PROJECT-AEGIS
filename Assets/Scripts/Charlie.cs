using UnityEngine;
using AegisWorld;
using static AegisWorld.AegisBuildings;

namespace DeadWorld
{
    internal static class CharlieGate
    {
        public static void Build(Transform root)
        {
            AegisGateScene.Build(root, approach:true);
            var gate=new GameObject("Nordtor 03").transform;
            gate.SetParent(root,false);
            Color night = new(.09f,.14f,.19f), amber = new(1f,.45f,.08f);
            for (int s=-1;s<=1;s+=2)
            {
                float x=s*6.35f;
                Box(gate,"Pylon",new(x,2.7f,4),new(.95f,5.4f,1.55f),Steel);
                Box(gate,"Sockel",new(x,.65f,4),new(1.38f,1.3f,1.96f),Concrete);
                Box(gate,"Leitlicht",new(x,3.08f,3.19f),new(.12f,3.26f,.08f),Accent,.4f,2);
                for (int j=0;j<4;j++)
                    Box(gate,"Markierung",new(x,.24f+j*.27f,3),new(1.22f,.105f,.04f),Warning);
                Box(gate,"Flügel",new(s*11.52f,1.8f,4),new(9.38f,3.6f,.68f),WallDark);
                for(int j=0;j<6;j++)
                    Box(gate,"Fassadenfeld",new(s*(7.68f+j*1.52f),1.85f,3.6f),new(1.42f,3.34f,.18f),Wall);
                WatchTower(gate,new(s*9.5f,0,9),180);
                StreetLamp(gate,new(s*6.7f,0,14),s*90);
                for(int j=0;j<9;j++)
                {
                    Box(gate,"Bodenlicht",new(s*5.26f,.024f,5+j*2.7f),new(.09f,.035f,.82f),amber,.35f,1.2f);
                    AegisModels.Add(gate,"pine"+(j%3),new(s*(13+j%3),0,14+j*3),j*57);
                }
                for(int j=0;j<2;j++)
                    AegisModels.Add(gate,"cargo",new(s*7.9f,0,17+j*4),s*90);
                AegisVehicles.Truck(gate,new(s*9,0,1.5f),90);
                for(int j=0;j<3;j++)
                    AegisModels.Add(gate,"ridge"+((j+1)%4),new(s*(6+j*15),-2,49+j*5),j*30).localScale=Vector3.one*(10+j*3);
            }
            Box(gate,"Querträger",new(0,5.37f,4),new(13.9f,.94f,1.85f),night);
            Box(gate,"Lichtband",new(0,4.91f,3.04f),new(12,.065f,.08f),Accent,.4f,2);
            for(int j=-4;j<=4;j++)
                Box(gate,"Lamelle",new(j*1.47f,5.4f,3.015f),new(1.38f,.58f,.1f),Steel);
            var sign=new GameObject("Tor 03").AddComponent<TextMesh>();
            sign.transform.SetParent(gate,false);
            sign.transform.localPosition=new(0,5.4f,2.94f);
            sign.anchor=TextAnchor.MiddleCenter;
            sign.fontSize=96; sign.characterSize=.052f;
            sign.color=Color.white; sign.text="N O R D T O R     /     0 3";
        }
    }

    public sealed partial class DeadWorldGame
    {
        string verdict="BRIEFING";
        void GateSelection()
        {
            world.Player.position=Vector3.zero;
            world.Player.rotation=Quaternion.Euler(0,161,0);
            world.ShowCharacter(state.active,false);
            world.Camera.transform.position=new(-.82f,1.25f,-2.62f);
            world.Camera.transform.LookAt(new Vector3(-.72f,1.0f,0));
        }

        void GateMenu()
        {
            BeginOverlay();
            Plate(new Rect(30,34,490,645),Steel);
            Text(new Rect(60,53,420,32),"PROJECT AEGIS     /     CHARLIE",17,Blue);
            Text(new Rect(58,90,442,61),"NORDTOR  03",42,Color.white);
            Text(new Rect(60,151,430,32),verdict,18,Gold);
            Text(new Rect(60,187,438,27),"Halte das Tor über drei Wellen. Kein Durchbruch.",16,Soft);
            for (int i=0;i<Campaign.Team.Length;i++)
            {
                float x=60+216*(i%2), y=233+56*(i/2);
                if (Key(new Rect(x,y,202,48),Campaign.Team[i]+"  /  "+Campaign.Roles[i],Blue,state.active==i))
                {
                    state.active=i;
                    GateSelection();
                }
            }
            for(int i=0;i<3;i++)
                if(Key(new Rect(60+i*142,472,134,41),Campaign.Weather[i],Soft,state.weather==i))
                {
                    state.weather=i;
                    world.SetWeather(i,false);
                    AegisCombatFx.SetRain(Vector3.zero,i==1);
                }
            if(Key(new Rect(60,531,418,44),state.automatic?"Zielhilfe  ·  Automatisch":"Zielhilfe  ·  Manuell",Blue,state.automatic))
                state.automatic=!state.automatic;
            if(Key(new Rect(60,593,418,57),"TOR VERTEIDIGEN",Gold))
            {
                state.med=3;
                defense=new Defense(world,state);
            }
            Text(new Rect(723,634,505,42),Campaign.Team[state.active].ToUpperInvariant()+"    /    "+Campaign.Roles[state.active].ToUpperInvariant(),23,Color.white,true);
            EndOverlay();
        }
    }
}
