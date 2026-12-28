using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

internal sealed partial class WardEscape
{
    const float TriggerZ = 7.5f;
    const float TrailLead = 5.25f;
    const float IntroDuration = 1.85f;
    const float GateDepth = .946f;
    const float GateCentre = .0958f;
    readonly Queue<Vector3> trail = new();
    Vector3 lastSample;
    Transform pursuer;
    AudioSource chaseSource;
    AudioClip howl, snarl, footstep;
    Material watcherFinish;
    Mesh patient;
    Patient17Rig patientRig;
    float chaseStarted;
    float introTime, introFov;
    Quaternion introPitch, introStart;
    bool introSeen, introHowled, gateHowled, sprintBeforeReveal;
    float railDistance=float.PositiveInfinity;
    bool needsJump;
    const float LeapRange=2.98f;
    int clang;

    void LoadPatient(){
        patient=Resources.Load<Mesh>("Patient17");
        var shader=Resources.Load<Shader>("Patient17Skin");
        if(!patient || !shader || !shader.isSupported){
            Debug.LogError("Patient 17 unavailable. Check the .p17 importer and Patient17Skin shader.");
            return;
        }
        watcherFinish=new Material(shader);
        materials.Add(watcherFinish);
    }

    Transform Monster(bool atGate){
        if(!patient || !watcherFinish)return null;
        var actor=Group(assembly,atGate?"Patient 17 - gate":"Patient 17 - pursuit",Vector3.zero);
        patientRig=new Patient17Rig(actor,patient,watcherFinish,atGate);
        watcherFinish.SetFloat("_Grip",atGate?1:0);
        watcherFinish.SetFloat("_Pull",0);
        return actor;
    }

    void BeginHunt(){
        stage=ExitStage.Yard;
        chaseStarted=Time.time;
        patientRig.Crouch(1);
    }

    // The first attempt gets a short look back. No movement or contact damage during the shot.
    void Ambush(WardProgress ward,Transform eye,Gamepad pad){
        introTime+=Time.deltaTime;
        float drop=Mathf.SmoothStep(0,1,(introTime-1.05f)/.58f);
        patientRig.Crouch(drop);
        float turn=Mathf.SmoothStep(0,1,introTime/.48f);
        float back=Mathf.SmoothStep(0,1,(introTime-1.32f)/(IntroDuration-1.32f));
        float push=Mathf.SmoothStep(0,1,(introTime-.31f)/.64f)*(1-back);
        var aim=pursuer.TransformPoint(0,1.93f-drop*.82f,.6f+drop*.18f);
        var focusWolf=Quaternion.LookRotation(aim-eye.position,Vector3.up);
        var look=Quaternion.Slerp(introStart,focusWolf,turn);
        eye.rotation=Quaternion.Slerp(look,eye.parent.rotation*introPitch,back);
        lens.fieldOfView=Mathf.Lerp(introFov,Mathf.Min(34, introFov),push);
        if(!introHowled && introTime>=.51f){
            introHowled=true;
            ward.Shock();
            patientRig.Call(howl,ward.volume*.87f);
        }
        if(introTime>=IntroDuration || pad?.buttonSouth.wasPressedThisFrame==true){
            EndAmbush();
            BeginHunt();
        }
    }

    void EndAmbush(){
        if(stage!=ExitStage.Ambush)return;
        if(lens){
            lens.transform.localRotation=introPitch;
            lens.fieldOfView=introFov;
        }
        if(movement){
            movement.enabled=true;
            movement.ResumeSprint(sprintBeforeReveal);
        }
    }

    // Keep the trail planar. Only the visible body rises over the trolley or pipes.
    void MovePatient(Vector3 destination,WardProgress ward){
        Vector3 from=pursuer.localPosition;
        from.y=destination.y=.002f;
        float vault=courtyard!=null?WardCourtyard.Vault(destination.z):0;
        patientRig.Vault(vault);
        patientRig.Advance(Vector3.Distance(from,destination),chaseSource,footstep,ward.volume);
        pursuer.localPosition=destination+Vector3.up*(1.035f*vault);
    }

