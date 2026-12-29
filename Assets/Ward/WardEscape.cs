using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

internal sealed partial class WardEscape
{
    readonly List<Material> materials = new();
    readonly Transform[] shackles = new Transform[WardKeyRing.keys.Length+1];
    readonly float[] lift = new float[WardKeyRing.keys.Length+1];
    Transform mount;
    Transform fasteners;
    readonly Transform[] bars=new Transform[2];
    const int Sections=7;
    readonly Transform[,] chains=new Transform[2,Sections];
    float sectionLength;
    float releaseAt=-1;
    bool hardwareDropped;
    AudioClip creak,gateCreak,gateSlam;
    readonly WardPadlockImpact[] fallen=new WardPadlockImpact[WardKeyRing.keys.Length+1];
    AudioClip impact;
    Vector3 releaseView,releaseAim;
    AudioSource sound;
    Material steel, black;
    int remaining;
    bool near, escaped;
    float finished, rattle;
    GUIStyle caption;

    Shader hardware;
    readonly Material[] colours=new Material[WardKeyRing.keys.Length+1];
    readonly Transform[] cores=new Transform[WardKeyRing.keys.Length+1];

    Material Metal(Color color,bool enamel=false)
    {
        var mat=new Material(hardware);
        mat.color=color;
        if(mat.HasProperty("_Enamel"))mat.SetFloat("_Enamel",enamel?1:0);
        materials.Add(mat);
        return mat;
    }

    static Transform Disc(Transform parent,Material surface,Vector3 at,float diameter,float depth){
        var disc=Part(parent,surface,at,new Vector3(diameter,depth*.5f,diameter),PrimitiveType.Cylinder);
        disc.localRotation=Quaternion.Euler(90,0,0);
        return disc;
    }

    static Transform Group(Transform parent,string name,Vector3 pos)
    {
        var t=new GameObject(name).transform;
        t.SetParent(parent,false);
        t.localPosition=pos;
        return t;
    }

    static Transform Part(Transform parent,Material m,Vector3 pos,Vector3 size,
                          PrimitiveType shape=PrimitiveType.Cube)
    {
        var g=GameObject.CreatePrimitive(shape);
        var c=g.GetComponent<Collider>();
        c.enabled=false;
        Object.Destroy(c);
        g.transform.SetParent(parent,false);
        g.transform.localPosition=pos;
        g.transform.localScale=size;
        g.GetComponent<MeshRenderer>().sharedMaterial=m;
        return g.transform;
    }

    void Padlock(int index,string name,Color color,float x,float y,bool centre)
    {
        var root=Group(mount,name+" padlock",new Vector3(x,y,0));
        if(centre)root.localScale=Vector3.one*1.22f;
        var enamel=colours[index]=Metal(color,true);
        Part(root,black,new Vector3(0,0,.008f),new Vector3(.206f,.158f,.08f));
        Part(root,enamel,new Vector3(0,0,-.01f),new Vector3(.21f,.14f,.09f));
        for(int sign=-1;sign<=1;sign+=2){
            Part(root,steel,new Vector3(0,sign*.071f,-.01f),new Vector3(.21f,.009f,.094f));
            for(int row=-1;row<=1;row+=2){
                var pos=new Vector3(sign*.086f,row*.05f,-.056f);
                Disc(root,steel,pos,.012f,.004f);
                Part(root,black,pos-Vector3.forward*.0024f,new Vector3(.008f,.0016f,.001f))
                    .localRotation=Quaternion.Euler(0,0,sign*row*35);
            }
        }
        Disc(root,black,new Vector3(0,0,-.058f),.083f,.008f);
        Disc(root,steel,new Vector3(0,0,-.063f),.076f,.006f);
        Disc(root,black,new Vector3(0,0,-.067f),.061f,.004f);
        var core=cores[index]=Group(root,"Keyway",new Vector3(0,0,-.073f));
        Disc(core,steel,Vector3.forward*.002f,.055f,.004f);
        Disc(core,black,new Vector3(0,0,-.0006f),.019f,.0015f);
        Part(core,black,new Vector3(0,-.009f,-.0007f),new Vector3(.011f,.026f,.0015f));
        var pivot=shackles[index]=Group(root,"Shackle",new Vector3(-.058f,0,0));
        // The longer left stem stays seated when the right side lifts clear.
        Part(pivot,steel,new Vector3(0,.073f,0),new Vector3(.024f,.065f,.024f),PrimitiveType.Cylinder);
        Part(pivot,steel,new Vector3(.116f,.102f,0),new Vector3(.024f,.036f,.024f),PrimitiveType.Cylinder);
        for(int n=0;n<10;n++){
            float a=(n+.5f)*Mathf.PI/10;
            var pos=new Vector3(.058f*(1+Mathf.Cos(a)),.138f+.058f*Mathf.Sin(a),0);
            Part(pivot,steel,pos,new Vector3(.024f,.012f,.024f),PrimitiveType.Cylinder)
                .localRotation=Quaternion.Euler(0,0,a*Mathf.Rad2Deg);
        }
    }

