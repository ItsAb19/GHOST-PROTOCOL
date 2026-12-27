using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(100)]
public sealed class SeveredHunt:MonoBehaviour {
    [System.Serializable] public class Broken {
        public Transform frame;
        public AudioSource source;
    }
    public Broken[] broken;
    public KeyTrial[] trials;
    [Min(1)]public float seconds=20;
    public Mesh face;
    public Material skin,blood;
    public AudioClip laugh,flesh,breath,whisper,grind,pulse,scream,burst,pickup,damage;
    public Transform assembled;
    public int Total {get{int n=0;foreach(var t in trials)n+=t.fragments.Length;return n;}}
    public int Count {get{int n=0;foreach(var t in trials)n+=t.Collected;return n;}}
    public enum Phase {Idle, Search, Victory, Attack, Dead}
    public Phase state { get; private set; }
    public KeyTrial active {get;private set;}
    public float remaining {get;private set;}
    public bool Consumed=>used==Time.frameCount;
    int used=-1;
    WardProgress ward;
    PatientSurgeryManager deathUI;
    Transform head,eye,target;
    CharacterController player;
    PlayerMovement movement;
    SkinnedMeshRenderer faceRenderer;
    AudioSource voice,effect,heart,ui;
    Vector3 home,spawn,baseEye,attackFrom;
    Quaternion baseRotation;
    Light flicker;
    float age,bounce,beat,floorY,toastUntil,oldTime,clipPlane;
    [Min(.1f)] public float explosionDelay=1.25f;
    AudioClip sobbing;
    bool moved,notified;
    string toast;
    Camera cam;
    const int walls=~(1<<2);
    AudioSource Source(GameObject go,float spatial){
        var a=go.AddComponent<AudioSource>();a.playOnAwake=false;a.spatialBlend=spatial;
        a.minDistance=2;a.maxDistance=15;a.dopplerLevel=0;return a;
    }
    void Start(){
        deathUI=FindFirstObjectByType<PatientSurgeryManager>();ward=GetComponent<WardProgress>();player=ward.player;movement=player.GetComponent<PlayerMovement>();
        cam=player.GetComponentInChildren<Camera>();eye=cam.transform;
        ui=Source(gameObject,0);heart=Source(gameObject,0);
        foreach(var t in trials){
            t.ResetPieces(WardProgress.Won(t));
            
        }
        assembled.gameObject.SetActive(false);
        assembled.SetParent(eye,false);assembled.localPosition=new Vector3(0,-.15f,.64f);assembled.localScale=Vector3.one*.67f;
        head=new GameObject("The Severed").transform;
        head.SetParent(transform,false);
        faceRenderer=head.gameObject.AddComponent<SkinnedMeshRenderer>();
        faceRenderer.sharedMesh=face;faceRenderer.sharedMaterial=skin;faceRenderer.updateWhenOffscreen=true;
        voice=Source(head.gameObject,.83f);effect=Source(head.gameObject,.82f);
        flicker=head.gameObject.AddComponent<Light>();flicker.range=4.2f;flicker.shadows=LightShadows.None;
        head.gameObject.SetActive(false);
    }
    public bool CanReach(Transform t){
        var d=t.position-eye.position;
        foreach(var h in Physics.RaycastAll(eye.position,d,d.magnitude-.16f,walls,QueryTriggerInteraction.Ignore))
            if(h.collider!=player&&!h.transform.IsChildOf(player.transform)&&!h.collider.name.Contains("Door"))return false;
        return true;
    }
    void Say(string s,float duration=1.5f){toast=s;toastUntil=Time.unscaledTime+duration;}
    public void Enter(KeyTrial trial,WardProgress.Gate entry){
        if(state!=Phase.Idle||WardProgress.Won(trial))return;
        floorY=entry.threshold.position.y-1.07f;
        if(!sobbing)sobbing=Resources.Load<AudioClip>("GPSevered/Sobbing");
        active=trial;toastUntil=0;spawn=player.transform.position;
        var local=entry.threshold.InverseTransformPoint(spawn);
        if(local.z<.9f)spawn+=entry.threshold.forward*(.9f-local.z);
        
        Begin();
    }
    void Begin(){
        state=Phase.Search;remaining=seconds;age=beat=0;bounce=.5f;target=null;notified=false;
        head.gameObject.SetActive(true);home=active.watchPoint;head.position=new Vector3(home.x,floorY+1.47f,home.z);
        head.rotation=Quaternion.LookRotation(home-eye.position);
        flicker.color=Color.Lerp(new Color(.82f,.95f,1),Color.HSVToRGB(active.index/6f,.65f,1),.42f);
        effect.pitch=1;voice.clip=sobbing?sobbing:laugh;voice.volume=.55f;voice.loop=true;voice.Play();
        faceRenderer.SetBlendShapeWeight(0,0);
    }
    void Update(){
        if(state==Phase.Attack||state==Phase.Dead){Scare();return;}
        if(Time.timeScale<=0)return;
        if(state==Phase.Victory){
            age+=Time.deltaTime;
            head.position=attackFrom+Random.insideUnitSphere*.049f;
            faceRenderer.SetBlendShapeWeight(0,100);
            if(age>=explosionDelay)Explode();
            return;
        }
        if(state==Phase.Idle){
            if(assembled.gameObject.activeSelf){
                assembled.localRotation=Quaternion.Euler(0,0,-8)*Quaternion.Euler(Time.time*90,0,0);
                if(Time.unscaledTime>=toastUntil)assembled.gameObject.SetActive(false);
            }
            if(WardProgress.Interact)foreach(var d in broken){
                Vector3 delta=d.frame.position-eye.position;
                if(delta.sqrMagnitude<4.2f&&CanReach(d.frame)){
                    d.source.PlayOneShot(damage,.33f);Say("Door is broken");used=Time.frameCount;break;
                }
            }
            return;
        }
        float dt=Time.deltaTime;
        remaining=Mathf.Max(0,remaining-dt);age+=dt;
        if(remaining<=0){Lose();return;}
        float p=1-remaining/seconds;
        target=null;
        float nearest=2.25f;
        foreach(var t in active.fragments){
            if(!t.gameObject.activeSelf)continue;
            var d=t.position-eye.position;
            if(d.magnitude<nearest&&Vector3.Dot(eye.forward,d.normalized)>.68f&&CanReach(t)){
                target=t;nearest=d.magnitude;
            }
        }
        if(target&&WardProgress.Interact){
            used=Time.frameCount;ui.PlayOneShot(pickup,.36f);
            bool done=active.Take(target);target=null;
            Say("Key fragment collected   "+Count+" / "+Total);
            if(done){
                state=Phase.Victory;age=0;attackFrom=head.position;
                voice.Stop();heart.Stop();effect.Stop();effect.pitch=1;effect.PlayOneShot(sobbing?sobbing:laugh,.45f);
                return;
            }
        }
        if(p>=.38f&&!notified){
            notified=true;
            voice.PlayOneShot(laugh,.95f);
        }
        if(p>.5f&&(beat-=dt)<=0){heart.PlayOneShot(pulse,.28f+p*.14f);beat=Mathf.Lerp(.89f,.34f,(p-.5f)*2);}
        // Resolve the landing on a rendered frame so contact and sound coincide.
        bounce+=dt*Mathf.Lerp(.84f,1.42f,p);
        if(bounce>=1f){
            bounce=0;
            effect.pitch=Random.Range(.89f,1.03f);
            effect.PlayOneShot(flesh,.29f);
        }
        flicker.intensity=p<.25f?.47f:Mathf.Sin(age*12)> .84f?.08f:.71f;
        Vector3 to=home-eye.position;if(to.sqrMagnitude<.001f)to=eye.forward;
        float chase=.46f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.25f,.74f,p))+
                        .54f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.75f,.9f,p));
        Vector3 dir=Vector3.Slerp(to.normalized,(eye.forward+eye.right*.68f+Vector3.up*.21f).normalized,Mathf.InverseLerp(.65f,.92f,p));
        float range=Mathf.Lerp(Mathf.Max(1.3f,to.magnitude),1.05f,chase);
        if(Physics.SphereCast(eye.position,.18f,dir,out var hit,range,walls,QueryTriggerInteraction.Ignore)&&hit.collider!=player)range=Mathf.Max(.65f,hit.distance-.04f);
        Vector3 dest=eye.position+dir*range;
        dest.y=head.position.y;
        Vector3 next=Vector3.MoveTowards(head.position,dest,dt*(2+p*6));
        float ground=floorY;
        if(Physics.Raycast(new Vector3(next.x,floorY+.14f,next.z),Vector3.down,out var floorHit,.3f,walls,QueryTriggerInteraction.Ignore)
            &&floorHit.normal.y>.8f&&floorHit.collider!=player)ground=floorHit.point.y;
        float lift=4f*bounce*(1f-bounce);
        next.y=ground+.29f+lift*Mathf.Lerp(1.18f,1.42f,p);
        head.position=next;
        float panic=Mathf.InverseLerp(.49f,1,p);
        head.rotation=Quaternion.Slerp(head.rotation,Quaternion.LookRotation(head.position-eye.position)*Quaternion.Euler(6*panic*Mathf.Sin(age*31),0,Mathf.Sin(age*2+active.index)*9+panic*22*Mathf.Sin(age*33)),dt*(6+panic*30));
        faceRenderer.SetBlendShapeWeight(0,panic*(72+27*Mathf.Sin(35*age)));
    }
    void Lose(){
        state=Phase.Attack;age=0;target=null;
        attackFrom=head.position;baseEye=eye.localPosition;baseRotation=eye.localRotation;
        clipPlane=cam.nearClipPlane;cam.nearClipPlane=.022f;
        moved=movement.enabled;movement.enabled=false;oldTime=Time.timeScale;Time.timeScale=0;
        heart.Stop();voice.Stop();effect.Stop();ui.PlayOneShot(laugh,.53f);ui.PlayOneShot(flesh,.32f);
    }
    void Scare(){
        age+=Time.unscaledDeltaTime;
        if(state==Phase.Attack){
            Vector3 d=(attackFrom-eye.position).normalized;
            eye.rotation=Quaternion.LookRotation(d)*Quaternion.Euler(0,0,4*Mathf.Sin(age*43));
            head.position=Vector3.Lerp(attackFrom,eye.position+d*.51f,Mathf.SmoothStep(0,1,age/.29f));
            head.rotation=Quaternion.LookRotation(d);
            faceRenderer.SetBlendShapeWeight(0,100);
            if(age>.96f){
                state=Phase.Dead;head.gameObject.SetActive(false);
                if(deathUI&&deathUI.gameOverPanel&&deathUI.gameOverText){
                    deathUI.gameOverText.text="YOU DIED\n\nThe Severed found you.\n\nCross / Circle    Retry";
                    deathUI.gameOverPanel.SetActive(true);
                }
            }
        }else if(Gamepad.current?.buttonSouth.wasPressedThisFrame==true||Gamepad.current?.buttonEast.wasPressedThisFrame==true||Keyboard.current?.enterKey.wasPressedThisFrame==true)Retry();
    }
    void Restore(){
        if(deathUI&&deathUI.gameOverPanel)deathUI.gameOverPanel.SetActive(false);
        eye.SetLocalPositionAndRotation(baseEye,baseRotation);cam.nearClipPlane=clipPlane;
        movement.enabled=moved;Time.timeScale=oldTime;ui.Stop();
    }
    public void Retry(){
        if(state!=Phase.Dead)return;
        Restore();active.ResetPieces(false);
        player.enabled=false;player.transform.position=spawn;player.enabled=true;
        Begin();
    }
    void OnDisable(){if(state==Phase.Attack||state==Phase.Dead)Restore();}
    void Explode(){
        var centre=head.position;
        head.gameObject.SetActive(false);ui.PlayOneShot(burst,.44f);ward.Shock();
        WardProgress.Complete(active);
        
        for(int i=0;i<44;i++){
            var g=GameObject.CreatePrimitive(PrimitiveType.Sphere);g.name="Tissue";
            g.GetComponent<Collider>().enabled=false;g.transform.position=centre;
            g.GetComponent<Renderer>().sharedMaterial=blood;
            g.transform.localScale=i%4==0?new Vector3(.006f,.12f,.006f):Vector3.one*Random.Range(.015f,.066f);
            var rb=g.AddComponent<Rigidbody>();rb.linearVelocity=Random.onUnitSphere*Random.Range(1f,5f);rb.angularVelocity=Random.insideUnitSphere*18;
            Destroy(g,.67f);
            if(i%3==0&&Physics.Raycast(centre,Random.onUnitSphere,out var h,3,walls,QueryTriggerInteraction.Ignore)&&h.collider!=player&&!h.transform.IsChildOf(player.transform)){
                var q=GameObject.CreatePrimitive(PrimitiveType.Quad);q.GetComponent<Collider>().enabled=false;
                q.transform.SetPositionAndRotation(h.point+h.normal*.006f,Quaternion.LookRotation(-h.normal));
                q.transform.localScale=Vector3.one*Random.Range(.15f,.48f);
                var mat=new Material(ward.stainShader);mat.mainTexture=ward.stains[i%ward.stains.Length];mat.SetFloat("_Floor",1);mat.SetFloat("_Reveal",1);
                q.GetComponent<Renderer>().sharedMaterial=mat;Destroy(q,28);Destroy(mat,29);
            }
        }
        if(Count==Total){assembled.gameObject.SetActive(true);Say("Key Completed",3);}
        active=null;state=Phase.Idle;
    }
    public void Row(float x,float y,GUIStyle left,GUIStyle right){
        GUI.Label(new Rect(x+16,y,136,23),"Key Fragments",left);
        GUI.Label(new Rect(x+126,y,144,22),Count==Total?"Key Completed":Count+"/"+Total+" Collected",right);
    }
    void OnGUI(){
        if(state==Phase.Dead){if(deathUI&&deathUI.gameOverPanel&&deathUI.gameOverPanel.activeInHierarchy)return;Banner(Screen.height*.45f,"YOU DIED     /     Cross or Circle to retry",true);return;}
        if(Time.timeScale==0)return;
        if(state==Phase.Search){
            Banner(Screen.width<1030?135:38,"Find the key fragment     "+Mathf.CeilToInt(remaining)+" s",remaining<=5);
            if(target)Banner(Screen.height*.73f,"Square / X     Take fragment",false);
        }
        if(Time.unscaledTime<toastUntil)Banner(Screen.height*.81f,toast,false);
    }
    void Banner(float y,string text,bool red){
        var r=new Rect(Screen.width*.5f-185,y,370,37);
        GUI.color=new Color(.045f,.022f,.02f,.9f);GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=Color.white;
        var style=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontSize=17,fontStyle=FontStyle.Bold};
        style.normal.textColor=red?new Color(1,.13f,.12f):new Color(.94f,.9f,.81f);GUI.Label(r,text,style);
    }
}

