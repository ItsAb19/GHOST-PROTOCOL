using UnityEngine;
using UnityEngine.InputSystem;
using System.Linq;
using GhostSignal;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;

// Show / first floor. Installed by WardProgress so restarts use the same win record.
[DefaultExecutionOrder(-100)]
public sealed partial class VisitingRoom:MonoBehaviour {
    internal enum Phase { Outside, Search, File, Confirm, Attack, Dead, Reward, Reflection, Clear }
    internal Phase state;
    internal int target=-1,seen,page,near=-1;
    internal float remaining;
    internal bool Busy=>state!=Phase.Outside && state!=Phase.Clear && (state!=Phase.Reward || InRoom);
    bool InRoom=>player && pos.x>6.8f && pos.x<15.6f && pos.z< -6.8f && pos.z> -13.8f && Abs(pos.y-1.1f)<1.25f;
    static readonly V hall=new(4.644f,1.1f,-6.8f), entry=new(6.79f,1.1f,-8.29f);
    readonly V[] tables=new V[4],seats=new V[8];
    readonly Transform[] chairs=new Transform[8],files=new Transform[4];
    readonly Quaternion[] rests=new Quaternion[8];
    readonly VisitFigure[] cast=new VisitFigure[8];
    readonly V[] shifts=new V[8],chairPos=new V[8];
    WardProgress ward;
    CharacterController player;
    PlayerMovement move;
    Camera cam;
    Transform door,innerDoor,stage,key,eye;
    Quaternion closed,savedRot;
    V savedPos,pos;
    float savedFov,savedNear;
    bool controlled,narrow,opened,atDoor,built,hit,blackout;
    BoxCollider latch;
    float normalRadius,swing,closure,age,clock,blink,beat;
    int flashes;
    SignalArt art;
    TVAnomaly tv;
    Light pool,red,window,bulb;
    float initialIntensity;
    AudioSource effects,murmur,thump;
    AudioClip scrape,shriek,click,pulse,crack,whisper,breath;
    VisitFigure witness;
    Transform doubleChair;
    Renderer playerBody;
    bool hidden;
    Material ivory,rust,ink,linen;
    Transform Cube(Transform p,Material m,V at,V size)=>art.Shape(p,"Fixture",PrimitiveType.Cube,m,at,size);
    AudioSource Source(Transform parent){
        var s=parent.gameObject.AddComponent<AudioSource>();
        s.playOnAwake=false;s.dopplerLevel=0;return s;
    }
    Light Lamp(V p,Color color,float range){
        var l=SignalArt.Node(stage,"Practical",p).gameObject.AddComponent<Light>();
        l.color=color;l.range=range;l.intensity=0;l.shadows=LightShadows.None;return l;
    }
    void Start(){
        ward=GetComponent<WardProgress>();player=ward.player;
        move=player.GetComponent<PlayerMovement>();cam=player.GetComponentInChildren<Camera>();eye=cam.transform;
        tv=FindFirstObjectByType<TVAnomaly>();
        var room=GameObject.Find("VisitRoom_floor").transform.parent;
        door=GameObject.Find("GuardRoom")?.transform.Find("Door_V1 (2)/Door");
        if(!door)door=FindObjectsByType<MeshCollider>(FindObjectsSortMode.None)
            .First(c=>c.name=="Door" && V.Distance(c.bounds.center,hall)<.3f).transform;
        closed=door.rotation;
        var desks=room.GetComponentsInChildren<Renderer>().Where(o=>o.name.StartsWith("TableWhiteKitchen"))
            .OrderByDescending(o=>Round(o.bounds.center.z)).ThenBy(o=>o.bounds.center.x).ToArray();
        var all=room.GetComponentsInChildren<Renderer>().Where(o=>o.name.StartsWith("ChairLeather")).ToArray();
        for(int i=0;i<4;i++){
            var b=desks[i].bounds;tables[i]=new V(b.center.x,b.max.y+.008f,b.center.z);
            for(int j=0;j<2;j++){
                int n=i*2+j;
                var chair=all.OrderBy(o=>V.Distance(o.bounds.center,b.center+V.right*(j==0?-.78f:.78f))).First();
                chairs[n]=chair.transform;chairPos[n]=chair.transform.position;rests[n]=chair.transform.rotation;
                var c=chair.bounds.center;seats[n]=new V(c.x,.032f,c.z);
            }
        }
        art=new SignalArt(tv.surfaceShader);
        stage=SignalArt.Node(null,"Visiting hours / 13",V.zero);
        ivory=art.Paint(new Color(.95f,.91f,.74f),true);
        rust=art.Paint(new Color(.46f,.055f,.044f));
        ink=art.Paint(new Color(.035f,.034f,.042f));
        linen=art.Paint(new Color(.62f,.52f,.35f));
        // Copy only the hall leaf's mesh and finish. The booth has its own latch.
        innerDoor=SignalArt.Node(stage,"Visiting Room / door",entry+new V(0,.906f,-.53f));
        var leaf=SignalArt.Node(innerDoor,"Wooden door",V.zero);
        leaf.gameObject.AddComponent<MeshFilter>().sharedMesh=door.GetComponent<MeshFilter>().sharedMesh;
        leaf.gameObject.AddComponent<MeshRenderer>().sharedMaterials=door.GetComponent<MeshRenderer>().sharedMaterials;
        leaf.localScale=door.lossyScale;
        innerDoor.rotation=QDoor(0);
        var solid=leaf.gameObject.AddComponent<BoxCollider>();
        solid.center=new V(-.53f,-.9f,0);solid.size=new V(1.06f,2.09f,.063f);
        latch=SignalArt.Node(stage,"Visiting room lock",entry).gameObject.AddComponent<BoxCollider>();
        latch.size=new V(.14f,2.22f,1.17f);latch.enabled=false;
        Cube(stage,ink,new V(4.65f,2.39f,-6.58f),new V(1.6f,.31f,.05f));
        Label(new V(4.65f,2.39f,-6.54f),"13    /    VISITING ROOM",180,.085f);
        // Wall stencil faces the guard booth, past the four table numbers.
        Cube(stage,ink,new V(15.38f,1.85f,-10.2f),new V(.048f,1.13f,1.08f));
        Label(new V(15.34f,1.94f,-10.2f),"13",90,.36f);
        Label(new V(15.34f,1.52f,-10.2f),"18:00 - 19:00",90,.085f);
        effects=Source(stage);thump=Source(stage);
        AudioClip Clip(string name)=>Resources.Load<AudioClip>("Mortician/"+name);
        scrape=Clip("Scrape");shriek=Clip("Shriek");click=Clip("Click");pulse=Clip("Pulse");
        crack=Clip("Crack");whisper=Clip("Whisper");breath=Clip("Breath");
        bulb=FindObjectsByType<Light>(FindObjectsSortMode.None).FirstOrDefault(o=>V.Distance(o.transform.position,new V(11.38f,2.61f,-10.2f))<.22f);
        if(bulb)initialIntensity=bulb.intensity;
        if(WardProgress.Won(this))state=Phase.Clear;
    }
    Material metal;
    Material artMetal=>metal??=art.Paint(new Color(.22f,.255f,.26f));
    Material letters;
    void Print(TextMesh type){
        // The default text shader draws over walls and characters.
        if(!letters){
            letters=art.Own(new Material(Resources.Load<Shader>("VisitInk")));
            letters.mainTexture=type.font.material.mainTexture;
        }
        type.GetComponent<MeshRenderer>().sharedMaterial=letters;
    }
    void Label(V p,string message,float yaw,float scale){
        var t=SignalArt.Node(stage,"Identification",p);
        t.localRotation=Quaternion.Euler(0,yaw,0);
        var text=t.gameObject.AddComponent<TextMesh>();text.text=message;text.anchor=TextAnchor.MiddleCenter;
        text.fontSize=52;text.characterSize=scale*.24f;text.color=new Color(.94f,.86f,.68f);
        text.fontStyle=FontStyle.Bold;Print(text);
    }
    void Build(){
        if(built)return;
        built=true;
        pool=Lamp(new V(11.27f,2.58f,-10.2f),new Color(.6f,.86f,.78f),6);
        red=Lamp(entry+V.right*.95f+V.up*1.28f,new Color(1,.09f,.025f),5);
        window=Lamp(new V(5.65f,2.25f,-11.57f),new Color(.68f,.86f,1),3.5f);
        murmur=Source(pool.transform);murmur.clip=whisper;murmur.loop=true;murmur.volume=.19f;
        murmur.spatialBlend=.7f;murmur.minDistance=3;
        for(int i=0;i<8;i++){
            var actor=cast[i]=new VisitFigure(art,stage,i,i%2==1);
            actor.root.SetPositionAndRotation(seats[i],Quaternion.Euler(0,i%2==0?90:-90,0));
            if(i%2!=0)continue;
            int k=i/2;
            var f=files[k]=SignalArt.Node(stage,"Record "+(k+1),tables[k]+V.forward*(k<2?-.4f:.4f));
            f.rotation=Quaternion.Euler(0,k<2?0:180,0);
            Cube(f,linen,V.zero,new V(.39f,.015f,.285f));
            Cube(f,ivory,V.up*.012f,new V(.319f,.009f,.247f));
            Cube(f,rust,new V(-.098f,.019f,.076f),new V(.091f,.005f,.043f));
            for(int l=0;l<6;l++)Cube(f,ink,new V(-.015f,.019f,.033f-.022f*l),new V(l%3==1?.175f:.246f,.004f,.004f));
            Cube(f,ink,new V(0,.08f,.2f),new V(.18f,.16f,.015f));
            var number=SignalArt.Node(f,"Place card",new V(0,.081f,.19f));
            var text=number.gameObject.AddComponent<TextMesh>();text.text="0"+(k+1);text.fontSize=50;
            Print(text);text.characterSize=.019f;text.anchor=TextAnchor.MiddleCenter;text.color=new Color(1,.9f,.73f);
        }
        witness=new VisitFigure(art,stage,10,true);
        witness.root.SetPositionAndRotation(new V(5.84f,.03f,-11.68f),Quaternion.Euler(0,90,0));
        key=SignalArt.Node(stage,"White key",V.zero);
        var white=art.Paint(new Color(.97f,.99f,1),true);
        for(int i=0;i<12;i++){
            var q=Quaternion.Euler(0,0,i*30);
            Cube(key,white,q*V.up*.044f+V.up*.08f,new V(.027f,.012f,.018f)).localRotation=q;
        }
        Cube(key,white,V.down*.049f,new V(.019f,.18f,.016f));
        for(int j=0;j<3;j++)Cube(key,white,new V(.017f,-.126f+j*.023f,0),new V(j==1?.033f:.055f,.013f,.019f));
        doubleChair=SignalArt.Node(stage,"Seat 13",V.zero);
        Cube(doubleChair,ink,V.up*.458f,new V(.46f,.054f,.46f));
        Cube(doubleChair,ink,new V(0,.762f,-.205f),new V(.46f,.6f,.044f));
        foreach(int x in new[]{-1,1})foreach(int z in new[]{-1,1})
            Cube(doubleChair,artMetal,new V(.2f*x,.236f,.2f*z),new V(.025f,.47f,.025f));
        doubleChair.gameObject.SetActive(false);
    }
    void Sound(AudioClip c,float volume=.5f){if(c)effects.PlayOneShot(c,volume);}
    Quaternion QDoor(float amount)=>Quaternion.Euler(0,Mathf.Lerp(-8,90,amount),0)*closed;
    void Begin(){
        Build();Roll();state=Phase.Search;seen=0;remaining=90;age=clock=blink=beat=0;near=-1;
        flashes=0;hit=blackout=false;
        latch.enabled=true;
        for(int i=0;i<8;i++){
            shifts[i]=V.zero;cast[i].root.gameObject.SetActive(true);
            chairs[i].SetPositionAndRotation(chairPos[i],rests[i]);
        }
        foreach(var f in files)f.gameObject.SetActive(true);
        witness.root.gameObject.SetActive(true);key.gameObject.SetActive(false);
        if(bulb)bulb.intensity=.18f;
        pool.intensity=1.8f;red.intensity=.53f;window.intensity=1.6f;
        murmur.Play();Sound(ward.slam,.55f);ward.Shock();
    }
    void TakeControl(){
        if(controlled)return;
        controlled=true;move.enabled=false;
        savedRot=eye.localRotation;savedPos=eye.localPosition;savedNear=cam.nearClipPlane;savedFov=cam.fieldOfView;
    }
    void Release(){
        if(hidden && playerBody)playerBody.enabled=true;
        hidden=false;
        if(!controlled)return;
        controlled=false;
        if(eye){eye.SetLocalPositionAndRotation(savedPos,savedRot);cam.nearClipPlane=savedNear;cam.fieldOfView=savedFov;}
        if(move)move.enabled=true;
    }
    void ClearPassage(){
        if(narrow && player)player.radius=normalRadius;
        narrow=false;
    }
    void Passage(){
        atDoor=!opened && (pos-hall).sqrMagnitude<3.75f;
        if(atDoor && move.enabled && WardProgress.Interact){
            opened=true;Sound(ward.handle);Sound(ward.release,.33f);
        }
        if(opened && swing<1){
            swing=Min(1,swing+Time.deltaTime*1.47f);
            door.rotation=Quaternion.AngleAxis(99*SmoothStep(0,1,swing),V.up)*closed;
        }
        // Match the narrow frame clearance used by Office A. Restore the full body away from both jambs.
        var a=pos-hall;var b=pos-entry;float pad=narrow?.19f:0;
        bool squeeze=Abs(a.y)<1 && ((swing>.62f && Abs(a.x)<.93f+pad && a.z>-.84f-pad && a.z<1.54f+pad)
            || (Abs(b.x)<.84f+pad && Abs(b.z)<.88f+pad));
        if(!squeeze)ClearPassage();
        else if(!narrow && player.radius>.365f){normalRadius=player.radius;narrow=true;player.radius=.365f;}
    }
    void Fail(){
        TakeControl();state=Phase.Attack;age=0;hit=false;blackout=false;blink=0;
        murmur.Stop();Sound(scrape,.58f);Sound(crack,.35f);
    }
    void Solve(){
        Release();state=Phase.Reward;age=0;blink=0;murmur.Stop();Sound(ward.release);
        foreach(var a in cast)a.root.gameObject.SetActive(false);
        foreach(var f in files)f.gameObject.SetActive(false);
        witness.root.gameObject.SetActive(false);
        key.gameObject.SetActive(true);red.intensity=0;pool.intensity=1.45f;window.intensity=.25f;
        latch.enabled=false;
    }
    void TakeKey(){
        for(int i=0;i<8;i++)chairs[i].SetPositionAndRotation(chairPos[i],rests[i]);
        WardProgress.Complete(this);Sound(ward.bolt,.48f);Sound(whisper,.41f);
        key.gameObject.SetActive(false);age=0;state=Phase.Reflection;TakeControl();
        playerBody=player.GetComponent<Renderer>();
        hidden=playerBody && playerBody.enabled;
        if(hidden)playerBody.enabled=false;
        doubleChair.SetPositionAndRotation(new V(9.46f,.032f,-11.25f),Quaternion.Euler(0,-90,0));
        doubleChair.gameObject.SetActive(true);
        witness.root.SetPositionAndRotation(doubleChair.position,doubleChair.rotation);
        witness.root.gameObject.SetActive(true);pool.intensity=.4f;window.intensity=.55f;
    }
    void ResetLight(){
        if(bulb)bulb.intensity=initialIntensity;
        if(pool)pool.intensity=red.intensity=window.intensity=0;
    }
    void Update(){
        if(!player || !player.enabled || Time.timeScale<=0)return;
        float dt=Time.deltaTime;age+=dt;pos=player.bounds.center;
        Passage();
        if(state==Phase.Clear)return;
        if(state==Phase.Outside){
            if(InRoom && pos.x>7.53f && pos.x<15.23f && pos.z< -7.17f && move.enabled)Begin();
            return;
        }
        var pad=Gamepad.current;
        bool action=pad?.buttonWest.wasPressedThisFrame==true;
        bool accept=pad?.buttonSouth.wasPressedThisFrame==true;
        bool back=pad?.buttonEast.wasPressedThisFrame==true;
        float before=closure;
        closure=MoveTowards(closure,latch.enabled?1:0,dt*(latch.enabled?3.6f:1.55f));
        if(before!=closure){
            innerDoor.rotation=QDoor(closure*closure);
            if(closure==1){Sound(ward.bolt,.5f);ward.Shock();}
        }
        if(latch.enabled && state==Phase.Search && (pos-entry).sqrMagnitude<2.6f && action
            && V.Dot(eye.forward,V.left)>.65f){Sound(ward.handle,.58f);return;}
        if(state==Phase.Dead){
            if(accept||back){
                Release();ClearPassage();player.enabled=false;
                player.transform.SetPositionAndRotation(new V(7.8f,1.14f,-8.29f),Quaternion.Euler(0,90,0));
                player.enabled=true;Begin();
            }
            return;
        }
        if(state==Phase.Reflection){
            if(age>3.85f || (age>.7f && back)){
                Release();witness.root.gameObject.SetActive(false);doubleChair.gameObject.SetActive(false);
                ResetLight();state=Phase.Clear;
            }
            return;
        }
        if(state==Phase.Reward){
            key.position=files[target].position+V.up*(.33f+.033f*Sin(age*3));
            key.rotation=Quaternion.Euler(0,age*72,18);
            near=InRoom && V.Distance(pos,key.position)<2.15f &&
                V.Dot(eye.forward,(key.position-eye.position).normalized)>.24f?target:-1;
            if(near>=0 && action && move.enabled && age>.32f)TakeKey();
            return;
        }
        if(state==Phase.Attack){
            if(age>.79f && !blackout){blackout=true;Sound(ward.slam,.57f);pool.intensity=red.intensity=0;}
            if(age>1.29f && !hit){hit=true;Sound(shriek,.52f);Sound(ward.slam,.33f);ward.Shock();}
            if(age>2.26f){state=Phase.Dead;age=0;}
            return;
        }
        clock+=dt;remaining=Max(0,remaining-dt);
        if(remaining<=0){Fail();return;}
        Haunt(dt);
        if(state==Phase.Search){
            near=-1;float score=.06f;
            for(int i=0;i<4;i++){
                var d=files[i].position-eye.position;
                if(d.sqrMagnitude>5.3f)continue;
                float s=V.Dot(eye.forward,d.normalized)-.13f*d.magnitude;
                if(s>score){near=i;score=s;}
            }
            if(action && near>=0 && move.enabled){
                page=near;seen|=1<<page;TakeControl();state=Phase.File;Sound(click);
            }
            return;
        }
        if(state==Phase.Confirm){
            if(back){state=Phase.File;Sound(click);}
            else if(accept){if(page==target)Solve();else Fail();}
            return;
        }
        if(back){Release();state=Phase.Search;Sound(click);return;}
        if(pad==null)return;
        int dir=pad.dpad.right.wasPressedThisFrame||pad.rightShoulder.wasPressedThisFrame?1:
            pad.dpad.left.wasPressedThisFrame||pad.leftShoulder.wasPressedThisFrame?-1:0;
        if(dir!=0){
            do{page=(page+dir+4)%4;}while((seen&(1<<page))==0);
            Sound(click);
        }
        if(accept && seen==15){state=Phase.Confirm;Sound(ward.handle,.36f);}
    }
    void Haunt(float dt){
        blink=Max(0,blink-dt);
        if(flashes<4 && clock>=18+flashes*19){
            flashes++;blink=.42f;Sound(scrape,.46f);
            int n=target*2;
            V towards=V.ProjectOnPlane(pos-seats[n],V.up).normalized;
            shifts[n]=V.ClampMagnitude(shifts[n]+towards*.067f,.26f);
        }
        if(blink>.2f){
            int n=target*2;
            chairs[n].position=chairPos[n]+shifts[n];
        }
        if(remaining<=15 && murmur.isPlaying){murmur.Stop();Sound(crack,.44f);}
        if(clock>8 && (beat-=dt)<=0){
            beat=Lerp(.51f,1.64f,remaining/90);
            thump.PlayOneShot(pulse,Lerp(.38f,.07f,remaining/90));
        }
        pool.intensity=blink>0?.06f:1.7f+Sin(clock*2.7f)*.12f;
        red.intensity=remaining<15?1.8f+.7f*Sin(clock*8):.43f;
        window.intensity=blink>0?0:1.05f;
    }
    void LateUpdate(){
        if(!built||!player||Time.timeScale==0||state==Phase.Clear||state==Phase.Dead)return;
        if(state==Phase.Reflection){
            var view=new V(6.52f,1.73f,-11.6f);
            var aim=witness.Face;
            eye.SetPositionAndRotation(view,Quaternion.LookRotation(aim-view));
            cam.fieldOfView=Lerp(58,23,SmoothStep(0,1,age/3.15f));
            witness.Pose(view,age,age>1.55f?1:0,0,age>2.88f?1:0);
            if(age>2.88f && !hit){hit=true;Sound(crack,.37f);}
            return;
        }
        if(state==Phase.Reward){
            for(int i=0;i<8;i++){
                chairs[i].rotation=rests[i]*Quaternion.Euler(Sin(age*9+i)*8*Exp(-age*1.3f),0,0);
                chairs[i].position=chairPos[i]+shifts[i]*Exp(-age*2);
            }
            return;
        }
        bool attack=state==Phase.Attack;
        float rise=attack?SmoothStep(0,1,age/.68f):0;
        for(int i=0;i<8;i++){
            var a=cast[i];
            float stare=attack || remaining<=15?1:SmoothStep(0,1,.5f+.56f*Sin(clock*.65f+i*2.4f));
            a.root.position=seats[i]+shifts[i];
            a.root.rotation=Quaternion.Euler(0,i%2==0?90:-90,0);
            if(attack && i==target*2 && blackout){
                cam.nearClipPlane=.018f;
                float push=SmoothStep(0,1,(age-1.26f)/.23f);
                a.root.rotation=Quaternion.LookRotation(-eye.forward,eye.up);
                a.Pose(eye.position,age,1,1,1);
                a.FaceCamera(eye,Lerp(.56f,.235f,push),Quaternion.Euler(4*Sin(age*43),3*Sin(age*67),-13+7*Sin(age*26)));
            }else a.Pose(eye.position,clock+age,stare,rise,attack?rise:0);
        }
        witness.Pose(eye.position,clock,1,1,0);
    }
    void OnDisable(){
        ClearPassage();Release();ResetLight();
        for(int i=0;i<8;i++)if(chairs[i])chairs[i].SetPositionAndRotation(chairPos[i],rests[i]);
        if(stage)Destroy(stage.gameObject);
        art?.Release();
    }
}