    // Three interlocking oval links per physics body, shared by both chains.
    Mesh LinkSection(float pitch){
        const int around=24,tube=8;
        var vertices=new List<Vector3>();
        var faces=new List<int>();
        for(int link=-1;link<=1;link++){
            var twist=Quaternion.AngleAxis(link*90,Vector3.right);
            int first=vertices.Count;
            for(int i=0;i<around;i++){
                float a=i*2*Mathf.PI/around;
                float rx=pitch*.65f,ry=.027f;
                var centre=new Vector3(link*pitch+rx*Mathf.Cos(a),ry*Mathf.Sin(a),0);
                var outwards=new Vector3(ry*Mathf.Cos(a),rx*Mathf.Sin(a),0).normalized;
                for(int j=0;j<tube;j++){
                    float b=j*2*Mathf.PI/tube;
                    vertices.Add(twist*(centre+.0085f*(outwards*Mathf.Cos(b)+Vector3.forward*Mathf.Sin(b))));
                    int left=first+i*tube,right=first+(i+1)%around*tube,k=(j+1)%tube;
                    faces.AddRange(new[]{left+j,right+j,right+k,left+j,right+k,left+k});
                }
            }
        }
        var mesh=new Mesh{name="Forged links"};
        mesh.SetVertices(vertices);
        mesh.SetTriangles(faces,0);
        mesh.RecalculateNormals();
        parts.Add(mesh);
        return mesh;
    }

    void FitHardware(){
        fasteners=Group(mount,"Cross chains and bars",Vector3.zero);
        sectionLength=new Vector3(1.58f,.84f,0).magnitude/Sections;
        var links=LinkSection(sectionLength/3);
        for(int row=0;row<2;row++){
            float y=1.48f-row*.84f;
            Transform bar=bars[row]=Group(fasteners,"Steel bar",new Vector3(0,y,.068f));
            Part(bar,black,Vector3.zero,new Vector3(1.61f,.115f,.086f));
            Part(bar,steel,new Vector3(0,0,-.024f),new Vector3(1.64f,.042f,.045f));
            var start=new Vector3(-.79f,y,.018f+row*.028f);
            var span=new Vector3(1.58f,row==0?-.84f:.84f,0);
            for(int j=0;j<Sections;j++){
                var t=chains[row,j]=Group(fasteners,"Chain section",start+span*((j+.5f)/Sections));
                t.localRotation=Quaternion.FromToRotation(Vector3.right,span.normalized)*
                    Quaternion.AngleAxis(19+j*90,Vector3.right);
                t.gameObject.AddComponent<MeshFilter>().sharedMesh=links;
                t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=steel;
            }
        }
    }

    Rigidbody LoosePart(Transform part,Vector3 size,Vector3 velocity,float mass,WardProgress ward){
        var box=part.gameObject.AddComponent<BoxCollider>();
        box.size=size;
        var rb=part.gameObject.AddComponent<Rigidbody>();
        rb.mass=mass;
        rb.interpolation=RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
        rb.linearVelocity=entrance.TransformDirection(velocity);
        Physics.IgnoreCollision(box,ward.player);
        return rb;
    }

    void DropHardware(WardProgress ward){
        hardwareDropped=true;
        fasteners.SetParent(entrance,true);
        for(int row=0;row<2;row++){
            var bar=bars[row];
            bar.position-=entrance.forward*.075f;
            var beam=LoosePart(bar,new Vector3(1.64f,.115f,.092f),
                new Vector3(0,0,row==0?-.82f:-.38f),3.5f,ward);
            beam.angularVelocity=entrance.TransformDirection(new Vector3(2,0,row==0?.85f:-.85f));
            bar.gameObject.AddComponent<WardPadlockImpact>().PrepareImpact(impact,ward.volume,row==0?.55f:.63f);
            Rigidbody previous=null;
            for(int j=0;j<Sections;j++){
                var link=chains[row,j];
                link.position-=entrance.forward*(row==0?.255f:.142f);
                var rb=LoosePart(link,new Vector3(sectionLength*.94f,.052f,.052f),
                    new Vector3(0,0,row==0?-1.35f:-1.05f),.18f,ward);
                if(previous){
                    var joint=link.gameObject.AddComponent<CharacterJoint>();
                    joint.autoConfigureConnectedAnchor=false;
                    joint.connectedBody=previous;
                    joint.anchor=Vector3.left*(sectionLength*.5f);
                    joint.connectedAnchor=Vector3.right*(sectionLength*.5f);
                    joint.enableProjection=true;
                    joint.swing1Limit=joint.swing2Limit=new SoftJointLimit{limit=58};
                }
                if(j==1 || j==Sections-2)
                    link.gameObject.AddComponent<WardPadlockImpact>().PrepareImpact(impact,ward.volume*.38f,1.04f+.04f*j+.08f*row);
                previous=rb;
            }
        }
    }

