using UnityEngine;
using System.IO;

public sealed class MorticianView:MonoBehaviour {
    readonly Transform[] joint=new Transform[9];
    readonly Vector3[] idle=new Vector3[9],work=new Vector3[9];
    readonly Quaternion[] pose=new Quaternion[9],surgery=new Quaternion[9];
    readonly Mesh[] parts=new Mesh[9];
    Material material;
    float operating=1,step,listen;
    static Vector3 V(BinaryReader r)=>new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
    static Quaternion Q(BinaryReader r)=>new Quaternion(r.ReadSingle(),r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
    public void Load(TextAsset file,Shader shader){
        material=new Material(shader);
        string[] names={"Pelvis","Spine","Faces","Left shoulder","Right shoulder","Left glove","Saw","Long graft","Short graft"};
        using(var r=new BinaryReader(new MemoryStream(file.bytes))){
            for(int k=0;k<9;k++){
                int parent=r.ReadInt32();idle[k]=V(r);pose[k]=Q(r);work[k]=V(r);surgery[k]=Q(r);
                var o=new GameObject(names[k]);joint[k]=o.transform;
                o.transform.SetParent(parent<0?transform:joint[parent],false);
                int nv=r.ReadInt32(),nt=r.ReadInt32();
                var vs=new Vector3[nv];var ns=new Vector3[nv];var cs=new Color32[nv];var ids=new int[nt];
                for(int i=0;i<nv;i++){
                    vs[i]=V(r);ns[i]=V(r);cs[i]=new Color32(r.ReadByte(),r.ReadByte(),r.ReadByte(),r.ReadByte());
                }
                for(int i=0;i<nt;i++)ids[i]=r.ReadInt32();
                var m=parts[k]=new Mesh{name=names[k]};m.vertices=vs;m.normals=ns;m.colors32=cs;m.triangles=ids;
                o.AddComponent<MeshFilter>().sharedMesh=m;
                o.AddComponent<MeshRenderer>().sharedMaterial=material;
            }
            if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException();
        }
        Animate(0,true,false,0,0,false);
    }
    public void Animate(float dt,bool cutting,bool moving,int alert,float yaw,bool grab){
        operating=Mathf.MoveTowards(operating,cutting?1:0,dt*2.4f);
        listen=Mathf.MoveTowards(listen,Mathf.Clamp(yaw,-72,72),dt*108);
        float time=Time.time;
        if(moving)step+=dt*(alert==4?10:alert==3?7:4.1f);
        float stride=moving?Mathf.Sin(step):0;
        float swing=operating*Mathf.Sin(time*4.7f);
        for(int i=0;i<9;i++){
            joint[i].localPosition=Vector3.Lerp(idle[i],work[i],operating);
            joint[i].localRotation=Quaternion.Slerp(pose[i],surgery[i],operating);
        }
        float breath=alert==1?0:Mathf.Sin(time*2.6f);
        joint[1].localRotation*=Quaternion.Euler(breath*1.8f+alert*1.2f,0,stride*4);
        joint[2].localRotation*=Quaternion.Euler(-3*breath,listen,alert==1?19:Mathf.Pow(Mathf.Max(0,Mathf.Sin(time*2.5f)),66)*10);
        joint[0].localPosition+=Vector3.up*(Mathf.Max(0,stride)*.046f);
        joint[7].localRotation*=Quaternion.Euler(stride*22,0,0);
        joint[8].localRotation*=Quaternion.Euler(-stride*14,0,0);
        joint[3].localRotation*=Quaternion.Euler(grab?-78:-stride*12,0,grab?28:0);
        joint[4].localRotation*=Quaternion.Euler(grab?-72:stride*17+swing*4,0,grab?-29:0);
        joint[6].localPosition+=Vector3.right*swing*.074f;
    }
    public Transform Faces=>joint[2];
    public void Strike(float t){
        float lunge=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.26f,.48f,t));
        float chop=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.99f,1.16f,t));
        operating=0;listen=0;
        Animate(0,false,false,0,0,false);
        joint[1].localRotation*=Quaternion.Euler(16*lunge+7*chop,0,-5*lunge);
        joint[2].localRotation*=Quaternion.Euler(-17*lunge+9*chop,
            -42*(1-lunge)+10*Mathf.Sin(32*t)*lunge,21-32*lunge+15*chop);
        joint[3].localRotation*=Quaternion.Euler(-56-41*lunge,0,19*lunge);
        joint[4].localRotation*=Quaternion.Euler(-113-34*lunge+78*chop,0,-18-24*chop);
        joint[6].localRotation*=Quaternion.Euler(0,-63*lunge,25-57*chop);
    }
    void OnDestroy(){foreach(var m in parts)if(m)Destroy(m);if(material)Destroy(material);}
}
