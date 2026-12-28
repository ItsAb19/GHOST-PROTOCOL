using UnityEngine;

// Mesh-space joints. Each transform maps its rest pivot to the animated joint.
// The same bind pose is used by the upright gate grip and the running rig.
public sealed class Patient17Rig
{
    public const int Hip=0, Chest=1, Skull=2, Jaw=3;
    public const int UpperArm=4, Forearm=5, Hand=6, Thigh=7, Shin=8, Hock=9, Foot=10;
    public const int SideCount=7, JointCount=18;
    static readonly string[] Names={
        "Pelvis","Ribcage","Skull","Mandible",
        "Upper arm L","Forearm L","Paw L","Thigh L","Shin L","Hock L","Pad L",
        "Upper arm R","Forearm R","Paw R","Thigh R","Shin R","Hock R","Pad R"
    };
    static readonly Vector3 Pelvis=new(0,1.045f,-.069f);
    static readonly Vector3 Shoulders=new(0,2.003f,.096f);
    static readonly Vector3 Atlas=new(.006f,2.1855f,.419f);
    static readonly Vector3 Hinge=new(0,2.04f,.479f);
    const float CycleLength=3.12f, Contact=.255f;
    static readonly float[] Contacts={0,.105f,.493f,.605f};
    readonly Transform[] joints=new Transform[JointCount];
    readonly AudioSource voice;
    readonly bool atGate;
    float cycle, gait, lower, jaw, tilt;
    bool howling;

    internal Patient17Rig(Transform root,Mesh mesh,Material material,bool gate)
    {
        atGate=gate;
        for(int i=0;i<JointCount;i++){
            joints[i]=new GameObject(Names[i]).transform;
            joints[i].SetParent(root,false);
        }
        var renderer=root.gameObject.AddComponent<SkinnedMeshRenderer>();
        renderer.sharedMesh=mesh;
        renderer.sharedMaterial=material;
        renderer.rootBone=root;
        renderer.bones=joints;
        renderer.quality=SkinQuality.Bone4;
        renderer.localBounds=mesh.bounds;
        // Keep playback separate from paw impacts and metal rattles.
        voice=new GameObject("Patient 17 voice").AddComponent<AudioSource>();
        voice.transform.SetParent(joints[Skull],false);
        voice.transform.localPosition=new Vector3(0,1.99f,.656f);
        voice.playOnAwake=false;
        voice.spatialBlend=.93f;
        voice.dopplerLevel=0;
        voice.minDistance=gate?3.5f:5f;
        Tick();
    }

    internal void Call(AudioClip clip,float volume,bool isHowl=true)
    {
        voice.Stop();
        howling=isHowl;
        voice.clip=clip;
        voice.volume=Mathf.Clamp01(volume);
        if(clip)voice.Play();
    }

    static float Ease(float start,float end,float t) =>
        Mathf.SmoothStep(0,1,Mathf.InverseLerp(start,end,t));

    void VocalPose()
    {
        float opening=0, raise=0;
        if(voice.isPlaying && voice.clip){
            // Use the sample clock so the mouth also follows a delayed start or interruption.
            float t=(float)voice.timeSamples/Mathf.Max(1,voice.clip.samples);
            if(howling){
                float swell=Ease(.026f,.18f,t)*(1-Ease(.75f,.972f,t));
                opening=Ease(0,.05f,t)*.36f*(1-Ease(.73f,.93f,t))
                    +swell*(.605f+.035f*Mathf.Sin(t*37));
                raise=swell;
            }else{
                opening=Ease(0,.065f,t)*(1-Ease(.63f,.99f,t))*(.56f+.12f*Mathf.Sin(t*25));
            }
        }
        jaw=Mathf.MoveTowards(jaw,opening,Time.deltaTime*9);
        tilt=Mathf.MoveTowards(tilt,raise,Time.deltaTime*5);
    }

