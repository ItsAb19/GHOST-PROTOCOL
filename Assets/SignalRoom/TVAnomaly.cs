using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using GhostSignal;
using Change = GhostSignal.RoomSignal.Change;
using V = UnityEngine.Vector3;

[DefaultExecutionOrder(-90)]
public sealed class TVAnomaly : MonoBehaviour
{
    public Transform office, television, entry;
    public Transform feedTemplate;
    public DoubleDoor reward;
    public Shader tubeShader, surfaceShader;
    public AudioClip buzz, click, knock, glass, scrape, joint, breath, step, scream;
    public bool Solved => mode == Mode.Cleared;
    enum Mode { Idle, Study, Snow, Count, Behind, Escape, Dead, Cleared }
    Mode mode;
    static bool cleared;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void NewRun() => cleared=false;

    readonly List<Change> changes=new();
    readonly int[] lastMask=new int[3];
    static readonly int[] study={15,12,8}, min={1,2,3}, max={2,3,5};
    static readonly Change[][] pools={
        new[]{Change.Mug,Change.Armchair,Change.Shelf,Change.Drawer},
        new[]{Change.Mug,Change.Armchair,Change.Shelf,Change.Drawer,Change.Paper,Change.Door},
        new[]{Change.Mug,Change.Armchair,Change.Shelf,Change.Drawer,Change.Paper,Change.Door,Change.Handle,Change.Antenna,Change.Face}
    };
    int round,dial;
    float elapsed, press, doorAngle;
    bool entryOpen, focused, near, atDoor, atReward, wasEnabled, hideBody;
    SignalArt art;
    RoomSignal feed;
    Receiver actor;
    Material tube;
    Transform knob, lens;
    Camera cam;
    PlayerMovement player;
    Renderer playerBody;
    Quaternion closed,oldRotation;
    V screen,oldPosition;
    float oldFov,oldNear;
    AudioSource hum,effects;
    Light glow;
    GameObject visuals;
    bool Interact => Gamepad.current?.buttonWest.wasPressedThisFrame==true;
    CharacterController capsule;
    V doorway;
    float originalRadius;
    bool passing;

    // Leave room for the controller skin between the jamb and the open door handle.
    void UpdateClearance(V position)
    {
        var d=position-doorway;
        float margin=passing ? .2f : 0;
        bool inside=Mathf.Abs(d.x)<.85f+margin && Mathf.Abs(d.y)<1f
            && d.z> -1.55f-margin && d.z<.82f+margin;
        if(!inside){RestoreClearance();return;}
        if(passing || capsule.radius<=.4f)return;
        originalRadius=capsule.radius;
        capsule.radius=.4f;
        passing=true;
    }

    void RestoreClearance()
    {
        if(passing && capsule) capsule.radius=originalRadius;
        passing=false;
    }

    void Awake()
    {
        // Only this instance is gated. An ordinary corridor key cannot bypass it.
        if(reward) reward.enabled=cleared;
    }
    void Start()
    {
        player=FindFirstObjectByType<PlayerMovement>();
        if(!player || !office || !television || !entry || !reward || !tubeShader || !surfaceShader)
        {
            Debug.LogError("TV anomaly references are missing.",this);
            enabled=false;return;
        }
        cam=player.GetComponentInChildren<Camera>();
        lens=cam.transform;
        playerBody=player.GetComponent<Renderer>();
        closed=entry.rotation;
        capsule=player.GetComponent<CharacterController>();
        doorway=entry.position+V.down*.88f+V.left*.53f;
        art=new SignalArt(surfaceShader);
        visuals=new GameObject("Office A • signal effects");
        var parent=visuals.transform;
        screen=television.position+new V(-.085f,.311f,-.201f);
        tube=art.Own(new Material(tubeShader));
        art.Shape(parent,"CRT",PrimitiveType.Quad,tube,screen,new V(.518f,.397f,1));
        var plastic=art.Paint(new Color(.23f,.21f,.18f));
        knob=art.Shape(parent,"Tuning dial",PrimitiveType.Cylinder,plastic,
            television.position+new V(.338f,.245f,-.209f),new V(.051f,.011f,.051f));
        knob.localRotation=Quaternion.Euler(90,0,0);
        art.Shape(knob,"Ivory index",PrimitiveType.Cube,art.Paint(new Color(.88f,.76f,.52f)),
            new V(0,-1.05f,-.24f),new V(.095f,.15f,.41f));
        glow=SignalArt.Node(parent,"Phosphor spill",screen+V.back*.35f).gameObject.AddComponent<Light>();
        glow.color=new Color(.6f,.88f,.78f);
        glow.range=1.6f;glow.intensity=.45f;
        hum=glow.gameObject.AddComponent<AudioSource>();
        effects=glow.gameObject.AddComponent<AudioSource>();
        foreach(var src in new[]{hum,effects}) {src.playOnAwake=false;src.spatialBlend=.8f;src.maxDistance=8;}
        hum.loop=true;hum.clip=buzz;
        mode=cleared?Mode.Cleared:Mode.Idle;
        tube.SetFloat("_Static",1);
    }

