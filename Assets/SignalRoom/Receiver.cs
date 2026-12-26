using UnityEngine;
using static UnityEngine.Mathf;
using static GhostSignal.SignalArt;
using V = UnityEngine.Vector3;

namespace GhostSignal
{
    // Local +Z is the direction of travel, Y is measured from the floor.
    internal sealed class Receiver
    {
        readonly Transform root, torso, skull, jaw, pelvis;
        readonly Transform[] shoulder=new Transform[2], hand=new Transform[2], foot=new Transform[2];
        readonly Transform[,] limbs=new Transform[2,4];
        readonly Transform[,,] fingers=new Transform[2,5,3];
        readonly Transform[] eyes=new Transform[2];
        readonly SignalArt art;
        readonly Material skin, shadow, iris, black, white, ivory;
        readonly Mesh segment;
        readonly Transform[] glass=new Transform[32];
        readonly V[] speeds=new V[32];
        readonly V screen;
        static float Ease(float a,float b,float t)=>SmoothStep(0,1,InverseLerp(a,b,t));
        public Receiver(SignalArt art, Transform parent, V tube)
        {
            this.art=art;
            screen=tube;
            skin=art.Paint(new Color(.64f,.66f,.615f));
            skin.SetFloat("_Skin",1);
            shadow=art.Paint(new Color(.285f,.221f,.217f));
            black=art.Paint(new Color(.031f,.012f,.018f));
            white=art.Paint(new Color(.89f,.82f,.74f));
            iris=art.Paint(new Color(.20f,.295f,.27f));
            ivory=art.Paint(new Color(.84f,.76f,.57f));
            var silver=art.Paint(new Color(.61f,.79f,.85f));
            var edge=art.Paint(new Color(.17f,.245f,.26f));
            segment=MakeSegment();
            root=Node(parent,"The Receiver",V.zero);
            torso=Node(root,"Ribcage",V.zero);
            Oval(torso,"Chest",skin,V.zero,new V(.47f,.54f,.258f));
            Oval(torso,"Waist",skin,new V(0,-.205f,0),new V(.253f,.37f,.175f));
            pelvis=Oval(root,"Pelvis",shadow,V.zero,new V(.307f,.25f,.21f));
            skull=Node(root,"Head",V.zero);
            Oval(skull,"Cranium",skin,new V(0,.033f,-.023f),new V(.254f,.309f,.269f));
            Oval(skull,"Face",skin,new V(0,-.008f,.048f),new V(.226f,.24f,.16f));
            Oval(skull,"Nose",skin,new V(0,-.008f,.121f),new V(.039f,.077f,.055f));
            Oval(skull,"Mouth",black,new V(0,-.082f,.112f),new V(.147f,.086f,.031f));
            jaw=Node(skull,"Mandible",new V(0,-.094f,.078f));
            Oval(jaw,"Chin",skin,new V(0,-.029f,0),new V(.151f,.069f,.094f));
            Oval(jaw,"Throat",black,new V(0,.009f,.034f),new V(.128f,.099f,.03f));
            for(int k=-5;k<=5;k++)
            {
                float x=k*.0125f, z=.135f-x*x*3.9f;
                var top=Oval(skull,"Upper incisor",ivory,new V(x,-.062f+Abs(x)*.14f,z),
                    new V(.0129f,.023f-Abs(k)*.0015f,.013f));
                top.localRotation=Quaternion.Euler(0,k*5,k%3*4);
                Oval(jaw,"Lower incisor",ivory,new V(x,-.002f+Abs(x)*.16f,z-.079f),
                    new V(.012f,.017f,.014f));
            }
            for(int i=0;i<2;i++)
            {
                int s=i*2-1;
                Oval(skull,"Torn cheek",shadow,new V(.067f*s,-.075f,.084f),new V(.037f,.112f,.05f)).localRotation=Quaternion.Euler(0,0,-s*9);
                Oval(skull,"Ear",shadow,new V(.119f*s,.006f,-.004f),new V(.042f,.076f,.038f));
                Oval(skull,"Nostril",black,new V(.011f*s,-.032f,.143f),new V(.012f,.008f,.005f));
                Oval(skull,"Socket",shadow,new V(.05f*s,.028f,.107f),new V(.092f,.076f,.043f));
                eyes[i]=Oval(skull,"Eye",white,new V(.05f*s,.03f,.121f),new V(.052f,.035f,.041f));
                Oval(eyes[i],"Iris",iris,new V(-.03f*s,0,.44f),new V(.51f,.72f,.16f));
                Oval(eyes[i],"Pupil",black,new V(-.03f*s,0,.51f),new V(.255f,.4f,.1f));
                Oval(eyes[i],"Catchlight",white,new V(.05f,.11f,.56f),V.one*.098f);
                Oval(skull,"Brow",skin,new V(s*.051f,.06f,.106f),new V(.108f,.052f,.055f)).localRotation=Quaternion.Euler(0,0,s*12);
                Oval(skull,"Cheek",skin,new V(s*.075f,-.018f,.078f),new V(.069f,.053f,.068f));
                shoulder[i]=Oval(root,"Shoulder",skin,V.zero,new V(.147f,.16f,.162f));
                hand[i]=Node(root,"Wrist",V.zero);
                Oval(hand[i],"Palm",skin,V.zero,new V(.107f,.047f,.156f));
                foot[i]=Oval(root,"Foot",shadow,V.zero,new V(.099f,.077f,.265f));
                for(int j=0;j<4;j++) limbs[i,j]=Bone(root,"Limb");
                for(int f=0;f<5;f++)
                for(int j=0;j<3;j++) fingers[i,f,j]=Bone(hand[i],"Phalanx");
                for(int j=0;j<5;j++)
                    Oval(torso,"Rib",skin,new V(s*.083f,.033f-j*.037f,.078f),new V(.179f,.039f,.081f))
                        .localRotation=Quaternion.Euler(0,s*14,s*15);
            }
            Mesh shard=art.Splinter();
            for(int j=0;j<14;j++)
            {
                float sign=j%2==0?1:-1;
                art.Part(torso,"Mirror spine",shard,j%3==0?edge:silver,new V(.091f*sign,.15f-.044f*(j/2),-.067f),
                    new V(.075f,.24f+.11f*Sin(j*2.4f),.13f)).localRotation=Quaternion.Euler(-38,j*31,-sign*(32+j*3));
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

        Transform Oval(Transform p,string name,Material mat,V pos,V size)=>
            art.Shape(p,name,PrimitiveType.Sphere,mat,pos,size);
        Transform Bone(Transform p,string name)=>art.Part(p,name,segment,skin,V.zero,V.one);

        Mesh MakeSegment()
        {
            // Rounded joint, muscle belly, narrow distal attachment.
            float[] radius={.07f,.89f,1,.72f,.54f,.65f,.05f};
            float[] along={-.045f,0,.19f,.58f,.86f,1,1.035f};
            var verts=new V[70]; var tris=new int[360];int k=0;
            for(int j=0;j<7;j++) for(int i=0;i<10;i++)
            {
                float a=i*PI*.2f;
                int v=j*10+i, next=j*10+(i+1)%10;
                verts[v]=new V(Cos(a)*radius[j],along[j],Sin(a)*radius[j]);
                if(j==6) continue;
                tris[k++]=v;tris[k++]=v+10;tris[k++]=next;
                tris[k++]=next;tris[k++]=v+10;tris[k++]=next+10;
            }
            var m=art.Own(new Mesh{name="Tendon"});
            m.vertices=verts;m.triangles=tris;m.RecalculateNormals();return m;
        }
        static void Link(Transform t,V a,V b,float radius)
        {
            t.localPosition=a;
            t.localRotation=Quaternion.FromToRotation(V.up,b-a);
            t.localScale=new V(radius,(b-a).magnitude,radius);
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
            V start=new V(screen.x,.033f,screen.z);
            V direction=target-start; direction.y=0;
            float sprint=Ease(4.67f,5.57f,t);
            root.SetPositionAndRotation(start,Quaternion.Slerp(Quaternion.LookRotation(V.back),
                Quaternion.LookRotation(direction.normalized),Ease(3.75f,4.67f,t)));
            Pose(t,sprint,Max(1.1f,direction.magnitude-.445f));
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
            torso.gameObject.SetActive(t>1.55f);
            torso.localPosition=chest;
            torso.localScale=V.one*Lerp(.46f,1,Ease(1.55f,2.5f,t));
            torso.localRotation=Quaternion.Euler(70*(1-rise)+17*sprint,12*Sin(cycle),8*Cos(cycle)*sprint);
            pelvis.gameObject.SetActive(t>2.74f);
            pelvis.localPosition=hips;
            skull.gameObject.SetActive(t>.69f);
            skull.localPosition=new V(.055f*Sin(t*4)*(1-rise),Lerp(.64f+.10f*pull,1.81f+bounce-.14f*sprint,rise),
                Lerp(-.16f,.205f,head)+.84f*pull-.045f*rise+(distance-.88f)*sprint);
            skull.localRotation=Quaternion.Euler(-17*(1-rise)-8*sprint,7*Sin(t*6),Lerp(82,-9,Ease(1.48f,3.25f,t))+7*Sin(t*8));
            jaw.localPosition=new V(0,-.091f-.02f*head-.018f*sprint,.078f);
            for(int i=0;i<2;i++)
            {
                int s=i*2-1;
                float pop=Ease(1.66f+i*.47f,1.83f+i*.47f,t);
                float swing=s*Sin(cycle);
                V shoulderPos=chest+new V(s*Lerp(.105f,.205f,pop),.075f+.062f*Sin(PI*pop),.045f);
                shoulder[i].gameObject.SetActive(t>1.55f+i*.47f);
                shoulder[i].localPosition=shoulderPos;
                float lead=Ease(.01f+i*.18f,.91f+i*.16f,t);
                V palm=new V(s*(.126f+lead*.13f),.56f+.11f*lead,-.22f+.40f*lead);
                palm=V.Lerp(palm,new V(s*.385f,.105f,.86f+.19f*s),Ease(1.04f+i*.52f,2.64f+i*.5f,t));
                palm=V.Lerp(palm,chest+new V(s*.38f,-.81f+.43f*sprint+.24f*swing,.16f+.46f*swing),rise);
                V elbow=V.Lerp(new V(.13f*s,.55f,-.15f),(shoulderPos+palm)*.5f+new V(.21f*s,.06f,-.27f),pop);
                hand[i].localPosition=palm;
                hand[i].localRotation=Quaternion.Euler(48*reach*(1-pull)+64*rise-53*sprint,s*14,8*s);
                for(int f=0;f<5;f++)
                {
                    V a=new V(s*(f-2)*.021f,0,.053f-Abs(f-2)*.012f);
                    for(int j=0;j<3;j++)
                    {
                        float curl=.18f+j*(.55f*reach-.42f*pull+.23f*rise);
                        V b=a+new V(s*(f-2)*.009f,-Sin(curl)*.054f,Cos(curl)*(.077f-Abs(f-2)*.012f));
                        Link(fingers[i,f,j],a,b,.012f-.0017f*j);a=b;
                    }
                }
                Link(limbs[i,0],shoulderPos,elbow,.072f);
                Link(limbs[i,1],elbow,palm,.056f);
                V ankle=new V(s*.153f,.064f+Max(0,s*Cos(cycle))*.27f*sprint,
                    hips.z+Lerp(-.47f,.38f*swing+.04f,rise));
                V knee=(hips+ankle)*.5f+new V(s*.153f,-.08f,.23f-.15f*rise);
                Link(limbs[i,2],hips+V.right*s*.094f,knee,.104f);
                Link(limbs[i,3],knee,ankle,.076f);
                foot[i].localPosition=ankle+V.forward*.08f;
                for(int j=2;j<4;j++)limbs[i,j].gameObject.SetActive(t>2.85f);
                foot[i].gameObject.SetActive(t>3.42f);
            }
        }
    }
}

