using System;
namespace DeadWorld
{
    // One slot per approach. A slot stays occupied until the machine is removed.
    internal sealed class GateRun
    {
        static readonly int[] Sizes={4,5,6};
        public int Wave { get; private set; }=1;
        public float Pause { get; private set; }
        public float Integrity { get; private set; }=100;
        public int Total => Sizes[0]+Sizes[1]+Sizes[2];
        public bool Won => Wave==Sizes.Length && left==0 && occupied==0 && Integrity>0;
        int occupied, next, left=Sizes[0];
        float delay=.5f;

        public int Advance(float seconds,out bool finalUnit)
        {
            finalUnit=false;
            if(Integrity<=0 || Won)return -1;
            if(Pause>0)
            {
                Pause=Math.Max(0,Pause-seconds);
                if(Pause>0)return -1;
                left=Sizes[Wave++];
                delay=0;
            }
            delay-=seconds;
            if(left==0 || delay>0)return -1;
            for(int i=0;i<4;i++)
            {
                int lane=(next+i)%4;
                if((occupied & (1<<lane))!=0)continue;
                occupied|=1<<lane;
                next=(lane+1)%4;
                delay=1.7f-.23f*Wave;
                left--;
                finalUnit=Wave==Sizes.Length && left==0;
                return lane;
            }
            return -1;
        }
        public bool Release(int lane)
        {
            if(lane<0 || lane>=4 || (occupied & (1<<lane))==0)
                throw new InvalidOperationException("Torposition nicht belegt");
            occupied &= ~(1<<lane);
            if(left!=0 || occupied!=0 || Wave==Sizes.Length || Integrity<=0)return false;
            Pause=5;
            return true;
        }
        public void Damage(float seconds,float severity)
        {
            Integrity=Math.Max(0,Integrity-seconds*(2.5f+.6f*Wave)*severity);
        }
    }
}
