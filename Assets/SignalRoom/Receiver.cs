using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static GhostSignal.SignalArt;
using V = UnityEngine.Vector3;

namespace GhostSignal
{
    // Local +Z is the direction of travel, Y is measured from the floor.
    internal sealed class Receiver
    {
        readonly Transform root, spine;
        readonly Dictionary<string,Transform> bones=new();
        readonly Dictionary<string,Pose> bind=new();
        readonly List<Material> surfaces=new();
        readonly Transform[] glass=new Transform[32];
        readonly V[] speeds=new V[32];
        readonly V screen;
        static float Ease(float a,float b,float t)=>SmoothStep(0,1,InverseLerp(a,b,t));
        public Receiver(SignalArt art, Transform parent, V tube, GameObject model)
        {
            screen=tube;
            root=Object.Instantiate(model,parent,false).transform;
            root.name="The Receiver";
            root.GetComponent<Animator>().enabled=false;
            root.SetPositionAndRotation(V.zero,Quaternion.identity);
            foreach(var bone in root.GetComponentsInChildren<Transform>())
            {
                bones[bone.name]=bone;
                bind[bone.name]=new Pose(bone.position,bone.rotation);
            }
            // The prefab is modular. Keep the trousers, expose the punctured back.
            var materials=new Dictionary<Material,Material>();
            foreach(var part in root.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if(part.name=="Male_Shirt_LongSleeve_Open"){part.enabled=false;continue;}
                part.updateWhenOffscreen=true;
                var slots=part.sharedMaterials;
                for(int i=0;i<slots.Length;i++)
                {
                    var src=slots[i];
                    if(!materials.TryGetValue(src,out var mat))
                    {
                        bool teeth=src.name.Contains("Teeth"), eyes=src.name.Contains("Eyes");
                        mat=art.Paint(teeth?new Color(.68f,.59f,.44f):Color.white);
                        mat.mainTexture=src.mainTexture;
                        mat.SetTexture("_BumpMap",src.GetTexture("_BumpMap"));
                        mat.SetFloat("_Skin",eyes?3:teeth?2:1);
                        materials[src]=mat;
                        surfaces.Add(mat);
                    }
                    slots[i]=mat;
                }
                part.sharedMaterials=slots;
            }
            var silver=art.Paint(new Color(.61f,.79f,.85f));
            silver.SetFloat("_Mirror",1);
            var edge=art.Paint(new Color(.17f,.245f,.26f));
            spine=Node(bones["spine_03"],"Embedded splinters",V.zero);
            spine.rotation=Quaternion.identity;
            spine.localScale=V.one/bones["spine_03"].lossyScale.x;
            Mesh shard=art.Splinter();
            for(int j=0;j<14;j++)
            {
                float sign=j%2==0?1:-1;
                art.Part(spine,"Mirror spine",shard,j%3==0?edge:silver,new V(.091f*sign,.11f-.044f*(j/2),-.1f),
                    new V(.075f,.24f+.11f*Sin(j*2.4f),.13f)).localRotation=Quaternion.Euler(-38,sign*(8+j*2),-sign*(32+j*3));
            }
            for(int i=0;i<glass.Length;i++)
            {
                float a=2*PI*i/glass.Length;
                glass[i]=art.Part(parent,"CRT fragment",shard,i%3==0?edge:silver,V.zero,
                    new V(.032f+.024f*Cos(i),.072f+.036f*Sin(i*7),.048f));
                speeds[i]=new V(Cos(a)*(1.1f+.35f*Sin(i)),1.8f+Sin(a)*1.65f,-.8f-.64f*Cos(i*4));
            }
            Hide();
        }

        // Poses are in metres relative to the TV. Preserve each FBX bone's bind axes.
        void Place(string name,V position,Quaternion rotation)
        {
            bones[name].SetPositionAndRotation(root.TransformPoint(position),root.rotation*rotation*bind[name].rotation);
        }
        void Link(string name,string child,V start,V end)
        {
            Place(name,start,Quaternion.FromToRotation(bind[child].position-bind[name].position,end-start));
        }

