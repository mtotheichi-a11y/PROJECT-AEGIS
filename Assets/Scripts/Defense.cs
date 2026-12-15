using System.Collections.Generic;
using UnityEngine;
using AegisWorld;

namespace DeadWorld
{
    internal sealed partial class Defense
    {
        internal sealed class Enemy
        {
            public Machine rig;
            public GameObject body => rig.Body;
            public float initialHealth;
            public float speed, attack, health, phase, hit;
        }

        private readonly World world;
        private readonly Campaign state;
        private readonly List<Enemy> enemies = new();
        private static readonly int[] Damage = { 27, 21, 33, 23, 24 };
        private static readonly int[] Magazines = { 14, 14, 9, 18, 14 };
        private static readonly int[] EnemyHealth = { 34, 24, 58, 155, 82, 29 };
        private static readonly float[] EnemySpeed = { 2.4f, 3.8f, 1.8f, 1.65f, 1.38f, 3.15f };
        private static readonly float[] EnemyAttack = { 1, .72f, 1.34f, 1.95f, 1.08f, .82f };
        private static readonly string[] Techniques = { "Morgenriss", "Lichtanker", "Nebelbogen", "Überladung", "Aegisstoß" };
        private int remaining, total, magazine, rounds, charge, kills;
        private float health, spawn, cooldown, reloadTime;
        private bool healed;
        public IReadOnlyList<Enemy> Active => enemies;
        public int Life => Mathf.Max(0,Mathf.CeilToInt(health));
        public int Maximum => Mathf.CeilToInt(MaxHealth);
        public int Charge => charge;
        public int Kills => kills;
        public int Total => total;
        public bool CanHeal => !healed && state.med>0 && health<MaxHealth;
        public string Supplies => reloadTime>0?"Lädt …":$"{magazine} / {rounds}";
        public string Technique => Techniques[state.RoleIndex];
        private readonly int[] cycle = {0,1,2,3,4,5};
        private int cursor=6;
        private int NextKind()
        {
            if(cursor==cycle.Length)
            {
                for(int i=cycle.Length-1;i>0;i--)
                {
                    int j=Random.Range(0,i+1);
                    (cycle[i],cycle[j])=(cycle[j],cycle[i]);
                }
                cursor=0;
            }
            return cycle[cursor++];
        }
        public bool paused, highCamera;
        public string Cue { get; private set; }
        public string Status => $"LP {Mathf.Max(0, Mathf.CeilToInt(health))}   Munition {magazine}/{rounds}{(reloadTime > 0 ? " (lädt)" : "")}   Gegner {kills}/{total}   Spezial {charge}%";
        private int Capacity => Magazines[state.RoleIndex] + state.levels[0] - 1;
        private float MaxHealth => 100 + state.Fortification + state.ExtraHP + (state.levels[2]-1)*10 + (state.RoleIndex == 4 ? 20 : 0);

        private readonly float[] recovery=new float[8];
        public float Remaining(int i)=>i>=0&&i<recovery.Length?recovery[i]:0;
        public bool Ready(int i)=>i>=0&&i<recovery.Length&&!paused && recovery[i]<=0 && (i!=5||CanHeal) && (i!=1||enemies.Count>0);
        public bool Use(int i)
        {
            if(!Ready(i))return false;
            switch(i)
            {
                case 0:Cue="Schild für 4 Sekunden";break;
                case 1:
                    for(int j=enemies.Count-1;j>=0;j--)Hit(enemies[j],10);
                    Cue="Energieimpuls";break;
                case 2:Cue="Störung für 5 Sekunden";break;
                case 3:charge=Mathf.Min(100,charge+20);Cue="Scan abgeschlossen";break;
                case 4:Cue="Fokus für 5 Sekunden";break;
                case 5:if(!Heal())return false;Cue="Verband angelegt";break;
                case 6:rounds+=20;Cue="Vorrat aufgefüllt";break;
                case 7:Cue="Sprint für 4 Sekunden";break;
            }
            recovery[i]=20;
            AegisCombatFx.Ability(i, world.Player.position);
            AegisAudio.Play(i == 5 ? AegisAudio.Sfx.Heal : AegisAudio.Sfx.Ability, .75f);
            return true;
        }

        static readonly Vector3 FollowOffset = new(.62f,1.86f,-3.22f);

        public Defense(World world, Campaign state)
        {
            this.world = world;
            this.state = state;
            world.Player.position = Vector3.zero;
            // Start the live mission and the graphics review at the same camera pose.
            world.Camera.transform.position = FollowOffset;
            world.Player.rotation = Quaternion.identity;
            world.ShowCharacter(state.active,true);
            FormTeam();
            charge=state.InitialCharge;
            health = MaxHealth;
            magazine = Capacity;
            rounds = 85 + state.ExtraReserve + (state.levels[0]-1)*15;
            total = remaining = Mathf.Min(8 + state.mission * 2, 26);
            spawn = .5f;
        }