    public void Install(WardProgress ward)
    {
        var door=GameObject.Find("MainDoor");
        if(!door){Debug.LogWarning("Escape entrance MainDoor missing",ward);return;}
        hardware=Resources.Load<Shader>("WardHardware");
        if(!hardware || !hardware.isSupported)hardware=Shader.Find("Unlit/Color");
        if(!hardware || !hardware.isSupported)hardware=Shader.Find("Sprites/Default");
        if(!hardware){Debug.LogError("Missing WardHardware shader",ward);return;}
        entrance=door.transform;
        LoadPatient();
        howl=Resources.Load<AudioClip>("Patient17Howl");
        snarl=Resources.Load<AudioClip>("Patient17Snarl");
        footstep=Resources.Load<AudioClip>("Mortician/Step");
        impact=Resources.Load<AudioClip>("Mortician/Drop");
        creak=Resources.Load<AudioClip>("WardHingeCreak");
        gateCreak=Resources.Load<AudioClip>("WardRustyGate");
        gateSlam=Resources.Load<AudioClip>("WardGateSlam");
        if(!impact)impact=ward.bolt;
        mount=Group(door.transform,"Escape locks",new Vector3(0,0,-.103f));
        sound=Group(entrance,"Entrance sound",Vector3.up).gameObject.AddComponent<AudioSource>();
        sound.playOnAwake=false;
        sound.spatialBlend=.85f;
        sound.dopplerLevel=0;
        steel=Metal(new Color(.68f,.69f,.7f));
        black=Metal(new Color(.047f,.042f,.04f));
        FitHardware();
        for(int row=0;row<2;row++){
            float y=1.48f-row*.84f;
            int count=row==0?4:WardKeyRing.keys.Length-4;
            float pitch=1.3f/(count-1);
            for(int col=0;col<count;col++){
                int i=row*4+col;
                var k=WardKeyRing.keys[i];
                Padlock(i,k.name,k.color,(col-(count-1)*.5f)*pitch,y,false);
            }
        }
        Padlock(shackles.Length-1,"Brass",WardKeyRing.brass,0,1.04f,true);
    }


    Transform entrance,assembly;
    WardCourtyard courtyard;
    readonly Transform[] hinges=new Transform[2];
    readonly List<Mesh> parts=new();
    MeshRenderer original;
    MeshCollider originalSolid;
    PlayerMovement movement;
    int slot=-1;
    float swing;
    bool opening,gatePrompt;
    enum ExitStage { Doors, Slam, Yard, Ambush, Caught, Gate, GateClosing, Reveal, Returned }
    ExitStage stage;
    float slamTime,gateProgress,gateClosing;
    Vector3 lastGatePosition;
    bool passedGate;
    BoxCollider swingGuard;
    readonly Transform[] gateLeaves=new Transform[2];
    AudioSource gateAudio;
    Camera lens;
    Vector3 savedPosition,fromPosition;
    Quaternion savedRotation,fromRotation;
    float savedNear,savedFov,fromFov,focus,depth,turn,unlockedAt;
    Transform key;
    Vector2 offset;
    bool aligned,seated;
    const float FocusTime=.46f;
    const float TipGap=.019f;
    const float Travel=.077f;
    bool Unlocked => lift[slot]>0;
    readonly List<MeshRenderer> painted=new();

    // MainDoor.fbx has a stationary stone surround and sill. Their depth planes
    // differ from the timber, glass and handles. Use the unbatched collider mesh.
    static bool FramePoint(Vector3 v){
        float z=Mathf.Abs(v.z);
        return Mathf.Abs(z-.09367f)<.001f || Mathf.Abs(z-.05729f)<.001f ||
               Mathf.Abs(z-.03176f)<.001f || Mathf.Abs(z-.00561f)<.001f;
    }
#if UNITY_EDITOR
    internal void OpenForTesting(){
        // Start may still be pending. Never rewind a chase or rebuild a live courtyard.
        if(!mount || opening || stage!=ExitStage.Doors)return;
        if(!BuildDoors())return;
        Leave();
        sound.Stop();
        // Detached hardware survives the lock parent during a normal unlock.
        foreach(var fallenLock in fallen)
            if(fallenLock)fallenLock.gameObject.SetActive(false);
        if(fasteners)fasteners.gameObject.SetActive(false);
        releaseAt=-1;
        mount.gameObject.SetActive(false);
        near=false;
        opening=true;
        swing=1;
        SetDoors(99);
    }
#endif


    bool BuildDoors(){
        original=entrance.GetComponent<MeshRenderer>();
        originalSolid=entrance.GetComponent<MeshCollider>();
        var source=originalSolid.sharedMesh;
        if(!source || !source.isReadable){Debug.LogError("MainDoor requires mesh Read/Write.");return false;}
        var vertices=source.vertices;
        var indices=source.triangles;
        var faces=new[]{new List<int>(),new List<int>(),new List<int>()};
        float centre=source.bounds.center.x;
        for(int i=0;i<indices.Length;i+=3){
            Vector3 a=vertices[indices[i]],b=vertices[indices[i+1]],c=vertices[indices[i+2]];
            bool frame=(FramePoint(a)&&FramePoint(b)&&FramePoint(c)) ||
                (Mathf.Max(a.y,b.y,c.y)<.02f && Mathf.Max(Mathf.Abs(a.z),Mathf.Abs(b.z),Mathf.Abs(c.z))<.07f) ||
                (Mathf.Min(Mathf.Abs(a.x-centre),Mathf.Abs(b.x-centre),Mathf.Abs(c.x-centre))>.93f &&
                 Mathf.Min(Mathf.Abs(a.z),Mathf.Abs(b.z),Mathf.Abs(c.z))>.045f);
            int group=frame?2:((a.x+b.x+c.x)/3<centre?0:1);
            for(int j=0;j<3;j++)faces[group].Add(indices[i+j]);
        }
        if(faces[0].Count<30 || faces[1].Count<30 || faces[2].Count<30){
            Debug.LogError("Unexpected entrance geometry. Check MainDoor.fbx.");return false;
        }
        assembly=Group(entrance,"Working entrance",Vector3.zero);
        for(int i=0;i<3;i++){
            var mesh=Object.Instantiate(source);
            mesh.name=i==2?"Fixed arch":i==0?"Left leaf":"Right leaf";
            mesh.triangles=faces[i].ToArray();
            mesh.RecalculateBounds();
            parts.Add(mesh);
            Transform parent=assembly;
            if(i<2){
                var pivot=new Vector3(centre+(i==0?-.95f:.95f),0,.063f);
                parent=hinges[i]=Group(assembly,mesh.name+" hinge",pivot);
                SolidLeaf(parent,i==0?1:-1);
                var box=parent.gameObject.AddComponent<BoxCollider>();
                box.center=new Vector3(i==0?.475f:-.475f,1.19f,0);
                box.size=new Vector3(.95f,2.36f,.07f);
            }
            var piece=Group(parent,mesh.name,-parent.localPosition).gameObject;
            piece.AddComponent<MeshFilter>().sharedMesh=mesh;
            piece.AddComponent<MeshRenderer>().sharedMaterial=original.sharedMaterial;
            if(i==2)piece.AddComponent<MeshCollider>().sharedMesh=mesh;
        }
        original.enabled=false;
        originalSolid.enabled=false;
        // Keep a continuous floor through the arch and past the gate trigger.
        float length=WardCourtyard.PathEnd;
        var step=Part(assembly,Metal(new Color(.23f,.25f,.26f)),new Vector3(0,-.093f,length*.5f),
            new Vector3(WardCourtyard.HalfWidth*2,.18f,length));
        step.gameObject.AddComponent<BoxCollider>();
        WardCourtyard.AddBounds(assembly);
        FitGate();
        var night=Resources.Load<Shader>("WardCourtyard");
        if(night && night.isSupported){
            courtyard=new WardCourtyard(assembly,night);
            step.GetComponent<MeshRenderer>().enabled=false;
        }else Debug.LogWarning("Courtyard shader unavailable. Keeping the walkable path to the gate.");
        return true;
    }

