using UnityEngine;
using AegisWorld;

namespace DeadWorld
{
    internal sealed partial class Defense
    {
        public struct HitLabel { public Vector3 spot; public string text; public float life; public bool kill,ally; }
        public readonly HitLabel[] Numbers=new HitLabel[24];
        public readonly Transform[] Friends=new Transform[3];
        public readonly int[] FriendIds={-1,-1,-1};
        
        private int write, helper;
        private float helpIn=2.8f;
        public float Hurt {get; private set;}
        private void Record(Enemy enemy,int value,bool ally)
        {
            bool kill=enemy.health<=0;
            Numbers[write++%Numbers.Length]=new HitLabel{
                spot=enemy.body.transform.position+Vector3.up*(Machine.Heights[enemy.rig.Kind]*.61f),
                text=(ally?"TEAM  ":"")+value+(kill?"  KO":""),life=.72f,kill=kill,ally=ally};
            if(!ally&&!state.mute)world.Audio.Play(kill?1:0);
            if(!ally)Rumble.Pulse(state.vibration,kill?.72f:.15f,kill?.92f:.53f,kill?.13f:.055f);
        }
        private void ClearTeam()
        {
            for(int i=0;i<3;i++)
            {
                if(Friends[i]){Friends[i].gameObject.SetActive(false);Object.Destroy(Friends[i].gameObject);}
                Friends[i]=null;FriendIds[i]=-1;
            }
        }
        private void FormTeam()
        {
            ClearTeam();
            for(int i=0;i<3;i++)
            {
                int id=state.Support(i);
                if(id<0)break;
                var parent=Friends[i]=new GameObject(Campaign.Team[id]).transform;
                FriendIds[i]=id;
                parent.SetParent(world.Root,false);
                parent.position=new Vector3(i==0?-4.6f:i==1?4.6f:-3.12f,-Actors.BootOffset(id),1.72f);
                var ally=Actors.Create(parent,id,0,state.accents[id],state.builds[id],state.muscle[id]);
                if(!ally)continue;
                var motion=ally.GetComponentInChildren<Animation>();
                Actors.Play(motion,"Bereit",true);
                string key=Actors.Clip(motion,"Bereit");
                if(key!=null)motion[key].normalizedTime=i*.29f;
            }
        }
        private void SupportTick(float dt,Enemy target)
        {
            for(int i=0;i<Numbers.Length;i++)Numbers[i].life-=dt;
            if(target==null || !Friends[0])return;
            int count=0;
            for(int i=0;i<3&&Friends[i];i++)
            {
                count++;
                Vector3 diff=target.body.transform.position-Friends[i].position;
                diff.y=0;diff.z=Mathf.Max(1,diff.z);
                Friends[i].rotation=Quaternion.Slerp(Friends[i].rotation,Quaternion.LookRotation(diff),1-Mathf.Exp(-dt*5));
            }
            helpIn-=dt;
            if(helpIn>0)return;
            int slot=helper++%count;
            int member=FriendIds[slot];
            Cue=Campaign.Team[member]+" unterstützt dich";
            AegisCombatFx.Shot(member, Friends[slot] ? Friends[slot].position + Vector3.up * 1.25f : target.body.transform.position,
                target.body.transform.position + Vector3.up * (Machine.Heights[target.rig.Kind] * .62f),
                new Color(.45f, .9f, 1f));
            AegisAudio.Play(AegisAudio.Sfx.TeamShot, .45f);
            Hit(target,6+state.gear[member]*2,true);
            helpIn=4.5f/count;
        }
    }
}
