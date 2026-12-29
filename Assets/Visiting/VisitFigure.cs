using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using GhostSignal;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using static UnityEngine.Mathf;

// Pose the modular hospital rig in metres. All targets are relative to the seat.
internal sealed class VisitFigure {
    internal readonly Transform root,head;
    readonly Transform pelvis,spine,upper,neck,jaw,leftEye,rightEye;
    readonly Q lowBind,upperBind,neckBind,headBind,jawBind;
    readonly Limb[] arms=new Limb[2],legs=new Limb[2];
    readonly float seed,slouch,tilt,breathRate,delay;

    Q look=Q.identity;
    internal V Face=>(leftEye.position+rightEye.position)*.5f-head.up*.032f;

    // Preserve the rig's bone axes and segment lengths while planting the hands and feet.
    sealed class Limb {
        readonly Transform a,b,c;
        readonly Q first,second,tip;
        readonly V axisA,axisB;
        readonly float lenA,lenB;
        public Limb(Transform a,Transform b,Transform c,Q handCorrection){
            this.a=a;this.b=b;this.c=c;
            first=a.rotation;second=b.rotation;tip=handCorrection*c.rotation;
            axisA=b.position-a.position;axisB=c.position-b.position;
            lenA=axisA.magnitude;lenB=axisB.magnitude;
        }
        public void Reach(Transform root,V goal,V pole,Q roll){
            V v=goal-root.InverseTransformPoint(a.position);
            float d=Clamp(v.magnitude,Abs(lenA-lenB)+.001f,lenA+lenB-.002f);
            V axis=v.normalized;
            float along=(d*d+lenA*lenA-lenB*lenB)/(2*d);
            V bend=V.ProjectOnPlane(pole,axis).normalized;
            V joint=axis*along+bend*Sqrt(Max(0,lenA*lenA-along*along));
            a.rotation=root.rotation*Q.FromToRotation(axisA,joint)*first;
            b.rotation=root.rotation*Q.FromToRotation(axisB,axis*d-joint)*second;
            c.rotation=root.rotation*roll*tip;
        }
    }

    static readonly Color[] dyes={
        new(.83f,1.09f,1.03f),new(.4f,.32f,.32f),new(1.13f,1.11f,.92f),new(.28f,.36f,.43f),
        new(.74f,.94f,.91f),new(.51f,.36f,.26f),new(.95f,1.02f,.85f),new(.26f,.29f,.27f)
    };
    public VisitFigure(SignalArt art,Transform parent,int index,bool guest){
        seed=index*2.423f;slouch=guest?11+4*Sin(seed):17+5*Cos(seed);
        delay=.9f+Abs(Sin(seed))*.85f;tilt=Sin(seed+.37f)*10;breathRate=1.42f+Cos(seed)*.33f;
        var source=Resources.Load<VisitCast>("VisitCast");
        root=Object.Instantiate(source.actor,parent,false).transform;
        root.name=guest?"Visitor":"Patient";
        root.SetLocalPositionAndRotation(V.zero,Q.identity);
        root.GetComponent<Animator>().enabled=false;
        var bones=root.GetComponentsInChildren<Transform>(true).GroupBy(t=>t.name).ToDictionary(g=>g.Key,g=>g.First());
        pelvis=bones["pelvis"];spine=bones["spine_01"];upper=bones["spine_03"];neck=bones["neck_01"];
        head=bones["head"];jaw=bones["unrealJaw_M"];leftEye=bones["unrealEye_L"];rightEye=bones["unrealEye_R"];
        lowBind=spine.rotation;upperBind=upper.rotation;neckBind=neck.rotation;headBind=head.rotation;jawBind=jaw.localRotation;
        // The long axis of the head joint is local X on this rig.
        head.localScale=V.Scale(head.localScale,new V(1+.049f*Sin(seed),1+.05f*Cos(seed),.94f+.088f*Sin(seed+1)));
        for(int j=0;j<2;j++){
            string side=j==0?"_l":"_r";
            Transform B(string name)=>bones[name+side];
            var hand=B("hand");
            var fingers=B("middle_01").position-hand.position;
            var across=B("index_01").position-B("pinky_01").position;
            var up=V.Cross(fingers,across)*(j==0?1:-1);
            arms[j]=new Limb(B("upperarm"),B("lowerarm"),hand,Q.Inverse(Q.LookRotation(fingers,up)));
            legs[j]=new Limb(B("thigh"),B("calf"),B("foot"),Q.identity);
        }
        var materials=new Dictionary<Material,Material>();
        foreach(var r in root.GetComponentsInChildren<SkinnedMeshRenderer>(true)){
            r.updateWhenOffscreen=true;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            var list=r.sharedMaterials;
            for(int k=0;k<list.Length;k++){
                var original=list[k];
                if(!materials.TryGetValue(original,out var m)){
                    m=art.Own(new Material(source.shader));
                    materials.Add(original,m);
                    bool face=original.name.Contains("Head"),shirt=original.name.Contains("Shirt");
                    bool eyes=original.name.Contains("Eyes"),teeth=original.name.Contains("Teeth");
                    bool legsMat=original.name.Contains("LowerBody");
                    bool sick=index==0||index==4||index==7;
                    var tex=face?(sick?source.lesions:source.pallor):original.mainTexture;
                    if(tex)m.mainTexture=tex;
                    var bump=face?(sick?source.normalB:source.normalA):original.GetTexture("_BumpMap");
                    if(bump)m.SetTexture("_BumpMap",bump);
                    var ao=face?source.cavity:original.GetTexture("_OcclusionMap");
                    if(ao)m.SetTexture("_OcclusionMap",ao);
                    m.SetFloat("_Mode",eyes?2:teeth?3:shirt||legsMat?1:0);
                    Color tint=shirt?dyes[index%8]:teeth?new Color(.53f,.47f,.39f):eyes?Color.white:
                        legsMat?new Color(.54f,.56f,.59f):guest?new Color(.87f,.84f,.78f):new Color(.98f,1.04f,.96f);
                    m.SetColor("_Tint",tint);
                }
                list[k]=m;
            }
            r.sharedMaterials=list;
        }
    }