    // The intro drops into a crouch before control returns. Retries go straight into it.
    internal void Crouch(float amount){lower=Mathf.Clamp01(amount);}
    internal Vector3 Eyes => joints[Skull].TransformPoint(-.005f,2.125f,.614f);
    internal Vector3 Mouth => Vector3.Lerp(
        joints[Skull].TransformPoint(0,1.929f,.736f),
        joints[Jaw].TransformPoint(0,1.822f,.689f),.42f);

    float coil, leap, pinned, lunge, biteOpen, vault;
    internal void Vault(float height){vault=height;}
    internal void Halt(){gait=0;lower=1;vault=0;}

    internal void Pounce(float compress,float airborne,float pin,float strike,float gape)
    {
        coil=compress;
        leap=airborne;
        pinned=pin;
        lunge=strike;
        biteOpen=gape;
    }

    internal void Advance(float distance,AudioSource steps,AudioClip sound,float volume)
    {
        float dt=Time.deltaTime;
        float speed=distance/Mathf.Max(dt,.0001f);
        gait=Mathf.MoveTowards(gait,Mathf.Clamp01(speed/4),dt*9);
        lower=Mathf.MoveTowards(lower,speed>.1f?1:0,dt*3.7f);
        float next=cycle+distance/CycleLength;
        if(steps && sound && distance>0 && vault<.05f){
            for(int i=0;i<Contacts.Length;i++){
                float beat=Contacts[i];
                if(Mathf.FloorToInt(next-beat)>Mathf.FloorToInt(cycle-beat))
                    steps.PlayOneShot(sound,volume*(i%2==0?.79f:.46f));
            }
        }
        cycle=Mathf.Repeat(next,1);
    }

    void Bone(int i,Vector3 rest,Vector3 target,Quaternion turn)
    {
        joints[i].SetLocalPositionAndRotation(target-turn*rest,turn);
    }

    void Link(int index,Vector3 a,Vector3 b,Vector3 start,Vector3 end)
    {
        Quaternion rotation=Quaternion.FromToRotation(b-a,end-start);
        Bone(index,a,Vector3.Lerp(a,start,lower),Quaternion.Slerp(Quaternion.identity,rotation,lower));
    }

    // Bend towards the pole. Fore elbows point back, hind knees forward.
    static Vector3 Bend(Vector3 a,Vector3 b,float upper,float lowerLength,Vector3 pole)
    {
        Vector3 line=b-a;
        float reach=Mathf.Max(.001f,line.magnitude);
        Vector3 axis=line/reach;
        float along=Mathf.Clamp((reach*reach+upper*upper-lowerLength*lowerLength)/(2*reach),0,upper);
        float height=Mathf.Sqrt(Mathf.Max(0,upper*upper-along*along));
        return a+axis*along+Vector3.ProjectOnPlane(pole,axis).normalized*height;
    }

    // During contact the paw travels backwards exactly as far as the root moves.
    // The flight arc recovers that distance and clears the ground.
    Vector3 Step(int contact,float lift,float side)
    {
        float t=Mathf.Repeat(cycle-Contacts[contact],1);
        float flight=Mathf.Clamp01((t-Contact)/(1-Contact));
        float arc=Mathf.Sin(flight*Mathf.PI);
        // Round off the end of each swing without changing the grounded interval.
        float recovery=Mathf.SmoothStep(0,1,flight);
        float z=(Contact*.5f-t+recovery)*CycleLength;
        return gait*(1-vault)*new Vector3(side*.035f*arc,lift*arc*arc,z);
    }