    void FitGate(){
        var panel=WardCourtyard.GatePanel();
        parts.Add(panel);
        var iron=Metal(new Color(.27f,.30f,.31f));
        const float width=WardCourtyard.GateHalf;
        for(int i=0;i<2;i++){
            var leaf=gateLeaves[i]=Group(assembly,i==0?"Left gate":"Right gate",
                new Vector3(i==0?-width:width,0,WardCourtyard.GateZ));
            leaf.gameObject.AddComponent<MeshFilter>().sharedMesh=panel;
            leaf.gameObject.AddComponent<MeshRenderer>().sharedMaterial=iron;
            var solid=leaf.gameObject.AddComponent<BoxCollider>();
            solid.center=new Vector3(width*.5f,1.22f,0);
            solid.size=new Vector3(width,2.44f,.11f);
        }
        SetGate(0);
        gateAudio=Group(assembly,"Gate latch",new Vector3(0,1.12f,WardCourtyard.GateZ))
            .gameObject.AddComponent<AudioSource>();
        gateAudio.playOnAwake=false;
        gateAudio.spatialBlend=1;
        gateAudio.minDistance=1.7f;
        gateAudio.dopplerLevel=0;
        // Prevent a sudden reversal into the moving doors during the slam only.
        swingGuard=assembly.gameObject.AddComponent<BoxCollider>();
        swingGuard.center=new Vector3(0,1.25f,1.08f);
        swingGuard.size=new Vector3(2.28f,2.5f,.05f);
        swingGuard.enabled=false;
    }

    void SetGate(float progress){
        GateAngle(90*Mathf.SmoothStep(0,1,progress));
    }

    void GateAngle(float angle){
        gateLeaves[0].localRotation=Quaternion.Euler(0,-angle,0);
        gateLeaves[1].localRotation=Quaternion.Euler(0,180+angle,0);
    }

    void SetDoors(float angle){
        hinges[0].localRotation=Quaternion.Euler(0,-angle,0);
        hinges[1].localRotation=Quaternion.Euler(0,angle,0);
    }