    void Prepare()
    {
        if(feed!=null)return;
        feed=new RoomSignal(feedTemplate ? feedTemplate : office,art);
        actor=new Receiver(art,visuals.transform,screen);
        tube.mainTexture=feed.picture;
        feed.Capture();
        tube.SetFloat("_Static",0);
    }

    void Focus()
    {
        oldPosition=lens.localPosition;oldRotation=lens.localRotation;
        oldNear=cam.nearClipPlane;oldFov=cam.fieldOfView;
        wasEnabled=player.enabled;player.enabled=false;
        hideBody=playerBody && playerBody.enabled;
        if(hideBody) playerBody.enabled=false;
        focused=true;
        cam.nearClipPlane=.025f;
        Begin();
    }

    void Restore()
    {
        if(!focused)return;
        if(cam){lens.SetLocalPositionAndRotation(oldPosition,oldRotation);cam.fieldOfView=oldFov;cam.nearClipPlane=oldNear;}
        if(player)player.enabled=wasEnabled;
        if(hideBody && playerBody)playerBody.enabled=true;
        focused=false;
    }

    void Begin()
    {
        effects.Stop();actor.Hide();
        round=0;
        tube.SetFloat("_Broken",0);
        Study();
    }

    void Study()
    {
        mode=Mode.Study;
        elapsed=0;dial=0;
        var choices=new List<Change>(pools[round]);
        int count=Random.Range(min[round],max[round]+1);
        int mask=0;
        changes.Clear();
        for(int i=0;i<count;i++)
        {
            int index=Random.Range(0,choices.Count);
            var item=choices[index];choices.RemoveAt(index);
            changes.Add(item);mask|=1<<(int)item;
        }
        if(mask==lastMask[round])
        {
            mask^=1<<(int)changes[0];
            changes[0]=choices[Random.Range(0,choices.Count)];
            mask|=1<<(int)changes[0];
        }
        lastMask[round]=mask;
        feed.Capture();
        tube.SetFloat("_Static",0);
        hum.volume=.075f;if(buzz)hum.Play();
    }

    void Confirm()
    {
        press=.14f;
        if(dial!=changes.Count)
        {
            hum.Stop();effects.Stop();
            actor.Behind(player.transform.position,feed.offset,feed.offset+new V(-9.16f,3.44f,-13.45f));
            feed.Capture(null,player.transform);
            actor.Hide();
            mode=Mode.Behind;elapsed=0;
            return;
        }
        Cue(click,.65f);
        if(++round<3){Study();return;}
        mode=Mode.Cleared;elapsed=0;
        cleared=true;reward.enabled=true;
        WardProgress.AwardKey("signal");
        hum.Stop();feed.Capture();Restore();
    }

    void Cue(AudioClip clip,float volume=1){if(clip)effects.PlayOneShot(clip,volume);}
    bool Crossed(float time)=>elapsed>=time && elapsed-Time.deltaTime<time;

    void Update()
    {
        if(Time.timeScale<=0 || !player)return;
        V p=player.transform.position;
        float dt=Time.deltaTime;
        elapsed+=dt;
        press=Mathf.Max(0,press-dt);
        atDoor=!entryOpen && V.Distance(p,doorway)<2.1f;
        atReward=!cleared && V.Distance(p,reward.transform.position)<3;
        near=p.z<screen.z-.45f && p.z>screen.z-2.36f && Mathf.Abs(p.x-screen.x)<1.05f
            && Mathf.Abs(p.y-screen.y)<1.15f;
        if(!focused && atDoor && Interact)entryOpen=true;
        if(entryOpen && doorAngle<94)
        {
            doorAngle=Mathf.MoveTowards(doorAngle,94,dt*110);
            entry.rotation=Quaternion.AngleAxis(-doorAngle,V.up)*closed;
        }
        if(doorAngle>=70f)UpdateClearance(p);
        if(V.Distance(p,screen)<6.5f)Prepare();
        if(mode==Mode.Idle)
        {
            if(near && Interact && !atDoor)Focus();
            return;
        }
        if(!focused)return;
        var pad=Gamepad.current;
        switch(mode)
        {
            case Mode.Study:
                if(elapsed>=study[round]){
                    elapsed=0;mode=Mode.Snow;
                    tube.SetFloat("_Static",1);hum.volume=.48f;
                }
                break;
            case Mode.Snow:
                if(elapsed>=.72f){
                    feed.Capture(changes);tube.SetFloat("_Static",0);
                    mode=Mode.Count;elapsed=0;hum.volume=.075f;
                }
                break;
            case Mode.Count:
                if(pad==null)break;
                int turn=(pad.dpad.right.wasPressedThisFrame?1:0)-(pad.dpad.left.wasPressedThisFrame?1:0);
                if(turn!=0){dial=(dial+turn+6)%6;Cue(click,.45f);}
                if(Interact)Confirm();
                break;
            case Mode.Behind:
                if(Crossed(.81f)||Crossed(1.34f))Cue(knock,.83f);
                if(elapsed>=1.95f)
                {
                    mode=Mode.Escape;elapsed=0;
                    tube.SetFloat("_Broken",1);Cue(glass);
                    actor.Emerge(0,player.transform.position);
                }
                break;
            case Mode.Escape:
                if(Crossed(.21f))Cue(scrape,.8f);
                if(Crossed(1.7f)||Crossed(2.17f))Cue(joint);
                if(Crossed(3.2f))Cue(breath);
                if(Crossed(4.76f)||Crossed(5.04f)||Crossed(5.31f))Cue(step);
                if(Crossed(5.10f))Cue(scream);
                actor.Emerge(elapsed,AttackTarget());
                if(elapsed>=5.67f){mode=Mode.Dead;elapsed=0;}
                break;
            case Mode.Dead:
                if(elapsed>.45f && pad!=null && pad.dpad.down.wasPressedThisFrame)Begin();
                break;
        }
    }