    void Paws(int side,Vector3 pelvis,Vector3 chest)
    {
        int k=side>0?SideCount:0;
        int lead=side>0?1:0;
        var sh=new Vector3(side*.322f,2.003f-side*.0155f,.096f);
        var el=new Vector3(side*.465f,1.545f+side*.018f,.0175f);
        var wr=new Vector3(side*.554f,1.06f+side*.019f,.235f);
        Vector3 fore=Step(lead,.29f,side);
        var shoulder=chest+new Vector3(side*.305f,0,fore.z*.19f);
        var wrist=new Vector3(side*.339f,.2597f,.258f)+fore;
        // Sweep both paws forward, then brace on either side of the player.
        wrist+=new Vector3(side*(-.083f*leap+.038f*pinned),.735f*leap,.994f*leap+.477f*pinned-.085f*coil);
        wrist+=new Vector3(side*.018f,.321f,.295f)*vault;
        var elbow=Bend(shoulder,wrist,Vector3.Distance(sh,el),Vector3.Distance(el,wr),
            new Vector3(side*.26f,0,-1));
        Link(UpperArm+k,sh,el,shoulder,elbow);
        Link(Forearm+k,el,wr,elbow,wrist);
        var paw=Quaternion.Euler(-59+fore.y*44-32*leap-17*vault,0,0)*Quaternion.Euler(0,-side*80,0);
        Bone(Hand+k,wr,Vector3.Lerp(wr,wrist,lower),Quaternion.Slerp(Quaternion.identity,paw,lower));

        float x=.262f+.019f*side;
        var hip=new Vector3(.119f*side,1.045f,-.069f);
        var knee=new Vector3(.212f*side,.675f,.136f-.0793f*side);
        var hock=new Vector3(x*side,.352f,-.156f-.10f*side);
        var pad=new Vector3((x+.016f)*side,.059f,.014f-.0854f*side);
        var hind=Step(2+lead,.257f,side);
        var hipAt=pelvis+new Vector3(side*.145f,0,hind.z*.155f);
        var padAt=new Vector3(side*.239f,.059f,-.509f)+hind;
        padAt+=new Vector3(0,.178f*leap,-.393f*leap+.104f*coil);
        padAt+=new Vector3(0,.284f,-.182f)*vault;
        var ankle=padAt+new Vector3(0,.298f-.13f*hind.y,-.154f-.205f*hind.z);
        var kneeAt=Bend(hipAt,ankle,Vector3.Distance(hip,knee),Vector3.Distance(knee,hock),
            new Vector3(side*.22f,0,1));
        Link(Thigh+k,hip,knee,hipAt,kneeAt);
        Link(Shin+k,knee,hock,kneeAt,ankle);
        Link(Hock+k,hock,pad,ankle,padAt);
        Bone(Foot+k,pad,Vector3.Lerp(pad,padAt,lower),Quaternion.Euler(hind.y*lower*55,0,0));
    }

    internal void Tick()
    {
        if(!voice)return;
        VocalPose();
        float phase=(cycle-.18f)*2*Mathf.PI;
        float roll=Mathf.Cos(phase)*gait;
        var pelvis=new Vector3(0,.892f+.057f*roll,-.574f+.051f*gait*Mathf.Sin(phase));
        var chest=new Vector3(.026f*gait*Mathf.Sin(phase),1.096f-.067f*roll,.356f);
        pelvis+=new Vector3(0,-.263f*coil-.078f*pinned,-.079f*coil);
        chest+=new Vector3(0,-.259f*coil+.129f*leap-.168f*pinned-.095f*lunge,.144f*leap+.073f*lunge);
        Bone(Hip,Pelvis,Vector3.Lerp(Pelvis,pelvis,lower),Quaternion.Euler((64-7*roll)*lower,0,0));
        Bone(Chest,Shoulders,Vector3.Lerp(Shoulders,chest,lower),Quaternion.Euler((69+5*roll)*lower,0,0));
        Paws(-1,pelvis,chest);
        Paws(1,pelvis,chest);
        var neck=Vector3.Lerp(Atlas,chest+new Vector3(0,.08f,.228f),lower);
        float pitch=lower*(7-3*roll)-tilt*(atGate?11:17)-5*leap+14*pinned+8*lunge;
        var rotation=Quaternion.Euler(pitch,0,-6*pinned+14*lunge);
        Bone(Skull,Atlas,neck,rotation);
        var pivot=neck+rotation*(Hinge-Atlas);
        Bone(Jaw,Hinge,pivot,rotation*Quaternion.Euler(-10+Mathf.Max(29*jaw,38*biteOpen)-6*lunge*(1-biteOpen),0,0));
    }
}
