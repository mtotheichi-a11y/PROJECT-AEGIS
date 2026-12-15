using System;
using DeadWorld;
static class GateCheck
{
    static void Check(bool success){if(!success)throw new Exception("Test fehlgeschlagen");}
    static void Main()
    {
        var rng=new Random(240);
        for(int test=0;test<300;test++)
        {
            var run=new GateRun();
            var alive=new bool[4];
            var counts=new int[3];
            int boss=0,stops=0;
            for(int i=0;i<50000&&!run.Won;i++)
            {
                var old=run.Pause;
                int lane=run.Advance(1f/(30+test%115),out bool final);
                if(lane>=0)
                {
                    Check(!alive[lane] && run.Pause==0);
                    alive[lane]=true;
                    counts[run.Wave-1]++;
                    if(final){Check(run.Wave==3 && counts[2]==6);boss++;}
                }
                else Check(!final);
                if(old>.04f)Check(lane<0);
                int victim=rng.Next(4);
                if(alive[victim] && rng.Next(50)==0)
                {
                    alive[victim]=false;
                    if(run.Release(victim)){Check(run.Pause==5);stops++;}
                }
            }
            Check(run.Won&&counts[0]==4&&counts[1]==5&&counts[2]==6&&boss==1&&stops==2);
        }
        var lost=new GateRun();
        lost.Damage(60,1);
        Check(lost.Integrity==0&&!lost.Won&&lost.Advance(1,out _)<0);
        Console.WriteLine("PASS 300 rounds, 4500 spawns, lane occupancy, breaks, last unit, victory and loss");
    }
}