    void Outside(WardProgress ward,Transform eye,Gamepad pad,bool visible){
        var p=entrance.InverseTransformPoint(ward.player.bounds.center);
        gatePrompt=false;
        switch(stage){
            case ExitStage.Doors:
                swing=Mathf.Min(1,swing+Time.deltaTime/1.35f);
                SetDoors(99*Mathf.SmoothStep(0,1,swing));
                // The door tips reach 1.02 m outside. Wait for the whole capsule.
                if(p.z>1.27f+ward.player.bounds.extents.x && swing>=1){
                    swingGuard.enabled=true;
                    stage=ExitStage.Slam;
                }
                break;
            case ExitStage.Slam:
                slamTime=Mathf.Min(1,slamTime+Time.deltaTime/.26f);
                SetDoors(99*(1-slamTime*slamTime));
                if(slamTime>=1){
                    swingGuard.enabled=false;
                    sound.minDistance=2;
                    sound.spatialBlend=1;
                    if(ward.slam)sound.PlayOneShot(ward.slam,ward.volume);
                    ward.Shock();
                    stage=ExitStage.Yard;
                }
                break;
            case ExitStage.Ambush:
                Ambush(ward,eye,pad);
                break;
            case ExitStage.Caught:
                UpdatePounce(ward);
                break;
            case ExitStage.Yard:
                gatePrompt=visible && WardCourtyard.AtGate(p) && Vector3.Dot(eye.forward,entrance.forward)>.3f;
                if(gatePrompt && pad?.buttonWest.wasPressedThisFrame==true){
                    gatePrompt=false;
                    stage=ExitStage.Gate;
                    trail.Clear();
                    lastGatePosition=p;
                    passedGate=false;
                    if(ward.release)gateAudio.PlayOneShot(ward.release,ward.volume);
                    if(gateCreak)gateAudio.PlayOneShot(gateCreak,ward.volume*1.15f);
                }
                else Pursue(ward,p);
                break;
            case ExitStage.Gate:
                if(pursuer){
                    Vector3 stop=new Vector3(0,.002f,WardCourtyard.GateZ-GateDepth);
                    var ground=pursuer.localPosition;
                    ground.y=stop.y;
                    MovePatient(Vector3.MoveTowards(ground,stop,Time.deltaTime*5.65f),ward);
                    pursuer.localRotation=Quaternion.identity;
                }
                if(gateProgress<1){
                    gateProgress=Mathf.Min(1,gateProgress+Time.deltaTime/1.35f);
                    SetGate(gateProgress);
                }
                // Count the actual crossing, even if sprinting during the opening swing.
                if(p.z<WardCourtyard.GateZ)passedGate=false;
                else if(lastGatePosition.z<WardCourtyard.GateZ){
                    float t=Mathf.InverseLerp(lastGatePosition.z,p.z,WardCourtyard.GateZ);
                    var crossing=Vector3.Lerp(lastGatePosition,p,t);
                    passedGate=Mathf.Abs(crossing.x)<WardCourtyard.GateHalf && crossing.y>0 && crossing.y<2.6f;
                }
                lastGatePosition=p;
                // Both panels swing outwards. Clear their tips with the full capsule.
                float clearance=WardCourtyard.GateHalf+ward.player.bounds.extents.x+.14f;
                if(passedGate && p.z>=WardCourtyard.GateZ+clearance && gateProgress>=1 && visible){
                    stage=ExitStage.GateClosing;
                    movement.enabled=false;
                }
                break;
            case ExitStage.GateClosing:
                gateClosing=Mathf.Min(1,gateClosing+Time.deltaTime/.34f);
                GateAngle(90*(1-gateClosing*gateClosing));
                if(gateClosing>=1){
                    gateAudio.Stop();
                    gateAudio.minDistance=3.5f;
                    var hit=gateSlam?gateSlam:ward.slam;
                    if(hit)gateAudio.PlayOneShot(hit,Mathf.Clamp01(ward.volume*1.75f));
                    ward.Shock();
                    BeginReveal(ward.player.transform,eye);
                }
                break;
            case ExitStage.Reveal:
                UpdateReveal(eye,ward);
                break;
        }
    }

    Transform viewer,watcher;
    Quaternion initialYaw,initialPitch,finalYaw;
    Vector3 faceTarget;
    float initialFov,revealTime;

    void BeginReveal(Transform player,Transform eye){
        stage=ExitStage.Reveal;
        viewer=player;
        initialYaw=viewer.rotation;
        initialPitch=eye.localRotation;
        initialFov=lens.fieldOfView;
        revealTime=0;

        // Keep both claws centred on their pickets. Frame the actual eye line.
        if(pursuer){
            pursuer.gameObject.SetActive(false);
            Object.Destroy(pursuer.gameObject);
        }
        watcher=Monster(true);
        var anchor=new Vector3(GateCentre,0,WardCourtyard.GateZ-GateDepth);
        if(watcher)watcher.localPosition=anchor;
        faceTarget=entrance.TransformPoint(anchor+new Vector3(-.005f,2.122f,.614f));
        var direction=Vector3.ProjectOnPlane(faceTarget-eye.position,Vector3.up);
        finalYaw=Quaternion.LookRotation(direction,Vector3.up);
    }

    void UpdateReveal(Transform eye,WardProgress ward){
        revealTime+=Time.deltaTime;
        float turnAmount=Mathf.SmoothStep(0,1,(revealTime-.12f)/.62f);
        viewer.rotation=Quaternion.Slerp(initialYaw,finalYaw,turnAmount);
        var targetRotation=Quaternion.LookRotation(faceTarget-eye.position,Vector3.up);
        // Use the final body orientation as the reference for the camera's pitch.
        var targetParent=finalYaw*Quaternion.Inverse(viewer.rotation)*eye.parent.rotation;
        eye.localRotation=Quaternion.Slerp(initialPitch,Quaternion.Inverse(targetParent)*targetRotation,turnAmount);
        float focusAmount=Mathf.SmoothStep(0,1,(revealTime-.49f)/1.04f);
        lens.fieldOfView=Mathf.Lerp(initialFov,Mathf.Min(43,initialFov),focusAmount);
        Rattle(ward);
        if(revealTime>=Mathf.Max(3.38f,.78f+(howl?howl.length:0f))){
            GateAngle(0);
            if(watcherFinish)watcherFinish.SetFloat("_Pull",0);
            escaped=true;
            finished=Time.unscaledTime;
        }
    }

    void RestoreReveal(){
        if(!viewer)return;
        viewer.rotation=initialYaw;
        if(lens){
            lens.transform.localRotation=initialPitch;
            lens.fieldOfView=initialFov;
        }
        if(watcher)Object.Destroy(watcher.gameObject);
        patientRig=null;
        viewer=null;
    }

