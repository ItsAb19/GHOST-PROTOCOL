using System;
using System.Collections.Generic;

[Serializable]
public class TheatreSettings {
    public bool enabled=true;
    public float noiseSensitivity=1.55f;
    public float crouchNoise=2, walkNoise=8, runNoise=25, drawerNoise=5, cabinetNoise=20,
        wrongNoise=20, dropNoise=40, wrongInstrument=50, machineNoise=33, distractionNoise=36;
    public float suspicious=25, investigate=50, aggressive=75, decay=6, hearingRange=11, huntSeconds=4;
    public float cautiousSpeed=1.12f, aggressiveSpeed=2.1f, chargeSpeed=3.65f, crouchSpeed=1.35f;
    public float safeWidth=.24f, drawerSeconds=3.3f, cabinetSeconds=1.8f, trayTolerance=.19f, tutorialSeconds=10;
}
public sealed class TheatreRules {
    public readonly TheatreSettings cfg;
    public TheatreRules(TheatreSettings c){cfg=c;}
    public float level,quiet,hunt,age,lastX,lastZ;
    public int State=>hunt>0?4:level>=cfg.aggressive?3:level>=cfg.investigate?2:level>=cfg.suspicious?1:0;
    public bool Hear(float x,float z,float volume,float distance){
        float gain=Math.Max(0,1-distance/Math.Max(1,cfg.hearingRange));
        if(volume*gain<1.6f)return false;
        quiet=0;lastX=x;lastZ=z;
        level=Math.Min(age<cfg.tutorialSeconds?69:100,level+volume*gain*(volume<=cfg.crouchNoise?1:Math.Max(1,cfg.noiseSensitivity)));
        if(level>=100)hunt=Math.Max(1,cfg.huntSeconds);
        return true;
    }
    public void Tick(float dt){
        quiet+=dt;age+=dt;hunt=Math.Max(0,hunt-dt);
        if(quiet>.85f)level=Math.Max(0,level-dt*Math.Max(.5f,cfg.decay));
    }
    public int collected,codeIndex,wireIndex,cursor,trayCount;
    public int[] digits=new int[3];
    public int[] wires={-1,-1,-1};
    public float opening,drawer,trayX,trayY;
    public bool unlocked,holding;
    public bool Complete(int station)=> (collected & Mask(station))==Mask(station);
    public static int Mask(int station)=>new[]{1,2,16,12}[station];
    public void Finish(int station){collected|=Mask(station);}
    public bool CheckCode()=>unlocked=digits[0]==7 && digits[1]==2 && digits[2]==4;
    public bool Connect(){
        if(wireIndex>=3 || cursor!=new[]{2,0,1}[wireIndex])return false;
        wires[wireIndex++]=cursor;return true;
    }
    public float Centre=>.53f+.23f*(float)Math.Sin(age*1.36f);
    public bool Pull(float y,float dt){
        if(y<=.09f)return true;
        bool safe=Math.Abs(y-Centre)<=Math.Max(.07f,cfg.safeWidth);
        if(safe)drawer=Math.Min(1,drawer+dt/Math.Max(.4f,cfg.drawerSeconds));
        return safe;
    }
    public float Target=>trayCount==1?-.6f:.6f;
    public bool Lift(float x,float y,float dt){
        float nx=trayX+x*dt*1.18f,ny=trayY+y*dt;
        if(Math.Abs(ny)>.55f || Math.Abs(nx)>.93f || (Math.Abs(nx)>.17f && Math.Abs(nx)<.41f && Math.Abs(ny)<.16f))return false;
        trayX=nx;trayY=ny;return true;
    }
    public bool Place(){
        bool hit=Math.Abs(trayX-Target)<Math.Max(.09f,cfg.trayTolerance) && Math.Abs(trayY)<.17f;
        holding=false;trayX=trayY=0;
        if(hit)trayCount++;
        return hit;
    }
}
// Flood fill follows only cells connected to the starting position. A blocked
// sound source (such as a drawer) resolves to the closest reachable cell.
public sealed class TheatreGrid {
    readonly int w,h;
    public readonly bool[] blocked;
    public TheatreGrid(int width,int height){w=width;h=height;blocked=new bool[w*h];}
    int D(int a,int b){int x=a%w-b%w,y=a/w-b/w;return x*x+y*y;}
    public List<int> Route(int start,int target){
        var prev=new int[w*h];Array.Fill(prev,-1);
        var q=new Queue<int>();int best=start;prev[start]=start;q.Enqueue(start);
        while(q.Count>0){
            int i=q.Dequeue();if(D(i,target)<D(best,target))best=i;
            if(i==target)break;
            void Visit(int j){
                if(j>=0 && j<w*h && !blocked[j] && prev[j]<0){prev[j]=i;q.Enqueue(j);}
            }
            if(i%w>0)Visit(i-1);if(i%w<w-1)Visit(i+1);Visit(i-w);Visit(i+w);
        }
        var path=new List<int>();for(int i=best;i!=start;i=prev[i])path.Add(i);
        path.Reverse();return path;
    }
}