    // Follow sampled footsteps so turns around monuments remain playable.
    void Pursue(WardProgress ward,Vector3 p){
        p.y=.002f;
        if(trail.Count==0 || (lastSample-p).sqrMagnitude>.0625f){
            trail.Enqueue(p);
            lastSample=p;
        }
        while(trail.Count>160)trail.Dequeue();
        if(!pursuer){
            if(p.z<TriggerZ || !watcherFinish)return;
            // Shorten a long lead without spawning on top of a player who doubled back.
            while(trail.Count>1 && Vector3.Distance(trail.Peek(),p)>TrailLead)trail.Dequeue();
            var start=trail.Peek();
            if(Vector3.Distance(start,p)<4.6f){
                start=new Vector3(0,.002f,2.65f);
                trail.Clear();
                trail.Enqueue(p);
            }
            pursuer=Monster(false);
            if(!pursuer)return;
            pursuer.localPosition=start;
            pursuer.localRotation=Quaternion.LookRotation(p-start);
            chaseSource=Group(pursuer,"Paw impacts",Vector3.up*.16f).gameObject.AddComponent<AudioSource>();
            chaseSource.playOnAwake=false;
            chaseSource.spatialBlend=.92f;
            chaseSource.minDistance=5;
            chaseSource.dopplerLevel=0;
            if(!introSeen && lens){
                introSeen=true;
                stage=ExitStage.Ambush;
                sprintBeforeReveal=movement.Sprinting;
                movement.enabled=false;
                introTime=0;
                introFov=lens.fieldOfView;
                introPitch=lens.transform.localRotation;
                introStart=lens.transform.rotation;
                return;
            }
            patientRig.Call(howl,ward.volume*.67f);
            BeginHunt();
        }
        var at=pursuer.localPosition;
        at.y=.002f;
        float elapsed=Time.time-chaseStarted;
        float speed=Mathf.SmoothStep(6.25f,6.85f,elapsed/2.6f);
        float travel=Time.deltaTime*speed;
        while(trail.Count>0 && travel>0){
            var goal=trail.Peek();
            float distance=Vector3.Distance(at,goal);
            if(distance>travel){at=Vector3.MoveTowards(at,goal,travel);break;}
            at=goal;
            travel-=distance;
            trail.Dequeue();
        }
        MovePatient(at,ward);
        if((p-at).sqrMagnitude>.001f)pursuer.localRotation=Quaternion.LookRotation(p-at);
        // Commit only in clear leaping range. A gravestone can still block the attack.
        if((at-p).sqrMagnitude<LeapRange*LeapRange && elapsed>.69f &&
           !movement.Jumping && lens && ClearPounce(ward))
            BeginPounce(ward);
    }

    // Keep the player capsule still. Resolve the leap against the eye's actual position.
    const float Launch=.29f, Contact=.705f, Landing=.865f, Bite=1.182f, Retry=2.06f;
    float captureTime, viewFov, viewNear, landingFloor;
    bool landed, bitten;
    Texture2D impactShade;
    Vector3 attackStart, attackAxis, attackEnd, viewLocal, viewOrigin;
    Quaternion viewRotation, viewStart, attackLook;

    static float CaptureEase(float from,float to,float t) =>
        Mathf.SmoothStep(0,1,Mathf.InverseLerp(from,to,t));

    bool ClearPounce(WardProgress ward){
        Vector3 from=pursuer.TransformPoint(0,.94f,.15f);
        if(!Physics.Linecast(from,ward.player.bounds.center,out var hit,
            Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))return true;
        return hit.collider==ward.player || hit.transform.IsChildOf(ward.player.transform);
    }

    void BeginPounce(WardProgress ward){
        stage=ExitStage.Caught;
        gatePrompt=false;
        movement.enabled=false;
        captureTime=0;
        landed=bitten=false;
        chaseSource.Stop();
        patientRig.Halt();
        patientRig.Call(snarl,ward.volume,false);

        var eye=lens.transform;
        viewOrigin=eye.position;
        viewLocal=eye.localPosition;
        viewRotation=eye.localRotation;
        viewStart=eye.rotation;
        viewFov=lens.fieldOfView;
        viewNear=lens.nearClipPlane;
        lens.nearClipPlane=Mathf.Min(.026f,viewNear);

        attackStart=pursuer.localPosition;
        var target=entrance.InverseTransformPoint(viewOrigin);
        landingFloor=Mathf.Max(.002f,entrance.InverseTransformPoint(
            ward.player.bounds.center-Vector3.up*ward.player.bounds.extents.y).y);
        var forward=Vector3.ProjectOnPlane(target-attackStart,Vector3.up);
        attackAxis=forward.sqrMagnitude>.01f?forward.normalized:pursuer.localRotation*Vector3.forward;
        target.y=landingFloor;
        attackEnd=target-attackAxis*1.275f;
        pursuer.localRotation=Quaternion.LookRotation(attackAxis);
        attackLook=Quaternion.LookRotation(pursuer.TransformPoint(0,.98f,.65f)-viewOrigin,Vector3.up);
    }

