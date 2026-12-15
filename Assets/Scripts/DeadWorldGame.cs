using System;
using UnityEngine;
using AegisWorld;

namespace DeadWorld
{
    public sealed partial class DeadWorldGame : MonoBehaviour
    {
        private enum Page { Team, Map, Base, Inventory, Story, Options }
        private static readonly string[] Tabs = { "Team", "Lagebild", "Stützpunkt", "Ausrüstung", "Story", "Optionen" };
        private static readonly string[] PointNames = { "Werkstatt", "Sanitätsstation", "Wachposten", "Einsatzterminal", "Vorratsecke", "Vikis Quartier" };
        private Campaign state;
        private Studio studio;
        private World world;
        private Defense defense;
        private Page page;
        private Vector2 scroll;
        private bool walking;
        private int station, candidate, nearest = -1;
        private string notice, importPath = "";
        private GUIStyle title, summary, caption;
        private static readonly Color Ink = new(.79f,.95f,.95f);

        private void Awake()
        {
#if UNITY_EDITOR
            reviewDir = UnityEditor.SessionState.GetString("AEGIS.GraphicsRun", "");
            if (Reviewing) state = new Campaign();
            else
#endif
            state = Progress.Load(out notice);
            world = new World { State = state };
            world.ShowCharacter(state.active);
            world.SetWeather(state.weather, state.lowQuality);
#if UNITY_EDITOR
            if (Reviewing)
            {
                PreviewCamera();
                StartCoroutine(ReviewGraphics());
                return;
            }
#endif
            AegisAudio.Muted = state.mute;
            AegisAudio.Music(true);
            PreviewCamera();
            page = Page.Map;
        }

        private void OnDestroy()
        {
            defense?.Clear();
            Rumble.Stop();
            baseView?.Dispose();
            drive?.Dispose();
            CloseGallery();
            Machine.DisposeAssets();
            AegisModels.Dispose();
            AegisBuildings.ReleaseMaterials();
            studio?.Dispose();
            world?.Audio.Dispose();
            world?.ReleaseMaterials();
            Actors.Dispose();
        }

        private void OpenStudio()
        {
            world.Root.gameObject.SetActive(false);
            studio = new Studio(state);
        }

        private void CloseStudio(bool apply)
        {
            if (apply)
            {
                studio.Apply();
                Persist("Team und Stil gespeichert.");
            }
            studio.Dispose();
            studio = null;
            world.Root.gameObject.SetActive(true);
            world.SetWeather(state.weather, state.lowQuality);
            world.ShowCharacter(state.active);
            PreviewCamera();
        }