    internal void FaceCamera(Transform cam,float distance,Q recoil){
        var basis=Q.LookRotation(-cam.forward,cam.up)*recoil;
        head.rotation=basis*headBind;
        root.position+=cam.position+cam.forward*distance-((leftEye.position+rightEye.position)*.5f-basis*V.up*.032f);
    }

    internal void Pose(V eye,float time,float stare,float rise,float scream){
        float breath=Sin(time*breathRate+seed);
        float lean=Lerp(slouch+breath*1.45f,9,rise);
        var rot=root.rotation;
        pelvis.position=root.TransformPoint(0,Lerp(.536f,.934f,rise),.035f+.21f*rise);
        spine.rotation=rot*Q.Euler(lean*.61f,2*Sin(seed),tilt*.17f)*lowBind;
        upper.rotation=rot*Q.Euler(lean,tilt*.42f,tilt*.38f)*upperBind;
        var gaze=root.InverseTransformDirection(eye-neck.position);
        float yaw=Atan2(gaze.x,gaze.z)*Rad2Deg;
        float pitch=-Atan2(gaze.y,new Vector2(gaze.x,gaze.z).magnitude)*Rad2Deg;
        float jerk=Pow(Max(0,Sin(time*3.1f+seed)),50)*Sin(seed+2)*4;
        Q desired=Q.Euler(Lerp(lean+9+breath*2,Clamp(pitch,-33,27)+4,stare),
            Clamp(yaw,-108,108)*stare,tilt*(.58f+stare)+jerk);
        look=Q.Slerp(look,desired,1-Exp(-Time.deltaTime*(scream>.1f?16:delay*2.3f)));
        neck.rotation=rot*Q.Slerp(Q.identity,look,.47f)*neckBind;
        head.rotation=rot*look*headBind;
        var hinge=Q.Inverse(headBind)*V.right;
        jaw.localRotation=Q.AngleAxis(2+2*breath+4*(1-stare)*Abs(Sin(time*6+seed))+30*scream,hinge)*jawBind;
        for(int i=0;i<2;i++){
            int s=i*2-1;
            float shift=.04f*Sin(seed+s);
            legs[i].Reach(root,new V(s*.143f,.084f,.405f+shift),V.forward+V.right*s*.08f,Q.Euler(0,s*9,0));
            var wrist=V.Lerp(new V(s*(.187f+shift),.883f,.404f+shift),new V(s*.255f,.81f,.451f),rise);
            arms[i].Reach(root,wrist,new V(.61f*s,-1,-.71f),Q.Euler(4+68*rise,-s*18,tilt*.56f));
        }
    }
}
