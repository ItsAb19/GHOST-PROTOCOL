using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

internal sealed partial class WardEscape
{
    // Keep the placeholder and its static, removable grip props separate.
    const string MonsterPrefab="WardGateWatcher";
    readonly Queue<Vector3> trail=new();
    readonly Transform[] grips=new Transform[2];
    Vector3 lastSample;
    Transform pursuer;
    AudioSource chaseSource;
    AudioClip scream,footstep;
    Material watcherFinish;
    float chaseStarted,nextStep,retryAt;
    int clang;
    bool screamed;
    const float TriggerZ=7.5f;

    Transform Monster(bool atGate){
        var prefab=Resources.Load<GameObject>(MonsterPrefab);
        if(!prefab)return null;
        var actor=Object.Instantiate(prefab,assembly,false).transform;
        actor.localScale=Vector3.one*.93f;
        var shader=Resources.Load<Shader>("WardWatcherLight");
        if(shader && shader.isSupported){
            if(!watcherFinish){
                watcherFinish=new Material(shader);
                materials.Add(watcherFinish);
            }
            watcherFinish.SetFloat("_Grip",atGate?1:0);
            foreach(var r in actor.GetComponentsInChildren<MeshRenderer>())r.sharedMaterial=watcherFinish;
        }
        return actor;
    }

    // Follow the route the controller actually took around yard obstacles.
    // Only translate and face the placeholder; no animation, rig or bone edits.
    void Pursue(WardProgress ward,Vector3 p){
        p.y=.01f;
        if(trail.Count==0 || (lastSample-p).sqrMagnitude>.0625f){
            trail.Enqueue(p);
            lastSample=p;
        }
        while(trail.Count>160)trail.Dequeue();
        if(!pursuer){
            if(p.z<TriggerZ)return;
            pursuer=Monster(false);
            if(!pursuer)return;
            pursuer.name="Courtyard pursuit";
            pursuer.localPosition=trail.Peek();
            chaseSource=Group(pursuer,"Pursuit audio",Vector3.up*1.65f).gameObject.AddComponent<AudioSource>();
            chaseSource.playOnAwake=false;
            chaseSource.spatialBlend=.92f;
            chaseSource.minDistance=5;
            chaseSource.dopplerLevel=0;
            if(scream)chaseSource.PlayOneShot(scream,ward.volume*.84f);
            chaseStarted=Time.time;
            nextStep=Time.time+.25f;
        }
        var at=pursuer.localPosition;
        float travel=Time.deltaTime*5.85f;
        while(trail.Count>0 && travel>0){
            var goal=trail.Peek();
            float distance=Vector3.Distance(at,goal);
            if(distance>travel){at=Vector3.MoveTowards(at,goal,travel);break;}
            at=goal;
            travel-=distance;
            trail.Dequeue();
        }
        pursuer.localPosition=at;
        if((p-at).sqrMagnitude>.001f)pursuer.localRotation=Quaternion.LookRotation(p-at);
        if(footstep && Time.time>=nextStep){
            nextStep=Time.time+.28f;
            chaseSource.PlayOneShot(footstep,ward.volume);
        }
        if((at-p).sqrMagnitude<1.05f && Time.time-chaseStarted>.8f){
            stage=ExitStage.Caught;
            gatePrompt=false;
            retryAt=Time.time+1.1f;
            movement.enabled=false;
            ward.Shock();
            if(scream)chaseSource.PlayOneShot(scream,ward.volume);
        }
    }

    void ResetChase(WardProgress ward){
        if(pursuer)Object.Destroy(pursuer.gameObject);
        pursuer=null;
        trail.Clear();
        ward.player.enabled=false;
        ward.player.transform.SetPositionAndRotation(entrance.TransformPoint(0,.06f,2.25f),entrance.rotation);
        ward.player.enabled=true;
        movement.enabled=true;
        stage=ExitStage.Yard;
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

    static void Segment(Transform parent,Material surface,Vector3 a,Vector3 b,float diameter){
        var link=Part(parent,surface,(a+b)*.5f,new Vector3(diameter,(b-a).magnitude*.5f,diameter),PrimitiveType.Cylinder);
        link.localRotation=Quaternion.FromToRotation(Vector3.up,b-a);
    }

    void MakeGrips(){
        var skin=Metal(new Color(.65f,.57f,.48f));
        var sleeve=Metal(new Color(.26f,.26f,.23f));
        for(int i=0;i<2;i++){
            float sign=i==0?-1:1;
            var elbow=watcher.TransformPoint(sign*.57f,1.53f,.022f);
            var local=entrance.InverseTransformPoint(elbow);
            float spacing=(WardCourtyard.GateHalf-.014f)/10;
            int n=Mathf.Clamp(Mathf.RoundToInt((Mathf.Abs(local.x)-.014f)/spacing),1,9);
            float x=sign*(.014f+n*spacing);
            int leaf=x<0?0:1;
            var hand=grips[i]=Group(assembly,"Grip prop",new Vector3(x,i==0?1.45f:1.6f,WardCourtyard.GateZ));
            var wrist=new Vector3(sign*.07f,-.037f,-.085f);
            Segment(hand,sleeve,hand.InverseTransformPoint(elbow)+Vector3.up*.09f,wrist,.115f);
            Segment(hand,skin,wrist,new Vector3(sign*.043f,0,.008f),.071f);
            Part(hand,skin,new Vector3(sign*.035f,0,.004f),new Vector3(.065f,.135f,.09f),PrimitiveType.Sphere);
            for(int j=0;j<4;j++){
                float y=.048f-j*.031f;
                var knuckle=new Vector3(sign*.043f,y,.038f);
                var bend=new Vector3(-sign*.018f,y-.004f,.048f);
                Segment(hand,skin,knuckle,bend,.024f);
                Segment(hand,skin,bend,new Vector3(-sign*.036f,y-.011f,.003f),.021f);
            }
            Segment(hand,skin,new Vector3(sign*.052f,-.054f,0),new Vector3(.002f,-.069f,.049f),.032f);
            hand.SetParent(gateLeaves[leaf],true);
        }
    }

    void Rattle(WardProgress ward){
        float t=revealTime-.7f;
        if(t<0 || !watcher)return;
        if(!screamed){
            screamed=true;
            ward.Shock();
            if(scream)gateAudio.PlayOneShot(scream,Mathf.Min(1,ward.volume*1.55f));
        }
        float strength=Mathf.Clamp01(1-t*.39f);
        float pull=Mathf.Abs(Mathf.Sin(t*14.5f))*strength;
        GateAngle(3.15f*pull);
        if(t>=clang*.217f && clang<9){
            clang++;
            if(impact)gateAudio.PlayOneShot(impact,ward.volume*.47f*strength);
            if(clang==4 || clang==7)ward.Shock();
        }
    }
}