    V AttackTarget()
    {
        V end=player.transform.TransformPoint(oldPosition);
        end.z=Mathf.Min(end.z,screen.z-2.27f);
        return end;
    }

    void LateUpdate()
    {
        if(!knob)return;
        knob.localRotation=Quaternion.Euler(0,0,-dial*60)*Quaternion.Euler(90,0,0);
        knob.position=television.position+new V(.338f,.245f,-.209f+.009f*press/.14f);
        if(!focused)return;
        bool broken=mode==Mode.Escape || mode==Mode.Dead;
        float pull=broken?Mathf.SmoothStep(0,1,Mathf.Clamp01(elapsed/.84f)):0;
        V close=screen+new V(.042f,0,-.567f);
        V end=AttackTarget();
        if(mode==Mode.Dead)pull=1;
        lens.position=V.Lerp(close,end,pull);
        float rise=Mathf.SmoothStep(0,1,Mathf.InverseLerp(3.65f,4.88f,elapsed));
        var aim=V.Lerp(close+V.forward,screen+V.up*(.09f+rise*1.22f),pull);
        if(broken) aim=V.Lerp(aim,end+new V(0,0,.55f),Mathf.InverseLerp(4.7f,5.45f,elapsed));
        lens.rotation=Quaternion.LookRotation(aim-lens.position);
        cam.fieldOfView=Mathf.Lerp(Mathf.Max(49,2*Mathf.Rad2Deg*Mathf.Atan(.46f/(.567f*cam.aspect))),73,pull);
        glow.color=broken?new Color(1,.33f,.19f):new Color(.6f,.88f,.78f);
    }

    void OnGUI()
    {
        if(!player || Time.timeScale<=0)return;
        float w=Screen.width,h=Screen.height;
        if(mode==Mode.Dead)GUI.DrawTexture(new Rect(0,0,w,h),Texture2D.blackTexture);
        string msg=mode switch {
            Mode.Dead=>"GAME OVER     •     D-pad Down to retry",
            Mode.Study=>$"ROUND {round+1} / 3     STUDY     {Mathf.CeilToInt(study[round]-elapsed):00}",
            Mode.Count=>$"D-pad Left / Right     ANOMALIES   {dial}     X / Square to confirm",
            Mode.Cleared when elapsed<4 && near=>"Musical chairs unlocked",
            Mode.Idle when near=>"X / Square    Watch for changes",
            _ when !focused && atReward=>"Locked    •    Solve the TV puzzle",
            _ when !focused && atDoor=>"X / Square    Open door",
            _=>null
        };
        if(msg==null)return;
        var style=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold,
            fontSize=Mathf.RoundToInt(Mathf.Min(h*.03f,w*.024f))};
        style.normal.textColor=new Color(1,.91f,.72f);
        var rect=new Rect(0,h*(mode==Mode.Dead?.46f:.915f),w,h*.073f);
        var color=GUI.color;GUI.color=new Color(.025f,.015f,.012f,.94f);
        GUI.DrawTexture(rect,Texture2D.whiteTexture);GUI.color=color;
        GUI.Label(rect,msg,style);
    }

    void OnDisable()
    {
        RestoreClearance();
        Restore();
        if(hum)hum.Stop();
        if(effects)effects.Stop();
        if(visuals)visuals.SetActive(false);
    }
    void OnDestroy()
    {
        feed?.Dispose();art?.Release();
        if(visuals)Destroy(visuals);
    }
}

