using System;
using UnityEngine;
using Object=UnityEngine.Object;

namespace DeadWorld
{
    public sealed partial class DeadWorldGame
    {
        private PassDrive drive;
        private void LeavePass()
        {
            drive.Dispose();drive=null;
            world.Root.gameObject.SetActive(true);
        }
        private void DrawDrive()
        {
            BeginOverlay();
            Plate(new Rect(0,0,1280,68),Steel);
            Text(new Rect(26,12,390,40),"NORDPASS    /    "+drive.Name.ToUpperInvariant(),23,Blue);
            for(int i=0;i<PassDrive.Names.Length;i++)
                if(Key(new Rect(412+i*144,11,137,45),PassDrive.Names[i].ToUpperInvariant(),Soft,drive.Current==i))drive.Select(i);
            if(Key(new Rect(996,11,250,45),"ZUR KARTE   [ESC]",Gold)){LeavePass();EndOverlay();return;}
            Plate(new Rect(18,594,426,110),Steel);
            Text(new Rect(34,602,394,47),$"{drive.Kmh:0} km/h     {drive.Height:0.0} m",26,Color.white);
            Text(new Rect(34,652,389,33),"WASD    /    Leertaste zum Bremsen",16,Soft);
            Plate(new Rect(882,617,381,86),Steel);
            Text(new Rect(905,629,330,32),$"RUNDE   {drive.Laps+1}     ·     {drive.Progress*302:0} / 302 m",17,Blue);
            Bar(new Rect(903,670,339,13),drive.Progress,Gold);
            EndOverlay();
        }
        private Machine gallery;
        private GameObject showroom;
        private bool motion=true, showGear;
        private int chosen;
        private float lastMouse, angle, mapScale=1;
        private Texture2D portraits, equipment;
        private GUIStyle label;
        private Matrix4x4 original;
        private static readonly Color Steel=new(.41f,.59f,.76f), Blue=new(.49f,.85f,1),
            Gold=new(1,.8f,.33f), Soft=new(.76f,.85f,.95f), Panel=new(.028f,.063f,.124f,.95f);
        private static readonly Color[] Grades={new(.49f,.77f,1),Gold,new(.4f,.9f,.71f),new(.8f,.56f,1)};
        private static readonly string[] Items={"Schutzweste","Verstärkte Weste","Versorgungsrucksack","Präzisionsmodul"};
        private static readonly string[] Stats={"Leben +10","Leben +30","Reserve +30","Schaden +12 %"};
        private static readonly string[] Descriptions={
            "Helle Platten, Doppelantenne und ein rotes Visier.",
            "Schlanker Rahmen und weit nach hinten gezogene Flossen.",
            "Massive Schulterplatten und ein orange leuchtender Kern.",
            "Schwebender Körper mit beweglichen Flügeln und Fühlern.",
            "Zwei Kühltürme und schwere Schildarme. Beschleunigt auf den letzten Metern.",
            "Violette Flügel und vier Lichtschweife. Fliegt in Bögen an."};
        private static readonly string[] Skills={"Schild","Impuls","Störung","Scan","Fokus","Heilung","Vorrat","Sprint"};
        private void BeginOverlay()
        {
            if(!portraits) portraits=Resources.Load<Texture2D>("Nordpass/team");
            if(!equipment) equipment=Resources.Load<Texture2D>("Nordpass/gear");
            label??=new GUIStyle(GUI.skin.label) {padding=new RectOffset(),clipping=TextClipping.Clip};
            original=GUI.matrix;
            GUI.matrix=Matrix4x4.Scale(new Vector3(Screen.width/1280f,Screen.height/720f,1));
        }
        private void EndOverlay() => GUI.matrix=original;
        private static void Fill(Rect r,Color color)
        {
            Color prior=GUI.color;
            GUI.color=color;
            GUI.DrawTexture(r,Texture2D.whiteTexture);
            GUI.color=prior;
        }
        private static void Plate(Rect r,Color edge)
        {
            Fill(r,Panel);
            Fill(new Rect(r.x+6,r.y,r.width-6,1),edge);
            Fill(new Rect(r.x,r.y+5,1,r.height-5),edge);
            Fill(new Rect(r.xMax-1,r.y,1,r.height-6),edge);
            Fill(new Rect(r.x,r.yMax-1,r.width-6,1),edge);
            Fill(new Rect(r.x+8,r.y+1,r.width*.52f,2),new Color(edge.r,edge.g,edge.b,.48f));
        }
        private void Text(Rect r,string value,int px,Color tint,bool center=false,bool bold=true)
        {
            label.fontSize=px;
            label.alignment=center?TextAnchor.MiddleCenter:TextAnchor.MiddleLeft;
            label.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;
            label.normal.textColor=new Color(0,0,0,tint.a);
            GUI.Label(new Rect(r.x+1,r.y+1,r.width,r.height),value,label);
            label.normal.textColor=tint;
            GUI.Label(r,value,label);
        }
        private bool Key(Rect r,string value,Color edge,bool selected=false)
        {
            Plate(r,edge);
            if(selected||r.Contains(Event.current.mousePosition))Fill(new Rect(r.x+3,r.y+3,r.width-6,r.height-6),new Color(.19f,.52f,.8f,.39f));
            Text(r,value,15,selected?Color.white:edge,true);
            return GUI.Button(r,GUIContent.none,GUIStyle.none);
        }
        private static void Art(Texture2D atlas,int index,Rect r,Color edge,bool dim=false)
        {
            Plate(r,edge);
            Color prior=GUI.color;
            GUI.color=dim?new Color(.5f,.55f,.65f):Color.white;
            GUI.DrawTextureWithTexCoords(new Rect(r.x+2,r.y+2,r.width-4,r.height-4),atlas,
                new Rect((index%4)*.25f+.003f,(3-index/4)*.25f+.003f,.244f,.244f));
            GUI.color=prior;
        }
        private static void Bar(Rect r,float fraction,Color col)
        {
            Fill(r,Color.black);
            float w=(r.width-2)*Mathf.Clamp01(fraction);
            Fill(new Rect(r.x+1,r.y+1,w,r.height-2),col);
            Fill(new Rect(r.x+1,r.y+2,w,Mathf.Min(2,r.height*.25f)),new Color(1,1,1,.43f));
        }
        private void DrawMission()
        {
            BeginOverlay();
            var d=defense;
            DrawFeedback(d);
            int id=state.active;
            // Keep the 3D viewport clear between the peripheral displays.
            foreach(var e in d.Active)
            {
                Vector3 p=world.Camera.WorldToViewportPoint(e.body.transform.position+Vector3.up*Machine.Heights[e.rig.Kind]);
                if(p.z<=0||p.y<.24f||p.y>.81f)continue;
                float x=p.x*1280,y=(1-p.y)*720;
                Text(new Rect(x-58,y-25,116,19),Machine.Names[e.rig.Kind],13,Color.white,true);
                Bar(new Rect(x-34,y-5,68,6),e.health/e.initialHealth,new Color(1,.12f,.26f));
            }
            Plate(new Rect(0,0,1280,48),Steel);
            Text(new Rect(21,3,354,42),"PROJECT  AEGIS",29,Color.white);
            Text(new Rect(350,5,316,37),$"KAMPAGNE    /    EINSATZ  {state.mission:00}",16,Blue);
            if(Key(new Rect(694,4,162,39),"KAMERA   [V]",Soft,d.highCamera)) d.highCamera=!d.highCamera;
            if(Key(new Rect(862,4,208,39),"AUSRÜSTUNG   [I]",Soft)) showGear=true;
            if(Key(new Rect(1077,4,194,39),d.paused?"WEITER":"PAUSE   [ESC]",Gold)) d.paused=!d.paused;
            GUI.enabled=!d.paused;
            Plate(new Rect(12,64,359,101),Steel);
            Art(portraits,id,new Rect(12,54,112,112),Soft);
            Text(new Rect(136,65,215,25),$"Lv. {1+state.xp/100}    {Campaign.Team[id]}",19,Color.white);
            Text(new Rect(136,91,224,20),Campaign.Roles[id],14,Blue);
            Bar(new Rect(135,116,221,18),(float)d.Life/d.Maximum,new Color(.89f,.14f,.29f));
            Text(new Rect(140,115,208,20),$"LEBEN    {d.Life} / {d.Maximum}",12,Color.white);
            Bar(new Rect(135,139,221,17),state.mood[id]*.01f,new Color(.07f,.42f,1));
            Text(new Rect(140,138,209,19),$"MORAL    {state.mood[id]} %",12,Color.white);
            for(int j=0,n=0;j<Campaign.Team.Length&&n<3;j++)
            {
                if(j==id||!state.squad[j]) continue;
                float top=174+53*n++;
                var row=new Rect(16,top,206,48);
                Plate(row,Steel);
                Art(portraits,j,new Rect(16,top,48,48),Soft);
                Text(new Rect(75,top+2,135,24),$"{j+1}   {Campaign.Team[j]}",15,Soft);
                Bar(new Rect(76,top+30,132,9),state.mood[j]*.01f,new Color(.35f,.86f,.42f));
                if(GUI.Button(row,GUIContent.none,GUIStyle.none))d.Switch(j);
            }
            Plate(new Rect(438,59,407,68),Gold);
            Text(new Rect(458,62,381,23),$"ZIEL    /    {Campaign.Weather[state.weather].ToUpperInvariant()}",14,Gold);
            Text(new Rect(458,87,381,32),$"Stützpunkt Nord sichern     {d.Kills} / {d.Total}",19,Color.white);
            DrawRadar(d);
            Plate(new Rect(12,565,304,119),Steel);
            Text(new Rect(25,570,274,24),"EINSATZPROTOKOLL",14,Blue);
            Text(new Rect(25,599,277,23),d.Cue??"Einsatz gestartet",15,Color.white);
            Text(new Rect(25,627,277,22),$"{d.Active.Count} vor Ort    ·    {d.Total-d.Kills} verbleibend",14,Soft,false,false);
            Text(new Rect(25,651,277,22),"A / D  Bewegen    ·    1–8  Team",14,Soft,false,false);
            Bar(new Rect(15,691,301,17),(state.xp%100)*.01f,new Color(.66f,.27f,.96f));
            Text(new Rect(15,690,301,18),$"{state.xp} EP",13,Color.white,true);
            Plate(new Rect(327,600,627,107),Steel);
            Plate(new Rect(347,571,182,32),Blue);
            Text(new Rect(347,571,182,32),"FÄHIGKEITEN",15,Color.white,true);
            for(int i=0;i<8;i++)
            {
                var cell=new Rect(338+i*62,613,57,57);
                bool off=!d.Ready(i);
                Art(portraits,8+i,cell,Grades[i%4],off);
                Text(new Rect(cell.x+3,615,46,16),"F"+(i+1),12,Color.white);
                if(d.Remaining(i)>0)Text(cell,$"{Mathf.CeilToInt(d.Remaining(i))} s",14,Color.white,true);
                Text(new Rect(cell.x-2,672,61,24),Skills[i],12,Soft,true);
                if(GUI.Button(cell,GUIContent.none,GUIStyle.none)) UseAbility(i);
            }
            var special=new Rect(842,603,94,94);
            Art(equipment,15,special,Gold,d.Charge<100);
            Text(new Rect(820,570,137,28),"SPEZIAL   [Q]",15,Gold,true);
            Text(new Rect(842,667,94,26),d.Charge+" %",16,Color.white,true);
            if(GUI.Button(special,GUIContent.none,GUIStyle.none))d.Special();
            var gearArea=new Rect(969,565,299,142);
            Plate(gearArea,Steel);
            Text(new Rect(984,570,245,23),$"AUSRÜSTUNG    +{state.gear[id]}",15,Color.white);
            Art(equipment,12+state.RoleIndex%3,new Rect(980,600,99,96),Blue);
            for(int i=0;i<3;i++)
            {
                int slot=i==0?(state.Wears(1)?1:0):i+1;
                Art(equipment,slot,new Rect(1090+i*55,601,49,49),Grades[slot],!state.Wears(slot));
            }
            Text(new Rect(1093,655,157,41),d.Supplies,19,Gold,true);
            if(GUI.Button(gearArea,GUIContent.none,GUIStyle.none))showGear=true;
            GUI.enabled=true;
            EndOverlay();
        }
        private void DrawRadar(Defense d)
        {
            const float cx=1170,cy=154;
            for(int i=-88;i<=88;i+=2)
            {
                float extent=Mathf.Sqrt(88*88-i*i);
                Fill(new Rect(cx-extent,cy+i,extent*2,2),new Color(.04f,.09f,.14f,.86f));
                Fill(new Rect(cx-extent,cy+i,1,2),Soft);
                Fill(new Rect(cx+extent,cy+i,1,2),Soft);
            }
            Fill(new Rect(cx-23,cy-83,46,166),new Color(.31f,.41f,.51f,.53f));
            for(int y=0;y<10;y++)Fill(new Rect(cx,cy-80+16*y,2,8),Steel);
            foreach(var e in d.Active)
            {
                Vector3 delta=e.body.transform.position-world.Player.position;
                Vector2 v=Vector2.ClampMagnitude(new Vector2(delta.x,-delta.z)*mapScale*4,80);
                Fill(new Rect(cx+v.x-3,cy+v.y-3,7,7),new Color(1,.15f,.23f));
            }
            foreach(var ally in d.Friends)
            {
                if(!ally)continue;
                var v=ally.position-world.Player.position;
                Fill(new Rect(cx+v.x*mapScale*4-2,cy-v.z*mapScale*4-2,5,5),Color.cyan);
            }
            Fill(new Rect(cx-4,cy-4,9,9),Blue);
            Text(new Rect(cx-47,cy+57,94,20),"KARTE",13,Color.white,true);
            if(Key(new Rect(1040,108,37,35),"+",Soft))mapScale=Mathf.Min(3,mapScale+.4f);
            if(Key(new Rect(1040,149,37,35),"–",Soft))mapScale=Mathf.Max(.6f,mapScale-.4f);
        }