    // The local origin is the blade tip, +Z points through the actual keyway.
    void MakeKey(){
        key=Group(mount,"Player key",Vector3.zero);
        void Paint(Transform t)=>painted.Add(t.GetComponent<MeshRenderer>());
        Part(key,steel,new Vector3(0,0,-.046f),new Vector3(.008f,.009f,.092f));
        for(int i=0;i<4;i++){
            float h=i%2==0?.014f:.009f;
            Part(key,steel,new Vector3(0,-h*.5f,-.006f-i*.011f),new Vector3(.006f,h,.006f));
        }
        Paint(Part(key,steel,new Vector3(0,0,-.067f),new Vector3(.019f,.018f,.009f)));
        Paint(Part(key,steel,new Vector3(0,0,-.082f),new Vector3(.026f,.013f,.016f)));
        for(int i=0;i<20;i++){
            float a=i*Mathf.PI/10;
            Vector3 p=new Vector3(.032f*Mathf.Cos(a),0,-.113f+.026f*Mathf.Sin(a));
            var rim=Part(key,steel,p,new Vector3(.009f,.01f,.011f));
            rim.localRotation=Quaternion.Euler(0,-a*Mathf.Rad2Deg,0);
            Paint(rim);
        }
    }

    void Select(int next){
        if(slot<0){
            savedPosition=lens.transform.localPosition;
            savedRotation=lens.transform.localRotation;
            savedNear=lens.nearClipPlane;
            savedFov=lens.fieldOfView;
            lens.nearClipPlane=Mathf.Min(.018f,savedNear);
            movement.enabled=false;
        }
        fromPosition=lens.transform.position;
        fromRotation=lens.transform.rotation;
        fromFov=lens.fieldOfView;
        slot=next;
        focus=depth=turn=0;
        aligned=seated=false;
        offset=new Vector2(next%2==0?-.046f:.046f,next%3==0?.03f:-.025f);
        if(!key)MakeKey();
        key.SetParent(cores[slot],false);
        key.SetLocalPositionAndRotation(new Vector3(offset.x,offset.y,-.15f),Quaternion.identity);
        foreach(var part in painted)part.sharedMaterial=colours[slot];
        key.gameObject.SetActive(false);
    }

    public void Leave(){
        if(movement)movement.SetCourtyardRun(false);
        if(stage==ExitStage.Caught)ClearCapture();
        if(stage==ExitStage.Ambush){EndAmbush();BeginHunt();}
        if(slot<0)return;
        if(key)key.gameObject.SetActive(false);
        if(cores[slot] && !Unlocked)cores[slot].localRotation=Quaternion.identity;
        if(lens){
            lens.transform.SetLocalPositionAndRotation(savedPosition,savedRotation);
            lens.nearClipPlane=savedNear;
            lens.fieldOfView=savedFov;
        }
        slot=-1;
        if(movement)movement.enabled=true;
        near=false;
    }

    void WorkLock(Gamepad pad,WardProgress ward,int next){
        if(pad==null || pad.buttonEast.wasPressedThisFrame){Leave();return;}
        if(fallen[slot]){
            WatchDrop(next);
            return;
        }
        float dt=Time.deltaTime;
        var core=cores[slot];
        var body=core.parent;
        focus=Mathf.Min(1,focus+dt/FocusTime);
        float blend=Mathf.SmoothStep(0,1,focus);
        var view=body.TransformPoint(.144f,.139f,-.52f);
        var aim=body.TransformPoint(0,.008f,-.11f);
        var rotation=Quaternion.LookRotation(aim-view,body.up);
        lens.transform.SetPositionAndRotation(Vector3.Lerp(fromPosition,view,blend),
            Quaternion.Slerp(fromRotation,rotation,blend));
        lens.fieldOfView=Mathf.Lerp(fromFov,44,blend);
        if(focus<.7f)return;
        key.gameObject.SetActive(true);
        if(Unlocked){
            float elapsed=Time.time-unlockedAt;
            float back=Mathf.SmoothStep(0,1,(elapsed-.18f)/.3f);
            key.localPosition=Vector3.forward*Mathf.Lerp(Travel-TipGap,-.17f,back);
            if(elapsed>.48f)key.gameObject.SetActive(false);
            return;
        }
        if(focus<1){
            key.localPosition=new Vector3(offset.x,offset.y,Mathf.Lerp(-.15f,-TipGap,(focus-.7f)/.3f));
            return;
        }
        if(!aligned){
            offset+=pad.leftStick.ReadValue()*(dt*.108f);
            offset.x=Mathf.Clamp(offset.x,-.08f,.08f);
            offset.y=Mathf.Clamp(offset.y,-.044f,.044f);
            if(offset.magnitude<=.013f)aligned=true;
        }
        if(aligned && !seated){
            offset=Vector2.MoveTowards(offset,Vector2.zero,dt*.17f);
            float push=offset.sqrMagnitude<.000001f?Mathf.Clamp01(pad.rightTrigger.ReadValue()/.88f):0;
            depth=Mathf.MoveTowards(depth,push,dt*3.4f);
            if(depth>=1){
                seated=true;
                if(ward.bolt)sound.PlayOneShot(ward.bolt,ward.volume*.45f);
            }
        }
        key.localPosition=new Vector3(offset.x,offset.y,depth*Travel-TipGap);
        if(!seated)return;
        turn=Mathf.Clamp01(turn+pad.rightStick.x.ReadValue()*dt*2.45f);
        core.localRotation=Quaternion.Euler(0,0,-90*turn);
        if(turn>=1){
            lift[slot]=.001f;
            remaining--;
            unlockedAt=Time.time;
            if(remaining==0)releaseAt=Time.time+1.08f;
            releaseView=view;
            releaseAim=aim;
            if(ward.release)sound.PlayOneShot(ward.release,ward.volume);
        }
    }