    void UpdatePounce(WardProgress ward){
        if(!pursuer || !lens){ResetChase(ward);return;}
        captureTime+=Time.deltaTime;
        float t=captureTime;
        float coil=CaptureEase(0,Launch,t)*(1-CaptureEase(Launch,Launch+.115f,t));
        float f=Mathf.InverseLerp(Launch,Landing,t);
        float arc=4*f*(1-f);
        float reach=CaptureEase(Launch,Contact-.095f,t)*(1-CaptureEase(Contact,Landing+.045f,t));
        float pin=CaptureEase(Contact-.045f,Landing+.042f,t);
        float strike=CaptureEase(Bite-.137f,Bite,t)*(1-CaptureEase(Bite+.075f,Bite+.29f,t));
        float gape=CaptureEase(Launch-.038f,Contact,t)*(1-CaptureEase(Bite-.047f,Bite+.018f,t));
        patientRig.Pounce(coil,reach,pin,strike,gape);

        // Weight back on the haunches, then launch. The front paws hit before the rear feet.
        var takeoff=attackStart-attackAxis*(.235f*CaptureEase(0,Launch,t));
        var root=Vector3.Lerp(takeoff,attackEnd,f);
        root.y+=.598f*arc;
        pursuer.localPosition=root+attackAxis*(.128f*strike);
        patientRig.Tick();

        var eye=lens.transform;
        var low=entrance.InverseTransformPoint(viewOrigin);
        low.y=landingFloor+.49f;
        float drop=CaptureEase(Contact-.023f,Landing,t);
        float recoil=CaptureEase(Landing,Landing+.084f,t)*(1-CaptureEase(Landing+.084f,Bite-.13f,t));
        eye.position=Vector3.Lerp(viewOrigin,entrance.TransformPoint(low),drop)+Vector3.up*(.061f*recoil);
        // Turn before takeoff. Once the face fills the view, aim between the actual moving jaws.
        var turn=Quaternion.Slerp(viewStart,attackLook,CaptureEase(0,Launch-.018f,t));
        Vector3 aim=Vector3.Lerp(patientRig.Eyes,patientRig.Mouth,CaptureEase(Contact-.065f,Bite-.073f,t));
        var track=Quaternion.LookRotation(aim-eye.position,Vector3.up);
        eye.rotation=Quaternion.Slerp(turn,track,CaptureEase(.159f,Launch,t))
            *Quaternion.Euler(-5*recoil,0,-17*drop+9*recoil+13*strike);
        float lockOn=Mathf.Lerp(viewFov,49f,CaptureEase(0,Launch,t));
        lens.fieldOfView=Mathf.Lerp(lockOn,84f,CaptureEase(Launch+.12f,Contact,t))-14*strike;

        if(!landed && t>=Contact){
            landed=true;
            ward.Shock();
            if(footstep)chaseSource.PlayOneShot(footstep,ward.volume*1.34f);
        }
        if(!bitten && t>=Bite){
            bitten=true;
            ward.Shock();
            if(ward.wet)chaseSource.PlayOneShot(ward.wet,ward.volume*1.48f);
        }
        if(t>=Retry)ResetChase(ward);
    }


    void RestorePounce(){
        if(stage!=ExitStage.Caught)return;
        if(lens){
            lens.transform.SetLocalPositionAndRotation(viewLocal,viewRotation);
            lens.nearClipPlane=viewNear;
            lens.fieldOfView=viewFov;
        }
        if(movement)movement.enabled=true;
    }