        public void Hide()
        {
            root.gameObject.SetActive(false);
            foreach(var g in glass)g.gameObject.SetActive(false);
        }
        public void Behind(V viewer,V offset,V camera)
        {
            root.gameObject.SetActive(true);
            var p=new V(viewer.x,0,viewer.z-.67f)+offset;
            root.SetPositionAndRotation(p,Quaternion.LookRotation(new V(camera.x-p.x,0,camera.z-p.z)));
            root.position-=root.forward*.88f;
            root.position+=root.right*.48f+V.forward*.13f;
            foreach(var m in surfaces)m.SetFloat("_Portal",10000);
            Pose(4.67f,0,0);
        }
        public void Emerge(float t,V target)
        {
            root.gameObject.SetActive(true);
            for(int i=0;i<glass.Length;i++)
            {
                Transform g=glass[i];g.gameObject.SetActive(t<1.35f);
                if(t>=1.35f)continue;
                V p=screen+speeds[i]*t+V.down*(4.9f*t*t);
                p.y=Max(.045f,p.y);
                g.SetPositionAndRotation(p,Quaternion.Euler(380*t+i*10,215*t+i*29,330*t));
            }
            foreach(var m in surfaces)m.SetFloat("_Portal",screen.z+.012f);
            V start=new V(screen.x,.033f,screen.z);
            V direction=target-start; direction.y=0;
            float sprint=Ease(4.67f,5.57f,t);
            root.SetPositionAndRotation(start,Quaternion.Slerp(Quaternion.LookRotation(V.back),
                Quaternion.LookRotation(direction.normalized),Ease(3.75f,4.67f,t)));
            Pose(t,sprint,Max(1.1f,direction.magnitude-.425f));
        }
        void Pose(float t,float sprint,float distance)
        {
            float reach=Ease(.01f,.84f,t), head=Ease(.72f,1.76f,t), pull=Ease(1.55f,3.88f,t);
            float rise=Ease(3.88f,4.69f,t), cycle=Max(0,t-4.67f)*18;
            float z=Lerp(.88f,distance,sprint);
            float bounce=Abs(Sin(cycle))*.09f;
            V chest=new V(0,Lerp(.56f,1.46f+bounce,rise),Lerp(-.19f,.78f,pull));
            chest.z=Lerp(chest.z,z,rise);
            V hips=new V(0,Lerp(.37f,.99f+bounce,rise),chest.z-Lerp(.46f,.042f,rise));
            var bend=Quaternion.Euler(66*(1-rise)+14*sprint,8*Sin(cycle),6*Cos(cycle)*sprint);
            Place("pelvis",hips,Quaternion.Euler(50*(1-rise),0,0));
            Place("spine_01",V.Lerp(hips,chest,.28f),bend);
            Place("spine_02",V.Lerp(hips,chest,.59f),bend);
            Place("spine_03",chest,bend);
            spine.gameObject.SetActive(t>2.36f);
            V headPos=new V(.038f*Sin(t*4)*(1-rise),Lerp(.61f+.10f*pull,1.685f+bounce-.105f*sprint,rise),
                Lerp(-.21f,.175f,head)+.84f*pull-.045f*rise+(distance-.88f)*sprint);
            var tilt=Quaternion.Euler(-13*(1-rise)+6*sprint,5*Sin(t*6)*(1-sprint),
                Lerp(77,-7,Ease(1.48f,3.25f,t))+5*Sin(t*8));
            Link("neck_01","head",V.Lerp(chest,headPos,.48f),headPos);
            Place("head",headPos,tilt);
            float gape=7+8*pull+10*sprint+3*Sin(t*11);
            Place("unrealJaw_M",headPos+tilt*(bind["unrealJaw_M"].position-bind["head"].position),
                tilt*Quaternion.Euler(gape,0,0));
            for(int i=0;i<2;i++)
            {
                int s=i*2-1;
                float pop=Ease(1.66f+i*.47f,1.83f+i*.47f,t);
                float swing=s*Sin(cycle);
                V shoulderPos=chest+new V(s*Lerp(.105f,.205f,pop),.075f+.062f*Sin(PI*pop),.045f);
                string side=i==0?"_l":"_r";
                float lead=Ease(.01f+i*.18f,.91f+i*.16f,t);
                V palm=new V(s*(.126f+lead*.13f),.56f+.11f*lead,-.30f+.46f*lead);
                palm=V.Lerp(palm,new V(s*.385f,.068f,.86f+.19f*s),Ease(1.04f+i*.52f,2.64f+i*.5f,t));
                palm=V.Lerp(palm,chest+new V(s*.33f,-.76f+.43f*sprint+.24f*swing,.16f+.46f*swing),rise);
                V elbow=V.Lerp(new V(.13f*s,.55f,-.15f),(shoulderPos+palm)*.5f+new V(.145f*s,.025f,-.17f),pop);
                Link("upperarm"+side,"lowerarm"+side,shoulderPos,elbow);

                // Build a hand frame from the knuckles so both palms plant flat.
                V wrist=bind["hand"+side].position;
                V axis=bind["middle_01"+side].position-wrist;
                V across=bind["index_01"+side].position-bind["pinky_01"+side].position;
                var frame=Quaternion.LookRotation(axis,V.Cross(axis,across)*-s);
                var reachRotation=Quaternion.Euler(24*reach*(1-pull)+69*rise-51*sprint,s*13,8*s);
                var handRotation=reachRotation*Quaternion.Inverse(frame);
                // Carry the wrist twist back through the forearm to avoid a pinched seam.
                var armRotation=Quaternion.FromToRotation(handRotation*(wrist-bind["lowerarm"+side].position),
                    palm-elbow)*handRotation;
                Place("lowerarm"+side,elbow,armRotation);
                Place("lowerarm_twist_01"+side,(elbow+palm)*.5f,armRotation);
                Place("hand"+side,palm,handRotation);
                bones["hand"+side].localScale=V.one*1.32f;
                foreach(string digit in digits)
                {
                    string first=digit+"_01"+side;
                    var finger=bones[first];
                    finger.localRotation=Quaternion.Inverse(bind["hand"+side].rotation)*bind[first].rotation;
                    finger.rotation=Quaternion.AngleAxis(24*reach-17*pull+15*sprint,
                        root.rotation*reachRotation*V.right)*finger.rotation;
                }
                V ankle=new V(s*.153f,.064f+Max(0,s*Cos(cycle))*.27f*sprint,
                    hips.z+Lerp(-.47f,.38f*swing+.04f,rise));
                V knee=(hips+ankle)*.5f+new V(s*.153f,-.08f,.23f-.15f*rise);
                Link("thigh"+side,"calf"+side,hips+V.right*s*.094f,knee);
                Link("calf"+side,"foot"+side,knee,ankle);
                Place("foot"+side,ankle,Quaternion.Euler(62*(1-rise),s*9,0));
            }
        }
        static readonly string[] digits={"index","middle","ring","pinky"};
    }
}
