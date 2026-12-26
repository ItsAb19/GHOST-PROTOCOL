using System;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

[DefaultExecutionOrder(500)]
public sealed class GluttonActor : MonoBehaviour {
    Transform[] joints;
    Vector3[] rest;
    Mesh body, tongue;
    Material flesh;
    SkinnedMeshRenderer mouth;
    Transform old, meal, view;
    Vector3 cameraHome, cameraStart;
    Quaternion rotationHome, rotationStart;
    float clock, hunger, phase;
    bool held, activeRoom, oldActive;
    enum Mode { Waiting, Eating, Sleeping, Attack }
    Mode mode;
    public bool Attacking => mode == Mode.Attack && phase < 1.65f;
    static Vector3 Read(BinaryReader r) => new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
    public static GluttonActor Install(Transform counter,Transform head) {
        var data=Resources.Load<TextAsset>("GPGlutton/Glutton");
        var shader=Resources.Load<Shader>("GPGlutton/Feeder");
        if(!data || !shader || !shader.isSupported) { Debug.LogWarning("Glutton unavailable, keeping diner.");return null; }
        var root=new GameObject("The Glutton");
        root.transform.SetParent(counter,false);
        root.transform.localPosition=new Vector3(0,-.832f,-1.62f);
        var actor=root.AddComponent<GluttonActor>();
        try {
            using(var r=new BinaryReader(new MemoryStream(data.bytes))) actor.Build(r,shader);
            actor.old=head;
            while(actor.old.parent && actor.old.parent!=counter)actor.old=actor.old.parent;
            if(actor.old.parent!=counter)throw new InvalidDataException("Unexpected diner hierarchy");
            actor.oldActive=actor.old.gameObject.activeSelf;
            actor.old.gameObject.SetActive(false);
            return actor;
        } catch(Exception e){Debug.LogException(e);Destroy(root);return null;}
    }
    void Build(BinaryReader r,Shader shader){
        flesh=new Material(shader);
        joints=new Transform[r.ReadInt32()];rest=new Vector3[joints.Length];
        var bind=new Matrix4x4[joints.Length];
        string[] names={"Root","Gut","Chest","Skull","Jaw L","Jaw R","Upper L","Elbow L","Hand L","Grip L","Upper R","Elbow R","Hand R","Grip R","Tongue"};
        for(int i=0;i<joints.Length;i++){
            int parent=r.ReadInt32();
            var j=joints[i]=new GameObject(names[i]).transform;
            j.SetParent(i==0?transform:joints[parent],false);
            j.position=transform.TransformPoint(Read(r));rest[i]=j.localPosition;
            bind[i]=j.worldToLocalMatrix*transform.localToWorldMatrix;
        }
        for(int part=0;part<2;part++){
            int count=r.ReadInt32(),ni=r.ReadInt32();
            var mesh=new Mesh {name=part==0?"Glutton":"Tongue"};
            if(part==0) body=mesh;else tongue=mesh;
            var v=new Vector3[count];var n=new Vector3[count];var c=new Color32[count];var w=new BoneWeight[count];
            for(int i=0;i<count;i++){
                v[i]=Read(r);n[i]=Read(r);c[i]=new Color32(r.ReadByte(),r.ReadByte(),r.ReadByte(),r.ReadByte());
                int a=r.ReadByte(),b=r.ReadByte();float t=r.ReadSingle();
                w[i]=new BoneWeight{boneIndex0=t>.5f?b:a,boneIndex1=t>.5f?a:b,weight0=Mathf.Max(t,1-t),weight1=Mathf.Min(t,1-t)};
            }
            var tris=new int[ni];for(int i=0;i<ni;i++)tris[i]=r.ReadInt32();
            mesh.vertices=v;mesh.normals=n;mesh.colors32=c;mesh.triangles=tris;mesh.bindposes=bind;mesh.boneWeights=w;
            if(part==1)foreach(string key in new[]{"Rest","Reach","Wrap","Attack"}){
                var dv=new Vector3[count];var dn=new Vector3[count];
                for(int i=0;i<count;i++){dv[i]=Read(r);dn[i]=Read(r);}
                mesh.AddBlendShapeFrame(key,100,dv,dn,null);
            }
            var go=new GameObject(mesh.name);go.transform.SetParent(transform,false);
            var sk=go.AddComponent<SkinnedMeshRenderer>();sk.sharedMesh=mesh;sk.sharedMaterial=flesh;sk.bones=joints;
            sk.rootBone=joints[0];sk.localBounds=new Bounds(new Vector3(0,1,1.6f),new Vector3(4,4,7));
            sk.quality=SkinQuality.Bone2;sk.shadowCastingMode=ShadowCastingMode.TwoSided;
            if(part==1){mouth=sk;mouth.SetBlendShapeWeight(0,100);}
        }
        if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Mesh length mismatch");
    }
    public void Visit(bool inside){activeRoom=inside;}
    public void Feed(GameObject[] dishes,int mask){
        mode=Mode.Eating;phase=0;
        meal=new GameObject("Served dishes").transform;meal.SetParent(transform,false);
        for(int i=0;i<dishes.Length;i++)if((mask&(1<<i))!=0){
            var dish=Instantiate(dishes[i],meal,false);
            dish.transform.localPosition=new Vector3(0,.042f*meal.childCount,0);
            dish.transform.localScale*=.67f;dish.SetActive(true);
        }
        meal.localPosition=new Vector3(0,.91f,1.62f);
    }
    public void Seize(Camera eye){
        mode=Mode.Attack;phase=0;view=eye.transform;held=true;
        cameraHome=view.localPosition;rotationHome=view.localRotation;
        cameraStart=view.position;rotationStart=view.rotation;
    }
    void Release(){
        if(held && view){view.localPosition=cameraHome;view.localRotation=rotationHome;}
        held=false;
    }
    public void Rest(){mode=Mode.Sleeping;phase=0;}
    public void Retry(){Release();mode=Mode.Waiting;phase=hunger=0;}
    void OnDisable(){Release();}
    void OnDestroy(){
        if(old && old.parent==transform.parent && old.parent.gameObject.activeInHierarchy && gameObject.scene.isLoaded)old.gameObject.SetActive(oldActive);
        Destroy(body);Destroy(tongue);Destroy(flesh);
    }
    static float Ease(float t,float a,float b)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
    static float Peak(float t,float center,float width)=>Ease(width-Mathf.Abs(t-center),0,width);
    void LateUpdate(){
        if(!mouth)return;
        bool attack=mode==Mode.Attack;
        float dt=attack?Time.unscaledDeltaTime:Time.deltaTime;
        if(!activeRoom && mode==Mode.Waiting)return;
        phase+=dt;clock+=dt;
        bool wait=mode==Mode.Waiting;
        if(wait)hunger+=dt;
        float anger=wait?Ease(hunger,10,55):0;
        float cycle=hunger%13f;
        float rub=wait?Peak(cycle,4,2.4f):0;
        float slam=anger*(Peak(cycle,9.6f,.45f)-Peak(cycle,9,.55f));
        float seize=attack?Ease(phase,0,.52f)*(1-Ease(phase,.64f,1.47f)):0;
        float eat=mode==Mode.Eating?Ease(phase,0,.72f)*(1-Ease(phase,1.34f,2.19f)):0;
        float wrap=eat*Ease(phase,.66f,1.14f);
        float swallow=mode==Mode.Eating?Peak(phase,2.04f,.63f):0;
        float sleep=mode==Mode.Sleeping?1:mode==Mode.Eating?Ease(phase,2.45f,4):0;
        float breath=Mathf.Sin(clock*(2.15f-sleep)+anger*clock*.85f);
        joints[1].localScale=new Vector3(1+.025f*breath,1+.015f*breath,1+.043f*breath+.09f*swallow);
        joints[2].localRotation=Quaternion.Euler(4*breath+14*sleep+12*seize+5*anger,0,2*Mathf.Sin(clock));
        joints[3].localRotation=Quaternion.Euler(28*sleep+7*swallow,wait?12*Peak(cycle,1.4f,.14f):0,9*sleep);
        for(int s=-1;s<=1;s+=2){
            int i=s<0?6:10;
            int j=s<0?4:5;
            joints[j].localPosition=rest[j]+Vector3.right*s*(.103f*swallow+.075f*seize-.052f*sleep+.009f*breath);
            float stroke=rub*(s>0?1:.45f);
            joints[i].localRotation=Quaternion.Euler(0,-s*(34*stroke+47*seize+36*Mathf.Abs(slam)),-s*(17*slam+stroke*(7+8*Mathf.Sin(clock*6))-17*seize+8*sleep));
            joints[i+1].localRotation=Quaternion.Euler(0,-s*(65*stroke+25*seize+31*Mathf.Abs(slam)),0);
            joints[i+2].localRotation=Quaternion.Euler(16*stroke,0,s*8*breath);
            joints[i+3].localRotation=Quaternion.Euler(55*Mathf.Abs(slam)+42*seize,0,0);
        }
        joints[14].localRotation=Quaternion.Euler(3*breath,wait?6*Mathf.Sin(clock*3):0,0);
        joints[14].localScale=Vector3.one;
        if(held && seize>0){
            var aim=joints[1].InverseTransformPoint(cameraStart)-rest[14];
            aim.y-=.14f;
            float stretch=Mathf.Clamp((aim.magnitude-.15f)/3.84f,.24f,1.26f);
            joints[14].localScale=new Vector3(1,1,Mathf.Lerp(1,stretch,seize));
            var direction=Quaternion.FromToRotation(new Vector3(0,.58f,3.84f*stretch),aim);
            joints[14].localRotation=Quaternion.Slerp(joints[14].localRotation,direction,seize);
        }
        mouth.SetBlendShapeWeight(0,100*(1-eat-seize));mouth.SetBlendShapeWeight(1,100*(eat-wrap));
        mouth.SetBlendShapeWeight(2,100*wrap);mouth.SetBlendShapeWeight(3,100*seize);
        if(meal){
            float pull=Ease(phase,1.34f,2.19f);
            meal.localPosition=Vector3.Lerp(new Vector3(0,.91f,1.62f),new Vector3(0,1.17f,.43f),pull);
            meal.localScale=Vector3.one*(1-Ease(pull,.53f,1));
            if(phase>2.2f)Destroy(meal.gameObject);
        }
        if(mode==Mode.Eating && phase>=4)mode=Mode.Sleeping;
        if(held && view){
            var target=transform.TransformPoint(0,1.42f,.67f);
            float pull=Ease(phase,.46f,1.58f);
            view.position=Vector3.Lerp(cameraStart,transform.TransformPoint(0,1.39f,1.03f),pull);
            view.rotation=Quaternion.Slerp(rotationStart,Quaternion.LookRotation(target-view.position,transform.up),Ease(phase,.05f,.76f));
            if(!Attacking)Release();
        }
    }
}