        public int Tick(float delta, float movement, bool guard, bool precision, Vector2? aim)
        {
            if (paused) return 0;
            AegisCombatFx.SetRain(world.Player.position, state.weather == 1);
            AegisAudio.Ambience(state.weather == 1 ? "rain" : state.weather == 2 ? "wind" : "");
            AegisAudio.Steps(delta, Mathf.Abs(movement) > .1f, 0, guard ? .5f : .34f);
            float previous=health;
            Hurt=Mathf.Max(0,Hurt-delta);
            for(int i=0;i<8;i++)recovery[i]=Mathf.Max(0,recovery[i]-delta);
            if(recovery[7]>16)movement*=1.6f;
            precision|=recovery[4]>15;
            Vector3 position = world.Player.position;
            position.x = Mathf.Clamp(position.x + movement * (guard ? 1.6f : 4.7f) * delta, -4.4f, 4.4f);
            world.Player.position = position;
            world.Animate(Mathf.Abs(movement) > .01f, guard, true, delta);
            world.Strafe(movement);
            Vector3 cameraOffset = highCamera ? new(1.6f,4.3f,-6.8f) : precision ? new(.65f,1.8f,-2.05f) : FollowOffset;
            world.Camera.transform.position = Vector3.Lerp(world.Camera.transform.position, position + cameraOffset, 1-Mathf.Exp(-11*delta));
            world.Camera.transform.LookAt(position + new Vector3(.35f,1.1f,9));
            cooldown -= delta;
            if (reloadTime > 0)
            {
                reloadTime -= delta;
                if (reloadTime <= 0)
                {
                    int loaded = Mathf.Min(Capacity - magazine, rounds);
                    magazine += loaded;
                    rounds -= loaded;
                }
            }

            spawn -= delta;
            if (remaining > 0 && spawn <= 0 && enemies.Count < 7) Spawn();
            Enemy nearest = null;
            float closest = float.PositiveInfinity;
            foreach (Enemy enemy in enemies)
            {
                Transform target = enemy.body.transform;
                float gap = Vector3.Distance(target.position, position);
                if (gap < closest) { closest = gap; nearest = enemy; }
                Vector3 look = position - target.position;
                if (look.sqrMagnitude > .01f) target.rotation = Quaternion.LookRotation(look);
                enemy.phase += delta * (5 + enemy.speed);
                enemy.hit = Mathf.MoveTowards(enemy.hit, 0, delta * 7);
                Vector3 before = target.position;
                if (gap > 1.65f)
                {
                    Vector3 goal=position;
                    if(enemy.rig.Kind==5 && gap>4)
                        goal.x+=Mathf.Sin(enemy.phase*.34f)*Mathf.Min(gap,6);
                    float pace=enemy.rig.Kind==4&&gap<6?1.45f:1f;
                    Vector3 next=Vector3.MoveTowards(target.position, goal, pace*enemy.speed*delta*(recovery[2]>15?.42f:1f));
                    next.x=Mathf.Clamp(next.x,-4.55f,4.55f);
                    target.position=next;
                }
                else if(recovery[0]<=16)health -= delta * (guard ? 5 : 13) * enemy.attack;
                enemy.rig.Animate(delta,Vector3.Distance(target.position,before),enemy.hit,gap<=1.65f);
            }
            if(health<previous&&Hurt<=0)
            {
                Hurt=.34f;
                if(!state.mute)world.Audio.Play(2);
                AegisAudio.Play(AegisAudio.Sfx.Hurt, .8f);
                Rumble.Pulse(state.vibration,.9f,.24f,.17f);
            }
            if (cooldown <= 0 && reloadTime <= 0)
            {
                if (aim.HasValue) Fire(aim.Value);
                else if (state.automatic && nearest != null) Fire(world.Camera.WorldToScreenPoint(nearest.body.transform.position + Vector3.up));
            }
            if (health <= 0) return -1;
            SupportTick(delta,nearest!=null&&nearest.health>0?nearest:null);
            return remaining == 0 && enemies.Count == 0 ? 1 : 0;
        }

