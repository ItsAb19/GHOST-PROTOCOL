using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(-150)]
public sealed class WardProgress : MonoBehaviour
{
    [System.Serializable] public class Room
    {
        public string id, floor;
        public MonoBehaviour puzzle;
        public Gate[] exits;
        public bool cleared, locked;
    }

    [System.Serializable] public class Gate
    {
        public Transform threshold;
        public Transform[] hinges;
        public MeshRenderer frame;
        public BoxCollider seal;
        public bool needsKey;
        public float width, angle;
        public int variation;
        [System.NonSerialized] public float opening, from, elapsed, reveal;
        [System.NonSerialized] public bool open, slamming, hit, crossed;
        [System.NonSerialized] public AudioSource sound;
        [System.NonSerialized] public Quaternion[] rest;
        [System.NonSerialized] public Collider[] solids;
        [System.NonSerialized] public List<Material> stains;
    }
    public CharacterController player;
    public Room[] rooms;
    public Shader stainShader;
    public Texture2D[] stains;
    public Texture2D pool;
    public AudioClip slam, bolt, release, handle, wet;
    [Range(0,1)] public float volume=.54f;
    public float closeSeconds=.16f;
    static WardProgress current;
    VisitingRoom visiting;
    readonly WardEscape escape = new WardEscape();
    void Start(){
        escape.Install(this);
#if UNITY_EDITOR
        if(OpenOnPlay)escape.OpenForTesting();
#endif
    }
#if UNITY_EDITOR
    const string OpenMenu="Tools/Ghost Protocol/Start With Escape Doors Open";
    const string OpenPref="GhostProtocol.Ward.OpenEscapeDoors";
    static bool OpenOnPlay => UnityEditor.SessionState.GetBool(OpenPref,false);

    [UnityEditor.MenuItem(OpenMenu,true)]
    static bool CheckOpenMenu(){
        UnityEditor.Menu.SetChecked(OpenMenu,OpenOnPlay);
        return true;
    }

    [UnityEditor.MenuItem(OpenMenu)]
    static void ToggleOpenDoors(){
        bool enabled=!OpenOnPlay;
        UnityEditor.SessionState.SetBool(OpenPref,enabled);
        UnityEditor.Menu.SetChecked(OpenMenu,enabled);
        if(enabled && Application.isPlaying && current)
            current.escape.OpenForTesting();
        Debug.Log(enabled
            ? "Escape doors start open for Play Mode in this editor session. Switch this option off to restore the locks."
            : "Normal locks restored for the next Play Mode run.");
    }