    Texture2D ImpactShade(){
        if(impactShade)return impactShade;
        const int size=128;
        var pixels=new Color32[size*size];
        for(int y=0;y<size;y++)
            for(int x=0;x<size;x++){
                float u=2f*x/(size-1)-1, v=2f*y/(size-1)-1;
                float edge=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.065f,1.18f,u*u+v*v));
                pixels[y*size+x]=new Color32(255,255,255,(byte)(255*edge));
            }
        impactShade=new Texture2D(size,size,TextureFormat.RGBA32,false){
            name="Pounce peripheral shadow",wrapMode=TextureWrapMode.Clamp
        };
        impactShade.SetPixels32(pixels);
        impactShade.Apply(false,true);
        return impactShade;
    }

    void DrawPounce(float w,float h,float scale){
        float t=captureTime;
        var screen=new Rect(0,0,w,h);
        if(t<Bite+.18f){
            float rush=CaptureEase(Launch,Contact,t);
            float hit=rush*(1-CaptureEase(Contact,Landing+.08f,t));
            var old=GUI.color;
            GUI.color=new Color(.20f*hit,0,.008f,.18f+.45f*rush+.3f*hit);
            GUI.DrawTexture(screen,ImpactShade());
            GUI.color=old;
        }
        if(t<Bite)return;
        float fade=CaptureEase(Bite+.04f,Bite+.18f,t);
        float flash=1-CaptureEase(Bite,Bite+.16f,t);
        WardProgress.Fill(new Rect(0,0,w,h),new Color(.48f*flash,.012f*flash,.006f*flash,Mathf.Max(fade,.62f*flash)));
        if(fade<1)return;
        caption.fontSize=Mathf.RoundToInt(18*scale);
        caption.normal.textColor=new Color(1,.84f,.7f);
        GUI.Label(new Rect(0,h*.5f-21*scale,w,42*scale),"Caught   /   Retrying courtyard",caption);
    }


    void ClearCapture(){
        RestorePounce();
        if(pursuer)Object.Destroy(pursuer.gameObject);
        pursuer=null;
        patientRig=null;
        trail.Clear();
        stage=ExitStage.Yard;
    }

    void ResetChase(WardProgress ward){
        ClearCapture();
        float feet=ward.player.bounds.min.y;
        float height=ward.player.transform.position.y-feet;
        ward.player.enabled=false;
        ward.player.transform.SetPositionAndRotation(entrance.TransformPoint(0,0,2.25f)+Vector3.up*(height+.035f),entrance.rotation);
        ward.player.enabled=true;
    }

    void SolidLeaf(Transform hinge,float sign){
        // Opaque reverse faces for the single-sided asylum door mesh.
        var timber=Metal(new Color(.36f,.218f,.123f));
        var trim=Metal(new Color(.21f,.124f,.075f));
        Part(hinge,trim,new Vector3(sign*.475f,1.02f,0),new Vector3(.95f,2.04f,.033f));
        for(int i=0;i<12;i++){
            float u=(i+.5f)/12;
            float x=sign*.95f*u;
            float height=2.07f+.64f*Mathf.Sqrt(1-(1-u)*(1-u));
            Part(hinge,timber,new Vector3(x,height*.5f,.018f),new Vector3(.0792f,height,.024f));
        }
        foreach(float y in new[]{.14f,1.16f,2.01f})
            Part(hinge,trim,new Vector3(sign*.475f,y,.04f),new Vector3(.94f,.098f,.035f));
        foreach(float edge in new[]{.048f,.9f})
            Part(hinge,trim,new Vector3(sign*edge,1.04f,.04f),new Vector3(.088f,2.08f,.034f));
        Part(hinge,black,new Vector3(sign*.86f,1.02f,.063f),new Vector3(.09f,.24f,.027f));
        Part(hinge,steel,new Vector3(sign*.86f,1.043f,.108f),new Vector3(.068f,.068f,.09f),PrimitiveType.Sphere);
    }

    void Rattle(WardProgress ward){
        float t=revealTime-.7f;
        if(t<0 || !watcher)return;
        if(!gateHowled){
            gateHowled=true;
            ward.Shock();
            patientRig.Call(howl,ward.volume*1.55f);
        }
        float strength=Mathf.Clamp01(1-t*.39f);
        float pull=Mathf.Abs(Mathf.Sin(t*14.5f))*strength;
        GateAngle(3.15f*pull);
        watcherFinish.SetFloat("_Pull",Mathf.Sin(3.15f*Mathf.Deg2Rad*pull));
        if(t>=clang*.217f && clang<9){
            clang++;
            if(impact)gateAudio.PlayOneShot(impact,ward.volume*.47f*strength);
            if(clang==4 || clang==7)ward.Shock();
        }
    }
}