        private void DrawGear()
        {
            BeginOverlay();
            Fill(new Rect(0,0,1280,720),new Color(0,0,0,.79f));
            Plate(new Rect(80,60,1120,600),Blue);
            Text(new Rect(114,79,340,43),"AUSRÜSTUNG",27,Color.white);
            Text(new Rect(474,80,487,40),$"METALL   {state.metal}       MEDIZIN   {state.med}       EP   {state.xp}",16,Blue);
            if(Key(new Rect(1035,78,139,44),"ZURÜCK",Soft)) showGear=false;
            int id=state.active;
            Art(portraits,id,new Rect(105,155,253,253),Soft);
            Text(new Rect(109,422,243,38),Campaign.Team[id],25,Color.white);
            Text(new Rect(109,462,246,28),$"{Campaign.Roles[id]}   /   +{state.gear[id]}",17,Blue);
            Text(new Rect(109,502,240,27),$"Leben +{state.ExtraHP}    Reserve +{state.ExtraReserve}",16,Soft);
            Text(new Rect(109,532,239,28),state.Wears(3)?"Schaden +12 %":"Schaden +0 %",16,Soft);
            for(int i=0;i<4;i++)
            {
                float x=381+i*201;
                var r=new Rect(x,153,190,208);
                Plate(r,chosen==i?Color.white:Grades[i]);
                Art(equipment,i,new Rect(x+31,164,128,128),Grades[i],!state.Owns(i));
                Text(new Rect(x+2,302,186,22),Items[i],14,Color.white,true);
                Text(new Rect(x+2,330,186,20),state.Wears(i)?"ANGELEGT":state.Owns(i)?"IM LAGER":"FEHLT",13,Grades[i],true);
                if(GUI.Button(r,GUIContent.none,GUIStyle.none)) chosen=i;
            }
            Plate(new Rect(381,380,793,249),Grades[chosen]);
            Art(equipment,chosen,new Rect(397,396,216,216),Grades[chosen]);
            Text(new Rect(639,407,484,40),Items[chosen],25,Color.white);
            Text(new Rect(639,452,484,40),Stats[chosen],20,Grades[chosen]);
            Text(new Rect(639,495,480,34),defense!=null?"Einsatz pausiert":state.Owns(chosen)?"Für den gesamten Trupp":"Belohnung für abgeschlossene Einsätze",16,Soft);
            GUI.enabled=defense==null&&state.Owns(chosen);
            if(Key(new Rect(639,551,506,51),defense!=null?"Wechsel nach dem Einsatz":!state.Owns(chosen)?"Noch nicht im Inventar":state.Wears(chosen)?"ABLEGEN":"ANLEGEN",Blue))
                Persist(state.ToggleEquipment(chosen));
            GUI.enabled=true;
            EndOverlay();
        }
        private void OpenGallery()
        {
            world.Root.gameObject.SetActive(false);
            showroom=new GameObject("Gegnerarchiv");
            var cam=new GameObject("Vorschau").AddComponent<Camera>();
            cam.transform.SetParent(showroom.transform);
            cam.transform.position=new Vector3(0,1.35f,-4.25f);
            cam.transform.LookAt(new Vector3(0,1.08f,0));
            cam.clearFlags=CameraClearFlags.SolidColor;
            cam.backgroundColor=new Color(.025f,.054f,.10f);
            cam.fieldOfView=38;
            AddLamp(new Vector3(42,-30,0),new Color(1,.95f,.89f),1.25f);
            AddLamp(new Vector3(28,139,0),new Color(.49f,.85f,1),1.65f);
            motion=true;
            DisplayMachine(0);
        }
        private void AddLamp(Vector3 rotation,Color tint,float power)
        {
            var light=new GameObject("Softbox").AddComponent<Light>();
            light.transform.SetParent(showroom.transform);
            light.type=LightType.Directional;
            light.transform.rotation=Quaternion.Euler(rotation);
            light.color=tint;
            light.intensity=power;
        }
        private void CloseGallery()
        {
            if(!showroom)return;
            gallery=null;
            showroom.SetActive(false);
            Object.Destroy(showroom);
            showroom=null;
            if(world.Root)world.Root.gameObject.SetActive(true);
        }
        private void DisplayMachine(int index)
        {
            if(gallery!=null){gallery.Body.SetActive(false);Object.Destroy(gallery.Body);}
            gallery=new Machine(showroom.transform,(index+Machine.Names.Length)%Machine.Names.Length,false);
            angle=164;
            Pose();
        }
        private void Pose()
        {
            gallery.Body.transform.position=new Vector3(.69f*Screen.width/Screen.height,0,0);
            gallery.Body.transform.rotation=Quaternion.Euler(0,angle,0);
        }
        private void GalleryInput()
        {
            if(Input.GetKeyDown(KeyCode.Escape)){CloseGallery();return;}
            if(Input.GetKeyDown(KeyCode.LeftArrow))DisplayMachine(gallery.Kind-1);
            if(Input.GetKeyDown(KeyCode.RightArrow))DisplayMachine(gallery.Kind+1);
            if(Input.GetKeyDown(KeyCode.Space))motion=!motion;
            if(Input.GetMouseButton(0)&&Input.mousePosition.x>Screen.width*.41f) angle-=(Input.mousePosition.x-lastMouse)*.45f;
            lastMouse=Input.mousePosition.x;
            Pose();
            float dt=Time.deltaTime;
            if(motion)gallery.Animate(dt,dt*(gallery.Kind==1?2.45f:gallery.Kind==2?.98f:1.55f),0,false);
        }
        private void DrawGallery()
        {
            BeginOverlay();
            Plate(new Rect(0,0,1280,68),Steel);
            Text(new Rect(31,11,410,45),"PROJECT AEGIS",28,Color.white);
            Text(new Rect(442,14,500,40),"NORDPASS    /    GEGNERARCHIV",19,Blue);
            if(Key(new Rect(1082,11,173,46),"ZURÜCK   [ESC]",Soft)){CloseGallery();EndOverlay();return;}
            Plate(new Rect(30,93,444,583),Steel);
            for(int i=0;i<Machine.Names.Length;i++)
                if(Key(new Rect(51,108+i*49,402,44),$"0{i+1}     {Machine.Names[i].ToUpperInvariant()}",Grades[i],gallery.Kind==i)) DisplayMachine(i);
            int k=gallery.Kind;
            Text(new Rect(56,417,380,46),Machine.Names[k],27,Color.white);
            label.wordWrap=true;
            Text(new Rect(56,470,378,81),Descriptions[k],17,Soft,false,false);
            label.wordWrap=false;
            Text(new Rect(56,552,375,37),"Maus ziehen zum Drehen",16,Soft);
            if(Key(new Rect(52,602,180,51),motion?"PAUSE":"WEITER",Blue))motion=!motion;
            if(Key(new Rect(243,602,208,51),"FRONTANSICHT",Blue))angle=180;
            Text(new Rect(584,656,670,35),"Pfeiltasten   Modell wechseln      ·      Leertaste   Animation",16,Soft,true);
            EndOverlay();
        }
        private void UseAbility(int slot)
        {
            if(defense.Use(slot) && slot==5)Persist("Medizin eingesetzt.");
        }
    }
}