    [UnityEditor.MenuItem("Tools/Ghost Protocol/Give Player All Keys", true)]
    static bool CanGrantKeys() => Application.isPlaying && current != null;
    [UnityEditor.MenuItem("Tools/Ghost Protocol/Give Player All Keys")]
    static void GrantKeys(){
        if(!CanGrantKeys())return;
        current.keyRing.GiveAllForTesting();
        Debug.Log("All nine puzzle keys and the assembled brass key granted for this scene. Press Square at the main entrance to insert the keys. Press Square again after unlocking all ten.",current);
    }
#endif
    readonly WardKeyRing keyRing = new WardKeyRing();
    public static void AwardKey(string id){
        if(current && wins.Add(id))current.keyRing.Award(id);
    }
    SeveredHunt hunt;
    public void Shock(){shake=.14f;}
    public static bool Interact=>Gamepad.current?.buttonWest.wasPressedThisFrame==true||Keyboard.current?.eKey.wasPressedThisFrame==true;
    static readonly HashSet<string> wins=new();
    static bool retry, hadKey;
    Vector3 last;
    float pulse, shake;
    string changed;
    Transform eye;
    Vector3 offset;
    Gamepad rumble;
    string[] floors;
    GUIStyle title, label, tally;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetRun(){current=null;retry=hadKey=false;wins.Clear();}
    public static void RetryScene(){retry=true;hadKey=KeyPickup.hasKey;}
    public static bool Won(MonoBehaviour puzzle)=>current && current.rooms.Any(r=>r.puzzle==puzzle && r.cleared);
    public static void Complete(MonoBehaviour puzzle){
        if(!current)return;
        foreach(var room in current.rooms)
            if(room.puzzle==puzzle&&!room.cleared)current.Clear(room);
    }
    void Awake(){
        current=this;hunt=GetComponent<SeveredHunt>();
        if(!retry)wins.Clear();
        if(GameObject.Find("VisitRoom_floor")){
            visiting=gameObject.AddComponent<VisitingRoom>();
            rooms=rooms.Append(new Room{id="visiting",floor="First Floor",puzzle=visiting,
                exits=System.Array.Empty<Gate>()}).ToArray();
        }
        KeyPickup.hasKey=retry&&hadKey;
        retry=false;
        floors=rooms.Select(r=>r.floor).Distinct().ToArray();
        eye=player.GetComponentInChildren<Camera>().transform;
        last=player.bounds.center;
        foreach(var room in rooms){
            room.cleared=wins.Contains(room.id);
            room.locked=false;
            foreach(var g in room.exits){
                g.solids=g.hinges.SelectMany(h=>h.GetComponentsInChildren<Collider>()).Where(c=>c.enabled&&!c.isTrigger).ToArray();
                g.rest=g.hinges.Select(t=>t.localRotation).ToArray();
                g.sound=g.threshold.gameObject.AddComponent<AudioSource>();
                g.sound.playOnAwake=false;
                g.sound.spatialBlend=1;
                g.sound.minDistance=1.6f;
                g.sound.maxDistance=18;
                g.sound.dopplerLevel=0;
                g.seal.enabled=false;
                if(room.cleared)Paint(g,true);
            }
        }
    }
    void Clear(Room room){
        room.cleared=true;
        room.locked=false;
        AwardKey(room.id);
        changed=room.floor;
        pulse=1;
        foreach(var g in room.exits){
            g.seal.enabled=false;
            foreach(var c in g.solids)c.enabled=true;
            g.slamming=g.open=false;
            g.sound.PlayOneShot(release,volume*.8f);
            Paint(g,false);
            g.sound.PlayOneShot(wet,volume*.63f);
        }
    }
    void Lock(Room room, Gate entry){
        room.locked=true;
        if(room.puzzle is KeyTrial trial)hunt.Enter(trial,entry);
        foreach(var g in room.exits){
            g.seal.enabled=true;
            g.open=false;
            g.slamming=g==entry||g.opening>0;
            if(g.slamming)foreach(var c in g.solids)c.enabled=false;
            g.hit=false;
            g.elapsed=0;
            g.from=g.opening;
        }
    }
    bool CanShowHud => Time.timeScale>0 && player.enabled && player.GetComponent<PlayerMovement>().enabled;
    void Update(){
        if(eye && offset!=Vector3.zero){eye.localPosition-=offset;offset=Vector3.zero;}
        bool visible=CanShowHud;
        keyRing.UpdateInput(visible && !(visiting && visiting.Busy));
        escape.Tick(this,eye,keyRing,wins,hunt,visible);
    }
    void LateUpdate(){
        float dt=Time.deltaTime;
        pulse=Mathf.Max(0,pulse-Time.unscaledDeltaTime*1.25f);
        if(dt>0 && player.enabled){
            Vector3 pos=player.bounds.center;
            foreach(var room in rooms)foreach(var g in room.exits){
                var local=g.threshold.InverseTransformPoint(pos);
                float radius=player.bounds.extents.x;
                if(!room.cleared&&!room.locked){
                    var prev=g.threshold.InverseTransformPoint(last);
                    if(local.z<=0||Mathf.Abs(local.y)>1.45f)g.crossed=false;
                    else if(prev.z<=0 && Mathf.Abs(local.x)<g.width*.5f+.1f && Mathf.Abs(prev.y)<1.45f && prev.z> -2f)g.crossed=true;
                    if(room.puzzle is KeyTrial && (!g.open || g.opening<.65f || Mathf.Abs(local.x)>g.width*.5f+radius || local.z>2.4f))g.crossed=false;
                    if(g.crossed && local.z>radius+.16f)
                        Lock(room,g);
                }
                if(local.sqrMagnitude<4 && Interact && (!(room.puzzle is KeyTrial)||(!hunt.Consumed && hunt.CanReach(g.threshold)))){
                    if(room.locked || (g.needsKey&&!room.cleared&&!KeyPickup.hasKey))
                        g.sound.PlayOneShot(handle,volume*.6f);
                    else if(!g.open || Mathf.Abs(local.z)>radius+.15f)g.open=!g.open;
                }
                Animate(g,dt);
            }
            last=pos;
        }
        foreach(var room in rooms)foreach(var g in room.exits)
            if(g.stains!=null && g.reveal<1){
                g.reveal=Mathf.Min(1,g.reveal+Time.unscaledDeltaTime*3.7f);
                foreach(var mat in g.stains)mat.SetFloat("_Reveal",g.reveal);
            }
        if(shake>0){
            shake=Mathf.Max(0,shake-Time.unscaledDeltaTime);
            if(dt>0&&eye){
                offset=new Vector3(.008f*Mathf.Sin(145*shake),.016f*Mathf.Sin(90*shake),0)*(shake/.14f);
                eye.localPosition+=offset;
            }
            if(shake>.045f && Gamepad.current!=null){
                rumble=Gamepad.current;
                rumble.SetMotorSpeeds(.33f,.21f);
            }else StopMotor();
        }
    }
    void StopMotor(){if(rumble!=null&&rumble.added)rumble.SetMotorSpeeds(0,0);rumble=null;}
    void OnDisable(){if(eye)eye.localPosition-=offset;offset=Vector3.zero;escape.Leave();StopMotor();}
    void Animate(Gate g,float dt){
        float old=g.opening;
        if(g.slamming){
            g.elapsed+=dt;
            float t=g.elapsed/Mathf.Max(.05f,closeSeconds);
            if(t<1)g.opening=g.from*(1-t*t);
            else{
                if(!g.hit){
                    g.hit=true;shake=.14f;
                    g.sound.PlayOneShot(slam,volume);
                    var latch=g.threshold.gameObject.AddComponent<AudioSource>(); latch.spatialBlend=1; latch.minDistance=1.6f; latch.clip=bolt;
                    latch.volume=volume*.66f;
                    latch.PlayDelayed(.105f); Destroy(latch,3);
                }
                float u=Mathf.Clamp01((g.elapsed-closeSeconds)/.106f);
                g.opening=.038f*Mathf.Sin(u*Mathf.PI);
                if(u>=1){foreach(var c in g.solids)c.enabled=true;g.slamming=false;g.opening=0;}
            }
        }else g.opening=Mathf.MoveTowards(old,g.open?1:0,dt*1.8f);
        if(old==g.opening)return;
        for(int i=0;i<g.hinges.Length;i++)
            g.hinges[i].localRotation=g.rest[i]*Quaternion.Euler(0,g.angle*g.opening*(i==0?1:-1),0);
    }