        private void Update()
        {
#if UNITY_EDITOR
            if (Reviewing) return;
#endif
            Rumble.Tick();
            if(showGear || (defense!=null && defense.paused))Rumble.Stop();
            if (Input.GetKeyDown(KeyCode.F11)) Screen.fullScreen=!Screen.fullScreen;
            if (baseView!=null) { if(Input.GetKeyDown(KeyCode.Escape))ExitPost(); return; }
            if (drive!=null) {
                if(Input.GetKeyDown(KeyCode.Escape))LeavePass();
                else drive.Tick(Time.deltaTime,Axis(KeyCode.S,KeyCode.W,KeyCode.DownArrow,KeyCode.UpArrow),
                    Axis(KeyCode.A,KeyCode.D,KeyCode.LeftArrow,KeyCode.RightArrow),Input.GetKey(KeyCode.Space));
                return;
            }
            if (gallery!=null) { GalleryInput(); return; }
            if (showGear)
            {
                if(Input.GetKeyDown(KeyCode.Escape)||Input.GetKeyDown(KeyCode.I)) showGear=false;
                return;
            }
            if (!walking && studio==null && (defense!=null || page!=Page.Options) && Input.GetKeyDown(KeyCode.I))
            {showGear=true;return;}
            if (studio != null)
            {
                if (Input.GetKeyDown(KeyCode.Escape)) CloseStudio(false);
                else studio.Tick();
                return;
            }
            float delta = Time.deltaTime;
            if (defense != null)
            {
                if (Input.GetKeyDown(KeyCode.Escape)) defense.paused = !defense.paused;
                if (defense.paused) return;
                if (Input.GetKeyDown(KeyCode.R)) defense.Reload();
                if (Input.GetKeyDown(KeyCode.H)) UseAbility(5);
                for(int slot=0;slot<8;slot++)
                    if(Input.GetKeyDown((KeyCode)((int)KeyCode.F1+slot)))UseAbility(slot);
                if (Input.GetKeyDown(KeyCode.Q)) defense.Special();
                if (Input.GetKeyDown(KeyCode.V)) defense.highCamera = !defense.highCamera;
                for (int i = 0; i < Campaign.Team.Length; i++)
                    if (Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1 + i))) defense.Switch(i);
                float horizontal = Axis(KeyCode.A, KeyCode.D, KeyCode.LeftArrow, KeyCode.RightArrow);
                bool guard = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
                Vector2? aim = Input.GetMouseButton(0) && !OnCombatControls(Input.mousePosition) ? (Vector2)Input.mousePosition : null;
                if (Input.touchCount > 0)
                {
                    aim = null;
                    for (int i = 0; i < Input.touchCount; i++)
                    {
                        Touch finger = Input.GetTouch(i);
                        if (finger.phase == TouchPhase.Ended || finger.phase == TouchPhase.Canceled) continue;
                        Vector2 point = finger.position;
                        if (!OnCombatControls(point)) aim = point;
                        if (point.y < 47)
                        {
                            if (point.x < Screen.width / 3f) horizontal = -1;
                            else if (point.x > Screen.width * 2f / 3f) horizontal = 1;
                            else guard = true;
                        }
                    }
                }
                int result = defense.Tick(delta, horizontal, guard, Input.GetMouseButton(1) && !guard, aim);
                if (result != 0) EndMission(result > 0, false);
                return;
            }