    void Drop(int index,WardProgress ward){
        var body=shackles[index].parent;
        if(key && key.IsChildOf(body)){
            key.gameObject.SetActive(false);
            key.SetParent(mount,false);
        }
        // Clear the rail and remain visible when the doors open and hide the mount.
        body.SetParent(entrance,true);
        body.position-=entrance.forward*.085f;
        var falling=fallen[index]=body.gameObject.AddComponent<WardPadlockImpact>();
        falling.Release(ward.player,impact,ward.volume,index);
    }

    void WatchDrop(int next){
        var falling=fallen[slot];
        float elapsed=Time.time-unlockedAt;
        float pan=Mathf.SmoothStep(0,1,(elapsed-.49f)/.4f);
        var view=releaseView-entrance.forward*(.64f*pan);
        var aim=Vector3.Lerp(releaseAim,falling.transform.position,Mathf.Clamp01((elapsed-.49f)*6));
        if(remaining==0){
            float wide=Mathf.SmoothStep(0,1,(elapsed-.51f)/.56f);
            view=Vector3.Lerp(view,entrance.TransformPoint(0,1.24f,-2.42f),wide);
            aim=Vector3.Lerp(aim,entrance.TransformPoint(0,.91f,-.17f),wide);
        }
        lens.transform.SetPositionAndRotation(view,Quaternion.LookRotation(aim-view,Vector3.up));
        lens.fieldOfView=44+11*pan;
        if(remaining==0){
            if(hardwareDropped && Time.time>=releaseAt+.81f)Leave();
            return;
        }
        // Avoid trapping the player in the close-up if a floor collider is missing.
        if((falling.LandedAt>=0 && Time.time-falling.LandedAt>.19f) || elapsed>1.65f){
            if(next<0)Leave();else Select(next);
        }
    }

    public void Tick(WardProgress ward,Transform eye,WardKeyRing ring,HashSet<string> wins,
                     SeveredHunt hunt,bool visible)
    {
        if(!mount || Time.timeScale<=0)return;
        if(!hardwareDropped && releaseAt>=0 && Time.time>=releaseAt)DropHardware(ward);
        var pad=Gamepad.current;
        if(!lens)lens=eye.GetComponent<Camera>();
        if(!movement)movement=ward.player.GetComponent<PlayerMovement>();
        if(escaped){
            if(Time.unscaledTime-finished>1.2f && pad?.buttonEast.wasPressedThisFrame==true){
                escaped=false;
                stage=ExitStage.Returned;
                RestoreReveal();
                SetDoors(99);
                SetGate(1);
                gateAudio.Stop();
                ward.player.enabled=false;
                ward.player.transform.position=entrance.TransformPoint(0,.1f,-1.75f);
                ward.player.enabled=true;
                movement.enabled=true;
            }
            return;
        }
        if(opening){
            Outside(ward,eye,pad,visible && !ring.IsOpen);
            // The pounce evaluates its pose first, then aims the camera at the skinned head.
            if(stage!=ExitStage.Caught)patientRig?.Tick();
            bool running=stage==ExitStage.Yard && pursuer && courtyard!=null;
            railDistance=running?WardCourtyard.NextRail(entrance.InverseTransformPoint(ward.player.bounds.center).z):float.PositiveInfinity;
            movement.SetCourtyardRun(running && (railDistance<6.8f || movement.Jumping));
            needsJump=running && railDistance<4.9f && !movement.Jumping;
            return;
        }
        var delta=mount.TransformPoint(0,1.16f,0)-eye.position;
        near=visible && !ring.IsOpen && delta.sqrMagnitude<6.25f &&
            Vector3.Dot(eye.forward,delta.normalized)>.55f;
        remaining=0;
        int available=-1;
        bool releasing=false;
        for(int i=0;i<shackles.Length;i++){
            if(lift[i]==0){
                remaining++;
                bool owned=i==shackles.Length-1?ring.BrassReady(hunt):ring.Owns(wins,WardKeyRing.keys[i].id);
                if(owned && available<0)available=i;
                continue;
            }
            if(lift[i]>=1)continue;
            lift[i]=Mathf.Min(1,lift[i]+Time.deltaTime*2f);
            shackles[i].localPosition=new Vector3(-.058f,.053f*Mathf.Clamp01(lift[i]*2),0);
            shackles[i].localRotation=Quaternion.Euler(0,66*Mathf.Clamp01(lift[i]*2-1),0);
            if(lift[i]>=1)Drop(i,ward);
            else releasing=true;
        }
        if(slot>=0){WorkLock(pad,ward,available);return;}
        canInsert=available>=0;
        if(!near || pad?.buttonWest.wasPressedThisFrame!=true)return;
        if(available>=0){Select(available);return;}
        if(remaining>0){
            if(Time.time>=rattle && ward.handle)sound.PlayOneShot(ward.handle,ward.volume);
            rattle=Time.time+.8f;
            return;
        }
        if(releasing || !hardwareDropped || Time.time<releaseAt+.65f || !BuildDoors())return;
        if(creak)sound.PlayOneShot(creak,ward.volume*1.25f);
        else if(ward.release)sound.PlayOneShot(ward.release,ward.volume);
        mount.gameObject.SetActive(false);
        opening=true;
        near=false;
    }
    bool canInsert;
    void DrawInsertion(float w,float h){
        float s=Mathf.Min(w/650f,h/740f);
        bool brass=slot==WardKeyRing.keys.Length;
        Color tint=brass?WardKeyRing.brass:WardKeyRing.keys[slot].color;
        string name=brass?"Brass":WardKeyRing.keys[slot].name;
        string hint=Unlocked?"Unlocked":focus<1?"Inspecting lock":
            !aligned?"Left stick   /   Guide the tip into the keyhole":
            !seated?(WardKeyRing.PlayStation?"R2":"RT")+"   /   Push the key in":"Right stick   /   Push right to turn";
        float x=w*.5f-242*s,y=h-115*s;
        WardProgress.Fill(new Rect(x,y,484*s,91*s),new Color(.024f,.026f,.03f,.92f));
        caption.fontSize=Mathf.RoundToInt(16*s);
        caption.normal.textColor=tint;
        GUI.Label(new Rect(x,y+6*s,484*s,30*s),name+" lock     /     "+(shackles.Length-remaining)+" / "+shackles.Length+" open",caption);
        caption.normal.textColor=Color.white;
        caption.fontSize=Mathf.RoundToInt(19*s);
        GUI.Label(new Rect(x,y+34*s,484*s,30*s),hint,caption);
        caption.fontSize=Mathf.RoundToInt(13*s);
        GUI.Label(new Rect(x,y+62*s,484*s,24*s),(WardKeyRing.PlayStation?"Circle":"B")+"   /   Back",caption);
        float progress=Unlocked?1:seated ? .65f+turn*.35f:aligned ? .33f+depth*.32f:0;
        WardProgress.Fill(new Rect(x,y,484*s*progress,3*s),tint);
    }