    // Copy the exact surface, including cutouts. Bind projection in closed mesh space.
    void Mark(Gate g,MeshRenderer source,Texture2D tex,bool floor=false){
        var mesh=source.GetComponent<MeshFilter>().sharedMesh;
        var mat=new Material(stainShader);
        g.stains.Add(mat);
        mat.mainTexture=tex;
        mat.SetFloat("_Reveal",g.reveal);
        mat.SetFloat("_Floor",floor?1:0);
        var projection=g.threshold.worldToLocalMatrix*source.localToWorldMatrix;
        mat.SetVector("_RowX",projection.GetRow(0));
        mat.SetVector("_RowY",projection.GetRow(1));
        var c=projection.MultiplyPoint3x4(mesh.bounds.center);
        mat.SetVector("_Centre",new Vector4(c.x,c.y,source==g.frame?g.width+.2f:g.hinges.Length==1?1.06f:.95f,2.14f));
        if(floor){source.sharedMaterial=mat;return;}
        var child=new GameObject("Coagulated blood");
        child.transform.SetParent(source.transform,false);
        child.AddComponent<MeshFilter>().sharedMesh=mesh;
        var mr=child.AddComponent<MeshRenderer>();
        mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.sharedMaterials=Enumerable.Repeat(mat,mesh.subMeshCount).ToArray();
    }
    void Paint(Gate g,bool instant){
        g.stains=new List<Material>();
        g.reveal=instant?1:0;
        int index=g.variation;
        foreach(var hinge in g.hinges){
            var rotation=hinge.localRotation;
            hinge.localRotation=g.rest[System.Array.IndexOf(g.hinges,hinge)];
            foreach(var mesh in hinge.GetComponentsInChildren<MeshRenderer>())
                Mark(g,mesh,stains[index%stains.Length]);
            hinge.localRotation=rotation;
            index++;
        }
        Mark(g,g.frame,stains[index%stains.Length]);
        var q=GameObject.CreatePrimitive(PrimitiveType.Quad);
        q.name="Threshold seepage";
        q.GetComponent<Collider>().enabled=false;
        Destroy(q.GetComponent<Collider>());
        q.transform.SetParent(g.threshold,false);
        q.transform.localRotation=Quaternion.Euler(90,0,0);
        q.transform.localScale=new Vector3(g.width*1.22f,1.04f,1);
        var start=g.threshold.position-Vector3.up*.78f;
        float y=g.threshold.position.y-1.06f;
        if(Physics.Raycast(start,Vector3.down,out var hit,.65f,~0,QueryTriggerInteraction.Ignore))y=hit.point.y;
        q.transform.position=new Vector3(start.x,y+.006f,start.z);
        Mark(g,q.GetComponent<MeshRenderer>(),pool,true);
    }
    void OnDestroy(){
        escape.Dispose();
        keyRing.Dispose();
        foreach(var r in rooms)foreach(var g in r.exits)
            if(g.stains!=null)foreach(var mat in g.stains)Destroy(mat);
    }
    internal static void Fill(Rect rect,Color color){GUI.color=color;GUI.DrawTexture(rect,Texture2D.whiteTexture);GUI.color=Color.white;}
    void OnGUI(){
        if((visiting && visiting.Busy) || escape.Draw() || !CanShowHud)return;
        if(title==null){
            title=new GUIStyle(GUI.skin.label){fontSize=13,fontStyle=FontStyle.Bold};
            label=new GUIStyle(GUI.skin.label){fontSize=15};
            tally=new GUIStyle(label){alignment=TextAnchor.MiddleRight};
        }
        var matrix=GUI.matrix;
        float s=Mathf.Clamp(Screen.height/940f,.85f,2);
        GUI.matrix=Matrix4x4.Scale(new Vector3(s,s,1));
        float x=Screen.width/s-304;
        Fill(new Rect(x,23,280,35+25*floors.Length),new Color(.037f,.028f,.028f,.82f));
        Fill(new Rect(x,23,3,35+25*floors.Length),new Color(.46f,.052f,.067f));
        title.normal.textColor=new Color(.8f,.57f,.51f);
        GUI.Label(new Rect(x+16,30,240,22),"O B J E C T I V E S",title);
        float y=54;
        foreach(string floor in floors){
            int total=0,count=0;
            foreach(var r in rooms)if(r.floor==floor){total++;if(r.cleared)count++;}
            float a=changed==floor?pulse:0;
            if(a>0)Fill(new Rect(x+3,y,277,24),new Color(.5f,.04f,.045f,.55f*a));
            label.normal.textColor=tally.normal.textColor=new Color(.89f,.87f,.81f);
            GUI.Label(new Rect(x+16,y,120,23),floor,label);
            GUI.Label(new Rect(x+126,y-2*a,144,22),count+"/"+total+" Rooms Cleared",tally);
            if(count==total){
                for(int i=0;i<4;i++)Fill(new Rect(x+102+i,y+11+i,2,2),Color.white);
                for(int i=0;i<9;i++)Fill(new Rect(x+105+i,y+14-i,2,2),Color.white);
            }
            y+=25;
        }
        keyRing.Draw(wins,hunt,s);
        GUI.matrix=matrix;
    }
}