            if (walking)
            {
                if (Input.GetKeyDown(KeyCode.Escape)) { LeaveBase(); return; }
                Vector3 direction = new(Axis(KeyCode.A, KeyCode.D, KeyCode.LeftArrow, KeyCode.RightArrow), 0,
                    Axis(KeyCode.S, KeyCode.W, KeyCode.DownArrow, KeyCode.UpArrow));
                Transform player = world.Player;
                Vector3 next = player.position + Vector3.ClampMagnitude(direction, 1) * delta * 3.2f;
                // Erweiterter Laufbereich inkl. betretbarer Gebaeude beidseitig der Strasse;
                // Wandkollision (Tuerluecken frei) ueber AegisInteriors.Resolve.
                next = new Vector3(Mathf.Clamp(next.x,-13.4f,13.4f), .25f, Mathf.Clamp(next.z,-8.2f,18.8f));
                player.position = AegisInteriors.Resolve(next);
                if (direction.sqrMagnitude > .01f) player.rotation = Quaternion.LookRotation(direction);
                world.Animate(direction.sqrMagnitude > .01f, false, false, delta);
                AegisAudio.Steps(delta, direction.sqrMagnitude > .01f, 0, .4f);
                bool inside = AegisInteriors.IsInside(player.position);
                world.Camera.transform.position = player.position +
                    (inside ? new Vector3(0,7.2f,-4.4f) : new Vector3(0,5.3f,-5.7f));
                world.Camera.transform.LookAt(player.position + Vector3.forward);
                nearest = -1;
                float distance = 1.65f;
                for (int i = 0; i < world.Points.Length; i++)
                {
                    float gap = Vector3.Distance(player.position, world.Points[i]);
                    if (gap < distance) { nearest = i; distance = gap; }
                }
                if (Input.GetKeyDown(KeyCode.E)) OpenPoint();
                return;
            }
            if(page!=Page.Options && Input.GetKeyDown(KeyCode.B)){OpenPost();return;}
            if(page!=Page.Options && Input.GetKeyDown(KeyCode.M))page=Page.Map;
            world.Animate(false, false, false, delta);
        }

        private static float Axis(KeyCode negative, KeyCode positive, KeyCode alternateNegative, KeyCode alternatePositive) =>
            (Input.GetKey(positive) || Input.GetKey(alternatePositive) ? 1 : 0) -
            (Input.GetKey(negative) || Input.GetKey(alternateNegative) ? 1 : 0);

        private static bool OnCombatControls(Vector2 point)
        {
            float x=point.x*1280/Screen.width, y=720-point.y*720/Screen.height;
            return y<112 || y>550 || (x<315 && y<337) || (x>1037 && y<260);
        }

        private void PreviewCamera()
        {
            world.Player.position = new Vector3(1.7f,0,-.8f);
            world.Player.rotation = Quaternion.Euler(0, 164, 0);
            world.Camera.transform.position = new Vector3(.9f,1.52f,-4.05f);
            world.Camera.transform.LookAt(new Vector3(.79f,1.04f,-.5f));
        }

        private void StartMission()
        {
            string rejected = state.StartMission();
            if (rejected != null) { notice = rejected; return; }
            Persist("");
            AegisAudio.Muted = state.mute;
            AegisAudio.Music(true);
            defense = new Defense(world, state);
            world.Camera.transform.position = new Vector3(.62f,1.86f,-3.65f);
        }

        private void EndMission(bool win, bool abort)
        {
            AegisAudio.Play(win ? AegisAudio.Sfx.Victory : AegisAudio.Sfx.Defeat, .9f);
            if (win) AegisAudio.Play(AegisAudio.Sfx.Explosion, .35f);
            defense.Clear();
            defense = null;
            world.ShowCharacter(state.active);
            if (win) state.Win();
            Persist(win ? "Einsatz gewonnen. Belohnung verbucht." : abort ? "Einsatz abgebrochen." : "Der Stützpunkt wurde überrannt.");
            PreviewCamera();
        }

        private void EnterBase()
        {
            walking = true;
            nearest = -1;
            world.Player.position = new Vector3(0,.25f,-6.7f);
            world.Player.rotation = Quaternion.identity;
            world.ShowCharacter(state.active);
        }

        private void LeaveBase()
        {
            walking = false;
            page = Page.Base;
            scroll = Vector2.zero;
            world.ShowCharacter(state.active);
            PreviewCamera();
        }

        private void OpenPoint()
        {
            if (nearest < 0) return;
            int selected = nearest;
            LeaveBase();
            if (selected < 3) station = selected;
            if (selected == 4) Persist(state.CollectCache());
            if (selected == 5) scroll = new Vector2(0, 720);
        }

        private void Persist(string message)
        {
            notice = message;
            try { Progress.Save(state); }
            catch (Exception ex) when (Progress.IsReadFailure(ex))
            {
                notice = message + " Speichern fehlgeschlagen: " + ex.Message;
                Debug.LogWarning(notice);
            }
        }

        private void Import()
        {
            try
            {
                Campaign imported = Progress.Import(importPath.Trim().Trim('"'));
                Progress.Save(imported);
                state = imported;
                world.State = state;
                world.ShowCharacter(state.active);
                world.SetWeather(state.weather, state.lowQuality);
                notice = "Spielstand importiert.";
            }
            catch (Exception ex) when (Progress.IsReadFailure(ex)) { notice = "Import fehlgeschlagen: " + ex.Message; }
        }

        private void OnGUI()
        {
#if UNITY_EDITOR
            if (Reviewing) return;
#endif
            if (studio != null)
            {
                int command = studio.Draw();
                if (command != 0) CloseStudio(command > 0);
                return;
            }
            InitStyles();
            if(baseView!=null){DrawPost();return;}
            if(drive!=null){DrawDrive();return;}
            if(gallery!=null){DrawGallery();return;}
            if(showGear){DrawGear();return;}
            if (defense != null) { CombatGui(); return; }
            if (walking)
            {
                float walkW = Mathf.Clamp(Screen.width * .34f, 320, 480);
                var walkRect = new Rect(16, 16, walkW, 150);
                AegisUiTheme.PanelBackground(walkRect);
                GUILayout.BeginArea(new Rect(walkRect.x + 16, walkRect.y + 12, walkW - 32, walkRect.height - 24));
                GUILayout.Label("STÜTZPUNKT NORD", summary);
                GUILayout.Label(nearest < 0 ? "WASD · Stationen öffnen (E) · Gebäude betretbar: Gefechtsstand, Sanität, Werkstatt, Quartier, Hangar" : PointNames[nearest] + " · E zum Öffnen", caption);
                GUILayout.BeginHorizontal();
                if (nearest >= 0 && Button("Öffnen")) OpenPoint();
                if (Button("Zurück")) LeaveBase();
                GUILayout.EndHorizontal();
                GUILayout.EndArea();
                return;
            }

            if(page==Page.Map){DrawMap();return;}
            float margin = 14;
            float width = Mathf.Clamp(Screen.width * .40f, 340, 580);
            var panel = new Rect(margin, margin, width, Mathf.Max(200, Screen.height - margin * 2));
            AegisUiTheme.PanelBackground(panel);
            GUILayout.BeginArea(new Rect(panel.x + 18, panel.y + 14, width - 36, panel.height - 28));
            GUILayout.Label("PROJECT AEGIS", title);
            GUILayout.Label("Gefechtsstand Nord  ·  Stützpunkt  ·  BETA 1.1", caption);
            GUILayout.Space(10);
            // Status als Chips statt Textzeilen
            GUILayout.BeginHorizontal();
            AegisUiTheme.Chip("Tag", state.day.ToString());
            AegisUiTheme.Chip("Wetter", Campaign.Weather[state.weather]);
            AegisUiTheme.Chip("Mission", Mathf.Min(state.mission,100) + "/100");
            GUILayout.EndHorizontal();
            GUILayout.Space(6);
            GUILayout.BeginHorizontal();
            AegisUiTheme.Chip("Nahrung (S4)", state.food.ToString());
            AegisUiTheme.Chip("Metall", state.metal.ToString());
            AegisUiTheme.Chip("Medizin", state.med.ToString());
            AegisUiTheme.Chip("EP", state.xp.ToString());
            GUILayout.EndHorizontal();
            GUILayout.Space(14);
            // Primäraktion groß und als einzige voll türkise Fläche
            if (AegisUiTheme.TermPrimaryButton("einsatzbefehl",
                    state.mission > 100 ? "Kampagne abgeschlossen" : "▶  Einsatz starten (OPORD) · 5 Nahrung"))
                StartMission();
            GUILayout.Space(8);
            GUILayout.BeginHorizontal();
            if (Button("Charakterstudio")) { OpenStudio(); GUIUtility.ExitGUI(); }
            if (Button("Gegnerarchiv · 3D")) { OpenGallery(); GUIUtility.ExitGUI(); }
            GUILayout.EndHorizontal();
            AegisUiTheme.Divider();
            GUILayout.BeginHorizontal();
            for (int i = 0; i < Tabs.Length; i++)
                if (AegisUiTheme.TabButton(Tabs[i], page == (Page)i)) { page = (Page)i; scroll = Vector2.zero; GUIUtility.ExitGUI(); }
            GUILayout.EndHorizontal();
            GUILayout.Space(8);
            scroll = GUILayout.BeginScrollView(scroll);
            switch (page)
            {
                case Page.Team: TeamGui(); break;
                case Page.Base: BaseGui(); break;
                case Page.Inventory: InventoryGui(); break;
                case Page.Story: StoryGui(); break;
                case Page.Options: OptionsGui(); break;
            }
            GUILayout.EndScrollView();
            AegisUiTheme.Notice(notice);
            GUILayout.Label("F1 UI ein/aus  ·  F2 NATO-Begriffe  ·  B Gefechtsstand  ·  I Ausrüstung", caption);
            GUILayout.EndArea();
        }

        private void TeamGui()
        {
            for (int i = 0; i < Campaign.Team.Length; i++)
            {
                GUILayout.BeginHorizontal(AegisUiTheme.Card);
                var portrait = Resources.Load<Texture2D>("Portraits/" + Campaign.Team[i].ToLowerInvariant());
                if (portrait) GUILayout.Label(portrait, GUILayout.Width(76), GUILayout.Height(58));
                GUILayout.BeginVertical();
                if (Button($"{Campaign.Team[i]} · {Campaign.Roles[i]}", state.active == i))
                {
                    state.active = i;
                    state.squad[i] = true;
                    world.ShowCharacter(i);
                    Persist("");
                }
                GUI.enabled = i != state.active;
                if (Button(state.squad[i] ? "Im Trupp" : "Aufnehmen"))
                {
                    state.squad[i] = !state.squad[i];
                    Persist("Trupp aktualisiert.");
                }
                GUI.enabled = true;
                AegisUiTheme.Bar(state.squad[i] ? 1f : .25f, AegisUiTheme.CharacterAccents[i]);
                GUILayout.EndVertical();
                GUILayout.EndHorizontal();
            }
            int active = state.active;
            AegisUiTheme.SectionHeader(Campaign.Team[active] + " · " + Campaign.Roles[active]);
            GUILayout.Label($"Vertrauen {state.trust[active]}   ·   Stimmung {state.mood[active]} %", summary);
        }

        private void BaseGui()
        {
            AegisUiTheme.SectionHeader("Führung");
            if (AegisUiTheme.PrimaryButton("Stützpunkt betreten")) EnterBase();
            GUILayout.Space(6);
            if(AegisUiTheme.TermButton("gefechtsstand","Gefechtsstand (CP) bauen   [B]")){OpenPost();GUIUtility.ExitGUI();}
            AegisUiTheme.SectionHeader("Stationen");
            for (int i = 0; i < Campaign.Stations.Length; i++)
            {
                string status = state.member[i] < 0 ? "frei" : state.day >= state.due[i] ? "abholbereit" : $"bis Tag {state.due[i]}";
                if (Button($"{Campaign.Stations[i]}  ·  Stufe {state.levels[i]}  ·  {status}", station == i)) station = i;
            }
            if (Button($"Station ausbauen · {state.levels[station]*25} Metall")) Persist(state.UpgradeStation(station));
            AegisUiTheme.SectionHeader("Personal");
            GUILayout.BeginHorizontal();
            if (Button(Campaign.Team[candidate] + " auswählen")) candidate = (candidate + 1) % Campaign.Team.Length;
            if (Button("Einplanen · 3 Nahrung")) Persist(state.Assign(station, candidate));
            if (Button("Abholen")) Persist(state.Collect(station));
            GUILayout.EndHorizontal();
            AegisUiTheme.SectionHeader("Versorgung (S4)");
            if (Button("20 Nahrung eintauschen · 10 Metall")) Persist(state.Trade());
            if (Button("Vorratsecke öffnen")) Persist(state.CollectCache());
            AegisUiTheme.SectionHeader($"Vikis Quartier · Stufe {state.housing}");
            if (Button("Viki besuchen")) Persist(state.Visit(false));
            if (Button("Tee mitbringen · 2 Nahrung")) Persist(state.Visit(true));
            if (Button($"Quartier ausbauen · {state.housing*25} Metall")) Persist(state.UpgradeHousing());
        }

        private void InventoryGui()
        {
            AegisUiTheme.SectionHeader("Ausrüstung");
            if (Button("Ausrüstung ansehen  [I]")) showGear=true;
            GUILayout.Label($"{Campaign.Team[state.active]} · Ausrüstung {state.gear[state.active]}/8", summary);
            if (Button($"Ausrüstung verbessern · {35+state.gear[state.active]*25} Metall")) Persist(state.UpgradeGear());
            if (AegisUiTheme.TermButton("erstversorgung","Verband einsetzen · 2 Medizin")) Persist(state.Bandage());
        }

        private void StoryGui()
        {
            int active = state.active;
            AegisUiTheme.SectionHeader($"Gespräch mit {Campaign.Team[active]}");
            GUILayout.Label($"Vertrauen {state.trust[active]}   ·   Stimmung {state.mood[active]} %", caption);
            if (Button("Frag, wie es ihr oder ihm geht")) Persist(state.Discuss(0));
            if (Button("Biete eine Pause an")) Persist(state.Discuss(1));
            if (Button("Rast einlegen · 8 Nahrung")) Persist(state.Rest());
        }

        private void OptionsGui()
        {
            AegisUiTheme.SectionHeader("Optionen");
            if(Button(state.mute?"Ton   /   Aus":"Ton   /   Ein"))
            {
                state.mute=!state.mute;
                AegisAudio.Muted = state.mute;
                if(!state.mute){world.Audio.Play(0);AegisAudio.Play(AegisAudio.Sfx.UiConfirm,.7f);}
                Persist("");
            }
            GUILayout.Label($"Lautstärke  {Mathf.RoundToInt(AegisAudio.Volume*100)} %", caption);
            float vol = GUILayout.HorizontalSlider(AegisAudio.Volume, 0f, 1f);
            if (Mathf.Abs(vol - AegisAudio.Volume) > .001f) AegisAudio.Volume = vol;
            GUILayout.Label($"Musik  {Mathf.RoundToInt(AegisAudio.MusicVolume*100)} %", caption);
            float mvol = GUILayout.HorizontalSlider(AegisAudio.MusicVolume, 0f, 1f);
            if (Mathf.Abs(mvol - AegisAudio.MusicVolume) > .001f) AegisAudio.MusicVolume = mvol;
            string level=state.vibration==0?"Aus":state.vibration==1?"Sanft":"Kräftig";
            if(Button("Controller-Vibration   /   "+level))
            {
                Rumble.Stop();
                state.vibration=(state.vibration+1)%3;
                bool ok=Rumble.Pulse(state.vibration,.68f,.72f,.2f);
                Persist(state.vibration==0?"Vibration aus":ok?"Testimpuls gesendet":"Kein aktiver XInput-Controller erkannt.");
            }
            if (Button(state.lowQuality ? "Grafik: leicht · 30 FPS" : "Grafik: hoch · 60 FPS"))
            {
                state.lowQuality = !state.lowQuality;
                world.SetWeather(state.weather, state.lowQuality);
                Persist("");
            }
            if (Button(state.automatic ? "Zielfeuer: automatisch" : "Zielfeuer: manuell"))
            {
                state.automatic = !state.automatic;
                Persist("");
            }
            GUILayout.Label("Godot .cfg, Unity- oder Browser-JSON oder aegis_save.json importieren. AEGIS übernimmt gemeinsame Werte und Outfits. Der aktuelle Stand wird gesichert.", caption);
            importPath = GUILayout.TextField(importPath);
            GUI.enabled = !string.IsNullOrWhiteSpace(importPath);
            if (Button("Spielstand importieren")) Import();
            GUI.enabled = true;
            GUILayout.Label("Unity-Spielstände: " + Progress.Folder, caption);
            GUILayout.Label($"Rendering {SystemInfo.renderingThreadingMode} · {SystemInfo.graphicsDeviceType} · {SystemInfo.processorCount} logische CPUs", caption);
        }

        private void CombatGui()
        {
            DrawMission();
            if (Application.isMobilePlatform)
            {
                float segment = Screen.width / 3f;
                GUI.Box(new Rect(0,Screen.height-47,segment,47), "◀");
                GUI.Box(new Rect(segment,Screen.height-47,segment,47), "Deckung");
                GUI.Box(new Rect(segment*2,Screen.height-47,segment,47), "▶");
            }

            if (!defense.paused) return;
            var pause = new Rect(Screen.width/2f-190,Screen.height/2f-110,380,220);
            AegisUiTheme.PanelBackground(pause);
            GUILayout.BeginArea(new Rect(pause.x+20,pause.y+16,pause.width-40,pause.height-32));
            GUILayout.Label("PAUSE", title);
            if (AegisUiTheme.PrimaryButton("Fortsetzen")) defense.paused = false;
            GUILayout.Space(8);
            if (Button("Einsatz abbrechen")) EndMission(false, true);
            GUILayout.EndArea();
        }

        private void InitStyles()
        {
            AegisUiTheme.Ensure();
            title = AegisUiTheme.Title;
            summary = AegisUiTheme.Body;
            caption = AegisUiTheme.Caption;
        }

        private bool Button(string label, bool selected = false)
        {
            return AegisUiTheme.Button(label, selected);
        }
    }
}