        private void Spawn()
        {
            bool boss = remaining==1 && state.mission%5==0;
            int kind = boss?2:NextKind();
            int profile = boss?3:kind==3?0:kind;
            var machine = new Machine(world.Root,kind,true);
            machine.Body.transform.position = new Vector3(Random.Range(-4.3f,4.3f), 0, Random.Range(19f,24f));
            float start = EnemyHealth[profile]+Mathf.Min(state.mission*2,40);
            enemies.Add(new Enemy {
                rig = machine, initialHealth = start,
                health = start,
                speed = EnemySpeed[profile] + Mathf.Min(state.mission*.06f,.9f),
                attack = EnemyAttack[profile], phase = Random.value * 6.28f
            });
            remaining--;
            spawn = Mathf.Max(.55f,1.65f-state.mission*.075f);
        }

        private void Fire(Vector2 aim)
        {
            if (magazine == 0) { AegisAudio.Play(AegisAudio.Sfx.EmptyClick, .7f); Reload(); return; }
            magazine--;
            AegisAudio.Play(state.RoleIndex == 2 || state.RoleIndex == 4 ? AegisAudio.Sfx.ShotHeavy : AegisAudio.Sfx.Shot, .9f);
            cooldown = state.RoleIndex == 0 ? .17f : .23f;
            world.FireKick();
            Physics.SyncTransforms();
            Ray ray = world.Camera.ScreenPointToRay(aim);
            bool struck = Physics.Raycast(ray, out RaycastHit hit, 52);
            AegisCombatFx.Shot(state.active, world.Player.position + Vector3.up * 1.25f,
                struck ? hit.point : ray.GetPoint(42), new Color(1f, .78f, .35f));
            if (!struck) return;
            Enemy enemy = enemies.Find(candidate => candidate.body == hit.collider.gameObject);
            if (enemy == null) return;
            Hit(enemy, Damage[state.RoleIndex] + (state.levels[0]-1)*3 + state.gear[state.active]*6 + Mathf.Min(state.xp/150, 15));
            charge = Mathf.Min(charge+14,100);
        }

        private void Hit(Enemy enemy, int amount,bool ally=false)
        {
            int value=state.Wears(3) ? Mathf.RoundToInt(amount*1.12f) : amount;
            enemy.health-=value;
            Record(enemy,value,ally);
            enemy.hit = 1;
            Vector3 spot = enemy.body.transform.position + Vector3.up * (Machine.Heights[enemy.rig.Kind] * .62f);
            if (enemy.health > 0) { AegisCombatFx.Impact(spot, new Color(1f, .55f, .25f)); AegisAudio.Play(AegisAudio.Sfx.Hit, .65f); return; }
            AegisCombatFx.Death(spot, new Color(1f, .45f, .2f));
            AegisGpu.Debris(enemy.body, (enemy.body.transform.position - world.Player.position).normalized * 2.2f);
            AegisAudio.Play(AegisAudio.Sfx.Kill, .8f);
            enemies.Remove(enemy);
            enemy.body.SetActive(false);
            Object.Destroy(enemy.body);
            kills++;
        }

        public void Reload()
        {
            if (reloadTime <= 0 && rounds > 0 && magazine < Capacity)
            {
                reloadTime = state.RoleIndex == 3 ? .8f : 1.15f;
                AegisAudio.Play(AegisAudio.Sfx.Reload, .8f);
            }
        }

        public bool Heal()
        {
            if (healed || state.med < 1 || health >= MaxHealth) return false;
            healed = true;
            state.med--;
            AegisCombatFx.Ability(5, world.Player.position);
            health = Mathf.Min(MaxHealth, health + 30 + (state.levels[1]-1)*8 + (state.RoleIndex == 1 ? 15 : 0));
            return true;
        }

        public void Special()
        {
            if (charge < 100 || enemies.Count == 0) return;
            charge = 0;
            Cue = Techniques[state.RoleIndex];
            AegisCombatFx.Special(world.Player.position);
            AegisAudio.Play(AegisAudio.Sfx.Special, .95f);
            for (int i = enemies.Count-1; i >= 0; i--) Hit(enemies[i], 58 + state.gear[state.active]*4);
            if (state.squad[1]) health = Mathf.Min(MaxHealth, health+18);
            world.FireKick();
        }

        public void Switch(int index)
        {
            if (index == state.active || !state.squad[index]) return;
            state.active = index;
            rounds += Mathf.Max(0, magazine-Capacity);
            magazine = Mathf.Min(magazine, Capacity);
            health = Mathf.Min(health, MaxHealth);
            world.ShowCharacter(index,true);
            FormTeam();
        }

        public void Clear()
        {
            AegisCombatFx.SetRain(Vector3.zero, false);
            AegisAudio.Ambience("");
            ClearTeam();
            Rumble.Stop();
            foreach (Enemy enemy in enemies)
            {
                if (!enemy.body) continue;
                enemy.body.SetActive(false);
                Object.Destroy(enemy.body);
            }
            enemies.Clear();
        }
    }
}
