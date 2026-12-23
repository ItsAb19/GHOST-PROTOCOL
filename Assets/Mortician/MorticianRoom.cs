using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;
using System;

[DefaultExecutionOrder(-100)]
public sealed partial class MorticianRoom:MonoBehaviour {
    PatientSurgeryManager manager;
    EquipmentSelection tools;
    TheatreSettings cfg;
    TheatreRules rules;
    PlayerMovement movement;
    CharacterController capsule;
    Transform player,eye,beast;
    MorticianView actor;
    Vector3 initialView,entry,prev,centre,home;
    Quaternion initialRotation,homeRot;
    Vector3 baseCenter;
    float baseHeight,stepTimer,searchTimer,walkTimer,deadTime,quietTimer,throwDelay,noticeEnd;
    bool crouch,inside,dead,done,hasSpawn,frozen,wasEnabled;
    int panel=-1,focus=-1,choice,lastState,way;
    float clickDelay,stickDelay,fxTime;
    string message="";
    const float Floor=3.8184f;
    readonly TheatreGrid grid=new TheatreGrid(34,24);
    readonly List<Vector3> route=new List<Vector3>();
    readonly List<Material> materials=new List<Material>();
    Vector3 destination;
    float repath;
    Gamepad pad;
    static Vector3 Ground(Vector3 p)=>new Vector3(p.x,Floor,p.z);
    static bool InRoom(Vector3 p)=>p.x>-16.26f && p.x< -7.05f && p.z> -13.69f && p.z< -6.81f && p.y>3.78f && p.y<6.94f;
    static float Dist(Vector3 a,Vector3 b)=>Vector3.Distance(Ground(a),Ground(b));
    public static MorticianRoom Install(PatientSurgeryManager owner){
        var ctl=GameObject.FindWithTag("Player");
        var mesh=Resources.Load<TextAsset>("Mortician/Mortician");
        var shader=Resources.Load<Shader>("Mortician/Patient");
        var trigger=owner.surgeryTrigger;
        if(!owner.roomOne.enabled || !trigger || !trigger.equipmentManager || !ctl || !mesh || !shader)return null;
        var picker=trigger.equipmentManager.GetComponent<EquipmentSelection>();
        if(!picker || picker.equipmentNames.Length!=5 || picker.correctEquipment.Length!=5 || !ctl.GetComponent<PlayerMovement>())return null;
        var go=new GameObject("Room 1 • The Mortician");
        var room=go.AddComponent<MorticianRoom>();
        try{
            room.manager=owner;room.cfg=owner.roomOne;room.rules=new TheatreRules(room.cfg);room.tools=picker;
            room.player=ctl.transform;room.eye=ctl.GetComponentInChildren<Camera>().transform;
            room.movement=ctl.GetComponent<PlayerMovement>();room.capsule=ctl.GetComponent<CharacterController>();
            room.baseHeight=room.capsule.height;room.baseCenter=room.capsule.center;room.initialView=room.eye.localPosition;
            room.Build(mesh,shader);
            trigger.managed=true;trigger.equipmentManager.SetActive(false);
            if(trigger.instructionPanel)trigger.instructionPanel.SetActive(false);
            if(trigger.selectionPanel)trigger.selectionPanel.SetActive(false);
            if(owner.monsterModel)owner.monsterModel.SetActive(false);
            Debug.Log("Room 1: Mortician ready, five tools, four stations.");
            return room;
        }catch(Exception e){Debug.LogException(e);Destroy(go);return null;}
    }
    Vector3 Cell(int i)=>new Vector3(-15.8f+(i%34)*.247f,Floor,-13.21f+(i/34)*.253f);
    int Index(Vector3 p)=>Mathf.Clamp(Mathf.RoundToInt((p.x+15.8f)/.247f),0,33)+34*Mathf.Clamp(Mathf.RoundToInt((p.z+13.21f)/.253f),0,23);
    bool Blocked(Vector3 p){
        foreach(var c in Physics.OverlapCapsule(p+Vector3.up*.31f,p+Vector3.up*1.64f,.243f,~0,QueryTriggerInteraction.Ignore)){
            if(c.transform.IsChildOf(player) || c.bounds.max.y<Floor+.13f)continue;
            return true;
        }
        return false;
    }
    void Map(){
        Physics.SyncTransforms();
        for(int i=0;i<grid.blocked.Length;i++)grid.blocked[i]=Blocked(Cell(i));
        var best=home;float cost=float.MaxValue;
        for(int i=0;i<grid.blocked.Length;i++)if(!grid.blocked[i]){
            float d=Dist(Cell(i),home);if(d<cost){cost=d;best=Cell(i);}
        }
        home=best;beast.position=home;homeRot=Quaternion.LookRotation(centre-home);beast.rotation=homeRot;
    }
    void Plan(Vector3 target){
        destination=target;route.Clear();way=0;
        foreach(int i in grid.Route(Index(beast.position),Index(target)))route.Add(Cell(i));
    }
    void Noise(Vector3 p,float volume,string sound){
        Play(sound,p,.72f);
        if(!rules.Hear(p.x,p.z,volume,Dist(beast.position,p)))return;
        if(rules.State>=2){Plan(Ground(p));searchTimer=1.4f;}
    }
    void Think(float dt){
        int state=rules.State;
        Vector3 heard=new Vector3(rules.lastX,Floor,rules.lastZ);
        if(state!=lastState){
            if(state==1)Play("Crack",beast.position,.7f);
            if(state==3)Play("Whisper",beast.position,.88f);
            if(state==4)Play("Shriek",beast.position,.97f);
            if(state<2)Plan(home);
            lastState=state;
        }
        bool cutting=state==0 && Dist(beast.position,home)<.08f;
        bool moving=state!=1 && way<route.Count && !cutting;
        if(moving && (repath-=dt)<=0){
            repath=.32f;
            if(Blocked(route[way])){var dest=destination;
                for(int i=0;i<grid.blocked.Length;i++)grid.blocked[i]=Blocked(Cell(i));
                Plan(dest);return;}
        }
        if(moving){
            float speed=state==4?cfg.chargeSpeed:state==3?cfg.aggressiveSpeed:cfg.cautiousSpeed;
            Vector3 v=route[way]-beast.position;
            if(v.sqrMagnitude>.00001f)beast.rotation=Quaternion.RotateTowards(beast.rotation,Quaternion.LookRotation(v),dt*255);
            beast.position=Vector3.MoveTowards(beast.position,route[way],dt*Mathf.Max(.3f,speed)*(.92f+.15f*Mathf.Sin(Time.time*5)));
            if(Dist(beast.position,route[way])<.015f)way++;
            if((walkTimer-=dt)<=0){walkTimer=.66f/Mathf.Max(.5f,speed);Play("Step",beast.position,.92f);}
        }else if(state>=2 && (searchTimer-=dt)<=0){
            searchTimer=state>=3?.48f:1.4f;
            var offset=UnityEngine.Random.insideUnitCircle*(state>=3?2.3f:1.35f);
            Plan(heard+new Vector3(offset.x,0,offset.y));
        }else if(cutting)beast.rotation=Quaternion.RotateTowards(beast.rotation,homeRot,dt*170);
        float angle=state==1?Vector3.SignedAngle(beast.forward,heard-beast.position,Vector3.up):0;
        actor.Animate(dt,cutting,moving,state,angle,false);
        if((quietTimer-=dt)<=0){
            quietTimer=UnityEngine.Random.Range(1.6f,3.3f);
            Play(cutting?(UnityEngine.Random.value>.5f?"Scrape":"Wet"):state>0?"Whisper":"Breath",beast.position,.52f);
        }
        if(inside && state==4 && Dist(player.position,beast.position)<.93f && Contact())Die();
    }
    bool Contact(){
        var origin=beast.position+Vector3.up*1.15f;
        Vector3 d=eye.position-origin;
        return !Physics.Raycast(origin,d.normalized,out var hit,d.magnitude,~0,QueryTriggerInteraction.Ignore) || hit.transform.IsChildOf(player);
    }
    void Freeze(bool value){
        if(frozen==value || !movement)return;
        frozen=value;
        if(value){wasEnabled=movement.enabled;movement.enabled=false;}
        else movement.enabled=wasEnabled;
    }
    void Duck(bool down){
        if(!capsule || crouch==down)return;
        crouch=down;float delta=down?Mathf.Min(.65f,baseHeight-2*capsule.radius):0;
        capsule.height=baseHeight-delta;capsule.center=baseCenter-Vector3.up*delta*.5f;
        eye.localPosition=initialView-Vector3.up*delta;
        movement.theatreSpeed=down?Mathf.Max(.45f,cfg.crouchSpeed):0;
    }
    void Notify(string text,float duration=3){message=text;noticeEnd=Time.time+duration;}
    void Close(){panel=-1;Freeze(false);}
    void Die(){
        Close();Duck(false);Freeze(true);dead=true;deadTime=0;initialRotation=eye.localRotation;
        Play("Shriek",eye.position,1);Vibrate(.88f);
    }
    void Retry(){
        StopAllCoroutines();records=0;focus=-1;fxTime=0;
        eye.localPosition=initialView;eye.localRotation=initialRotation;capsule.enabled=false;
        player.position=entry;capsule.enabled=true;prev=entry;dead=false;Freeze(false);
        rules=new TheatreRules(cfg);lastState=choice=0;route.Clear();way=0;beast.SetPositionAndRotation(home,homeRot);
        throwDelay=stepTimer=searchTimer=clickDelay=0;Vibrate(0);ResetProps();
        Notify("New shift   /   Move quietly. Click the right stick to crouch.",5);
    }
    public void Wrong(){
        Close();Noise(player.position,cfg.wrongInstrument,"Drop");
        Notify("Wrong instrument. Read the extraction chart. Stay still.",4);
    }
    void Update(){
        if(done || !player || !actor)return;
        pad=Gamepad.current;
        if(dead){
            deadTime+=Time.unscaledDeltaTime;
            if(deadTime<.85f){
                beast.rotation=Quaternion.LookRotation(Ground(player.position)-beast.position+Vector3.forward*.0001f);
                actor.Animate(Time.unscaledDeltaTime,false,false,4,0,true);
                Vector3 face=beast.position+Vector3.up*1.93f+beast.forward*.44f;
                eye.position=Vector3.Lerp(eye.position,face+beast.forward*.34f,Time.unscaledDeltaTime*11);
                eye.rotation=Quaternion.LookRotation(face-eye.position+Vector3.up*.001f);
            }else{Vibrate(0);if(pad!=null && (pad.buttonSouth.wasPressedThisFrame||pad.buttonEast.wasPressedThisFrame))Retry();}
            return;
        }
        if(Time.timeScale<=0){Vibrate(0);return;}
        bool now=InRoom(player.position);
        if(now!=inside){
            inside=now;prev=player.position;
            if(inside){
                if(!hasSpawn){entry=player.position;hasSpawn=true;Notify("It hunts by sound. R3 crouches. X / Square inspects. RB throws a cap.",8);}
                else Notify("Recover the tools and return to the blue tray.");
            }else{Close();Duck(false);Vibrate(0);}
            AudioActive(inside);
        }
        float dt=Time.deltaTime;
        if(!inside && !hasSpawn)return;
        rules.Tick(dt);
        if(inside){
            stepTimer-=dt;throwDelay-=dt;clickDelay-=dt;stickDelay-=dt;
            float speed=Dist(prev,player.position)/Mathf.Max(.0001f,dt);prev=player.position;
            if(speed>.15f && stepTimer<=0){
                bool running=!crouch && speed>4.45f;
                stepTimer=running?.3f:crouch?.68f:.48f;
                Noise(player.position,crouch?cfg.crouchNoise:running?cfg.runNoise:cfg.walkNoise,"Step");
            }
            if(pad!=null){
                if(panel<0){
                    if(pad.rightStickButton.wasPressedThisFrame)Duck(!crouch);
                    if(pad.rightShoulder.wasPressedThisFrame && throwDelay<=0)Toss();
                    Focus();
                    if(focus>=0 && pad.buttonWest.wasPressedThisFrame)Open(focus);
                }else InputPuzzle(dt);
            }
            if(done)return;
            Vibrate(Mathf.Max(0,(rules.level-30)/210));
        }
        Think(dt);UpdateProps(dt);
    }
    void Vibrate(float strength){if(pad!=null && pad.added)pad.SetMotorSpeeds(strength*.72f,strength);}
    void OnDisable(){
        Vibrate(0);Freeze(false);Duck(false);
        if(dead && eye){eye.localPosition=initialView;eye.localRotation=initialRotation;}
        AudioActive(false);
    }
    void OnDestroy(){foreach(var m in materials)if(m)Destroy(m);}
}