    public bool Draw(){
        if(stage==ExitStage.Ambush)return true;
        bool chasing=stage==ExitStage.Yard && pursuer && !gatePrompt;
        bool caught=stage==ExitStage.Caught;
        if(!chasing && !caught && !near && !gatePrompt && !escaped && slot<0)return false;
        int depth=GUI.depth;
        GUI.depth=-100;
        caption ??=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold};
        float w=Screen.width,h=Screen.height;
        float s=Mathf.Min(w/700f,h/780f);
        bool sony=WardKeyRing.PlayStation;
        string interact=sony?"Square":"X";
        if(caught)DrawPounce(w,h,s);
        else if(chasing){
            caption.fontSize=Mathf.RoundToInt(18*s);
            caption.normal.textColor=new Color(1,.84f,.7f);
            var banner=new Rect(w*.5f-195*s,h*.78f,390*s,42*s);
            WardProgress.Fill(banner,new Color(.04f,.008f,.008f,.88f));
            bool takeoff=needsJump && railDistance<(movement.Sprinting?3.35f:1.87f);
            if(takeoff)caption.normal.textColor=new Color(1,.78f,.29f);
            string jump=sony?"Cross (×)":"A";
            GUI.Label(banner,takeoff?jump+"   /   JUMP NOW":needsJump?
                "Barrier ahead    /    "+jump+" to jump":
                movement.Sprinting?"RUN TO THE GATE":"RUN   /   Click left stick to sprint",caption);
        }
        else if(slot>=0)DrawInsertion(w,h);
        else if(escaped){
            float t=Time.unscaledTime-finished;
            WardProgress.Fill(new Rect(0,0,w,h),new Color(0,0,0,Mathf.Clamp01(t*1.6f)));
            if(t>.55f){
                caption.fontSize=Mathf.RoundToInt(38*s);
                caption.normal.textColor=WardKeyRing.brass;
                GUI.Label(new Rect(0,h*.5f-60*s,w,64*s),"YOU ESCAPED",caption);
                caption.fontSize=Mathf.RoundToInt(17*s);
                if(t>1.2f)GUI.Label(new Rect(0,h*.5f+16*s,w,36*s),(sony?"Circle":"B")+"   /   Return to the ward",caption);
            }
        }else{
            caption.fontSize=Mathf.RoundToInt(17*s);
            caption.normal.textColor=WardKeyRing.brass;
            var rect=new Rect(w*.5f-214*s,h*.73f,428*s,40*s);
            WardProgress.Fill(rect,new Color(.04f,.03f,.03f,.94f));
            GUI.Label(rect,gatePrompt?interact+"   /   Open gate":remaining==0?(hardwareDropped && Time.time>=releaseAt+.65f?interact+"   /   Open double doors":"Releasing chains"):canInsert?interact+"   /   Insert keys":
                "Exit locked   /   "+remaining+(remaining==1?" key missing":" keys missing")+"   /   "+WardKeyRing.CollectionButton+" for keys",caption);
        }
        GUI.depth=depth;
        return caught || escaped || slot>=0;
    }

    public void Dispose(){
        RestoreReveal();
        Leave();
        if(original)original.enabled=true;
        if(originalSolid)originalSolid.enabled=true;
        if(assembly)Object.Destroy(assembly.gameObject);
        if(impactShade)Object.Destroy(impactShade);
        courtyard?.Dispose();
        if(sound)Object.Destroy(sound.gameObject);
        if(mount)Object.Destroy(mount.gameObject);
        if(hardwareDropped && fasteners)Object.Destroy(fasteners.gameObject);
        foreach(var lockBody in fallen)if(lockBody)Object.Destroy(lockBody.gameObject);
        foreach(var mesh in parts)Object.Destroy(mesh);
        foreach(var material in materials)Object.Destroy(material);
    }
}
