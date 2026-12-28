using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Static courtyard and a separate mesh shared by both moving gate panels.
internal sealed class WardCourtyard
{
    internal const float GateZ=28f, HalfWidth=7.4f;
    static readonly Vector3 chairPosition=new(1.12f,.013f,4.78f);
    static readonly Vector3 lampPosition=new(1.53f,0,5.9f);
    internal const float GateHalf=1.65f;
    internal const float PathEnd=GateZ+4.2f;
    internal static bool AtGate(Vector3 p) =>
        p.z>=GateZ-1.65f && p.z<=GateZ && Mathf.Abs(p.x)<GateHalf && p.y>0 && p.y<2.6f;

    static void Solid(Transform parent,Vector3 centre,Vector3 size){
        var box=parent.gameObject.AddComponent<BoxCollider>();
        box.center=centre;
        box.size=size;
    }
    internal static void AddBounds(Transform parent){
        for(int side=-1;side<=1;side+=2){
            Solid(parent,new Vector3(side*HalfWidth,1.8f,GateZ/2),new Vector3(.38f,3.6f,GateZ+.4f));
            Solid(parent,new Vector3(side*4.5f,1.6f,.42f),new Vector3(6.76f,3.2f,.35f));
            Solid(parent,new Vector3(side*2.04f,1.42f,GateZ),new Vector3(.8f,2.84f,.82f));
            Solid(parent,new Vector3(side*5f,1.25f,GateZ),new Vector3(5.6f,2.5f,.12f));
        }
        // Keep the walk-through path inside the playable floor beyond the gate.
        for(int side=-1;side<=1;side+=2)
            Solid(parent,new Vector3(side*1.84f,1.5f,(GateZ+PathEnd)*.5f),new Vector3(.12f,3,PathEnd-GateZ));
        Solid(parent,new Vector3(0,1.5f,PathEnd-.15f),new Vector3(3.8f,3,.12f));
        Solid(parent,lampPosition+U*2,new Vector3(.15f,4,.15f));
    }
    readonly List<Vector3> verts=new();
    readonly List<int> indices=new();
    readonly List<Color32> colours=new();
    readonly List<Vector2> uv=new();
    readonly System.Random rng=new(721);
    readonly Mesh mesh;
    readonly Material material;
    static readonly Vector3 U=Vector3.up, X=Vector3.right, Z=Vector3.forward;
    static readonly Color32 iron=new(52,58,59,255), stone=new(112,119,116,255),
        dark=new(23,29,31,255), bark=new(42,40,38,255), glow=new(202,238,224,255),
        red=new(255,59,27,255);
    float R(float a,float b)=>Mathf.Lerp(a,b,(float)rng.NextDouble());

    void V(Vector3 p,Color32 c,int type){
        verts.Add(p);colours.Add(c);uv.Add(new Vector2(type,0));
    }
    void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color32 col,int type=0){
        int n=verts.Count;
        V(a,col,type);V(b,col,type);V(c,col,type);V(d,col,type);
        indices.Add(n);indices.Add(n+1);indices.Add(n+2);
        indices.Add(n);indices.Add(n+2);indices.Add(n+3);
    }
    void Box(Vector3 p,float w,float h,float d,Color32 col,int type=0){
        Vector3 x=X*w*.5f,y=U*h*.5f,z=Z*d*.5f;
        Quad(p-x-y-z,p-x+y-z,p+x+y-z,p+x-y-z,col,type);
        Quad(p+x-y+z,p+x+y+z,p-x+y+z,p-x-y+z,col,type);
        Quad(p+x-y-z,p+x+y-z,p+x+y+z,p+x-y+z,col,type);
        Quad(p-x-y+z,p-x+y+z,p-x+y-z,p-x-y-z,col,type);
        Quad(p-x+y-z,p-x+y+z,p+x+y+z,p+x+y-z,col,type);
        Quad(p-x-y+z,p-x-y-z,p+x-y-z,p+x-y+z,col,type);
    }
    void Rod(Vector3 a,Vector3 b,float ra,float rb,Color32 c,int sides=6,int type=0){
        var axis=(b-a).normalized;
        var u=Vector3.Cross(axis,Mathf.Abs(axis.y)>.92f?Z:U).normalized;
        var v=Vector3.Cross(axis,u);
        var prev=u;
        for(int i=1;i<=sides;i++){
            float t=2*Mathf.PI*i/sides;
            var next=u*Mathf.Cos(t)+v*Mathf.Sin(t);
            Quad(a+prev*ra,a+next*ra,b+next*rb,b+prev*rb,c,type);
            prev=next;
        }
    }
    void Branch(Vector3 p,Vector3 dir,float length,float r,int depth){
        var tip=p+dir.normalized*length;
        Rod(p,tip,r,r*.6f,bark,5);
        if(depth<=0)return;
        var bend=new Vector3(R(-.48f,.48f),R(.01f,.38f),R(-.38f,.38f));
        Branch(tip,dir+bend,length*.79f,r*.69f,depth-1);
        float sign=R(0,1)>.5f?1:-1;
        Branch(Vector3.Lerp(p,tip,R(.5f,.96f)),new Vector3(sign*R(.45f,1),R(.08f,.85f),R(-.7f,.7f)),length*.81f,r*.46f,depth-1);
    }
    // Build around the hinge, extending along local +X to the centre latch.
    WardCourtyard(){}
    internal static Mesh GatePanel(){
        var g=new WardCourtyard();
        float width=GateHalf-.014f;
        Vector3 last=Vector3.zero;
        for(int i=0;i<=10;i++){
            float t=i/10f;
            Vector3 foot=X*(width*t)+U*.08f;
            Vector3 tip=foot+U*(2.04f+.43f*Mathf.SmoothStep(0,1,t));
            float radius=i==0 || i==10?.035f:.018f;
            g.Rod(foot,tip,radius,radius,iron,8);
            g.Rod(tip,tip+U*.14f,.055f,0,iron,6);
            if(i>0)g.Rod(last-U*.1f,tip-U*.1f,.035f,.035f,iron);
            last=tip;
        }
        foreach(float y in new[]{.25f,.4f,1.76f,1.91f})
            g.Box(new Vector3(width*.5f,y,0),width,.048f,.067f,iron);
        g.Rod(.42f*U,width*X+1.76f*U,.032f,.032f,iron,6);
        g.Box(new Vector3(width-.077f,1.12f,0),.15f,.29f,.1f,iron);
        var panel=new Mesh{name="Wrought iron gate"};
        panel.SetVertices(g.verts);
        panel.SetTriangles(g.indices,0);
        panel.RecalculateNormals();
        return panel;
    }

    void Gate(float side){
        var pillar=new Vector3(2.04f*side,0,GateZ);
        Box(pillar+1.42f*U,.59f,2.84f,.65f,stone,5);
        Box(pillar+.2f*U,.8f,.4f,.82f,iron);
        Box(pillar+2.79f*U,.77f,.17f,.85f,iron);
        Box(pillar+2.93f*U,.7f,.12f,.75f,stone);
        Box(pillar+3.13f*U,.21f,.28f,.21f,red,3);
        Box(pillar+3.29f*U,.3f,.06f,.3f,iron);
        var start=pillar+side*X*.27f;
        for(int i=0;i<64;i++){
            var post=start+X*(side*i*.18f);
            Rod(post,post+U*2.35f,.02f,.02f,iron,4);
            Rod(post+U*2.35f,post+U*2.52f,.058f,0,iron,4);
        }
        foreach(float y in new[]{.32f,1.76f,1.91f})
            Rod(start+U*y,start+U*y+X*(side*63*.18f),.036f,.036f,iron,4);
        for(int i=0;i<13;i++){
            var p=new Vector3(side*R(3.3f,15),0,R(4,44));
            if(p.z<GateZ+.5f)p.x=side*Mathf.Max(HalfWidth+.7f,Mathf.Abs(p.x));
            Branch(p,new Vector3(R(-.26f,.26f),1,R(-.14f,.14f)),R(2.1f,4.9f),R(.14f,.41f),5);
        }
        for(int i=0;i<240;i++){
            var p=new Vector3(side*R(HalfWidth-1.3f,HalfWidth),0,R(1,GateZ));
            Quad(p-X*.028f,p+X*.028f,p+new Vector3(R(-.18f,.18f),R(.12f,.55f),0),p-X*.028f,dark);
        }
    }

    void Perimeter(){
        // Mask the exposed ward interiors from outside, leaving the door arch clear.
        Box(new Vector3(0,7.55f,.42f),24,9.7f,.36f,stone,5);
        Box(new Vector3(0,3.12f,.93f),10,.24f,1.45f,iron);
        Box(new Vector3(0,2.77f,.63f),2.5f,.23f,.27f,iron);
        for(int side=-1;side<=1;side+=2){
            Box(new Vector3(6.55f*side,1.36f,.42f),10.86f,2.72f,.36f,stone,5);
            Box(new Vector3(1.25f*side,1.46f,.66f),.24f,2.92f,.22f,iron);
            Box(new Vector3(side*HalfWidth,1.8f,15),.38f,3.6f,30,stone,5);
            Box(new Vector3(side*HalfWidth,3.62f,15),.56f,.18f,30,iron);
            Box(new Vector3(side*HalfWidth,.27f,14),.58f,.54f,28,iron);
            for(int i=0;i<14;i++){
                var pier=new Vector3(side*HalfWidth,1.84f,.66f+i*2.08f);
                Box(pier,.74f,3.68f,.48f,stone,5);
                Box(pier+U*1.88f,.84f,.16f,.6f,iron);
            }
            for(int row=0;row<3;row++){
                for(int bay=0;bay<2;bay++){
                    var window=new Vector3(side*(2.01f+bay*1.6f),1.73f+row*3.21f,.62f);
                    Box(window,1.1f,1.67f,.09f,dark);
                    Box(window-U*.85f,1.28f,.1f,.3f,iron);
                    for(int bar=-2;bar<=2;bar++)
                        Box(window+X*(bar*.2f)+Z*.08f,.036f,1.7f,.05f,stone);
                    Box(window+Z*.09f,1.11f,.055f,.05f,iron);
                }
            }
        }
    }

    internal static readonly float[] Hurdles={13.65f,21.45f};
    const float Lane=2.76f;
    internal const float RailHeight=.83f;

    // The player's route and the animal's vaults share the same obstacle centres.
    internal static float Vault(float z){
        float best=0;
        foreach(float centre in Hurdles){
            float u=(z-centre)/2.35f;
            best=Mathf.Max(best,1-u*u);
        }
        return best;
    }

    internal static float NextRail(float z){
        foreach(float centre in Hurdles)if(z<centre)return centre-z;
        return float.PositiveInfinity;
    }

    // Solid mesh wings funnel the player onto the lit crossing. A single low box
    // covers the rails and casters so the controller can't snag between parts.
    void Blockade(Transform parent,float z,bool carts){
        var root=new GameObject(carts?"Triage — abandoned trolleys":"Isolation — pipe barricade").transform;
        root.SetParent(parent,false);
        root.localPosition=Z*z;
        Solid(root,U*(RailHeight*.5f),new Vector3(2*Lane,RailHeight,.51f));
        var rust=new Color32(129,72,47,255);
        var enamel=new Color32(142,173,158,255);
        var amber=new Color32(241,166,47,255);
        var stripe=new Color32(215,181,99,255);
        var origin=Z*z;
        for(int side=-1;side<=1;side+=2){
            float w=HalfWidth-Lane;
            var mid=X*(side*(Lane+.5f*w));
            Solid(root,mid+U*1.23f,new Vector3(w,2.46f,.46f));
            var wall=origin+mid;
            for(int i=0;i<3;i++)
                Box(wall+U*(.18f+i*1.02f),w,.105f,.15f,iron,7);
            for(int i=0;i<=22;i++){
                var p=wall+X*((i/22f-.5f)*w);
                bool pillar=i%11==0;
                float rad=pillar?.078f:.025f;
                Rod(p,p+U*(pillar?2.46f:2.29f),rad,rad,pillar?rust:iron,6);
            }
            for(int i=-1;i<=1;i+=2){
                var p=wall+X*(w*.49f*i)-Z*.075f;
                Rod(p+U*.2f,p-X*(w*.49f*i)+U*2.19f,.031f,.031f,iron);
            }
            var entry=origin+X*(side*Lane);
            Box(entry+U*1.21f,.164f,2.42f,.27f,rust);
            Box(entry+U*1.26f-Z*.14f,.116f,.43f,.024f,red,3);
            Box(entry+U*1.51f-Z*.1f,.21f,.057f,.19f,dark);
            Box(entry+U*.948f,.18f,.106f,.3f,iron);
        }
        if(carts){
            for(int cart=-1;cart<=1;cart++){
                var c=origin+X*(cart*1.835f);
                Box(c+U*.609f,1.806f,.086f,.51f,iron,7);
                Box(c+U*.702f,1.72f,.112f,.478f,enamel);
                Box(c+U*.175f,1.56f,.045f,.353f,rust);
                for(int end=-1;end<=1;end+=2){
                    var frame=c+X*(end*.758f);
                    for(int edge=-1;edge<=1;edge+=2){
                        var leg=frame+Z*(edge*.186f);
                        Rod(leg+U*.092f,leg+U*.798f,.028f,.028f,enamel,8,7);
                        Rod(leg+U*.083f-Z*.029f,leg+U*.083f+Z*.029f,.078f,.078f,dark,12);
                        Box(leg+U*.09f,.069f,.069f,.075f,iron);
                    }
                    Rod(frame+U*.797f-Z*.186f,frame+U*.797f+Z*.186f,.027f,.027f,enamel);
                    Rod(frame+U*.203f-Z*.18f,c+U*.59f-Z*.18f,.021f,.021f,iron);
                }
                // Red enamel medical crosses on the footboards.
                Box(c+U*.445f-Z*.205f,.365f,.295f,.025f,enamel);
                Box(c+U*.445f-Z*.223f,.18f,.055f,.016f,red,3);
                Box(c+U*.445f-Z*.223f,.055f,.18f,.016f,red,3);
            }
        }else{
            for(int i=0;i<3;i++){
                var p=origin+U*(.166f+i*.238f);
                Rod(p-X*Lane,p+X*Lane,.124f,.124f,i==1?iron:rust,12,7);
                for(int j=-2;j<=2;j++){
                    var band=p+X*(j*1.16f);
                    Rod(band-X*.061f,band+X*.061f,.143f,.143f,iron,10);
                }
            }
            for(int i=-2;i<=2;i++){
                Box(origin+X*(i*1.16f)+U*.36f,.108f,.72f,.434f,dark);
                Box(origin+X*(i*1.16f)+U*.249f-Z*.229f,.083f,.25f,.022f,amber,3);
            }
        }
        Box(origin+U*.761f,2*Lane,.134f,.52f,dark);
        for(int i=0;i<22;i++){
            var p=origin+X*(-Lane+.25f*i)+U*.7f-Z*.263f;
            var slash=X*.086f+U*.121f;
            Quad(p,p+slash,p+slash+X*.122f,p+X*.122f,carts?stripe:amber,3);
        }
        // Reflective upward chevrons can be read before the bottom of the rail leaves view.
        for(int i=-1;i<=1;i++){
            var tip=origin+X*(i*1.8f)+U*.008f-Z*1.87f;
            for(int s=-1;s<=1;s+=2){
                var tail=tip+X*(s*.32f)-Z*.39f;
                Quad(tip,tail,tail-Z*.118f,tip-Z*.118f,stripe,3);
            }
        }
    }


    void Chair(Transform parent){
        var chair=GameObject.Find("WheelChair") ?? GameObject.Find("WheelChair (1)");
        if(!chair || !chair.TryGetComponent<MeshCollider>(out var collider))return;
        var m=collider.sharedMesh;
        if(!m || !m.isReadable)return;
        int start=verts.Count;
        var rot=Quaternion.Euler(0,143,0);
        foreach(var point in m.vertices)V(rot*point+chairPosition,iron,7);
        foreach(int i in m.triangles)indices.Add(start+i);
        Solid(parent,chairPosition+.49f*U,new Vector3(.82f,.98f,.91f));
    }

    public WardCourtyard(Transform parent,Shader shader){
        // The side walls, roof and back of this enclosure carry a night sky.
        Box(new Vector3(0,5,23.05f),23,14,46,dark,1);
        Quad(new Vector3(-40,.001f,.035f),new Vector3(-40,.001f,46),new Vector3(40,.001f,46),new Vector3(40,.001f,.035f),stone,2);
        Perimeter();
        Gate(-1);Gate(1);
        for(int i=0;i<9;i++)
            Branch(new Vector3(R(-11,11),0,R(35,44)),U,R(2.7f,4.5f),R(.21f,.38f),5);
        var lamp=lampPosition;
        Rod(lamp,lamp+4.25f*U,.072f,.044f,iron,10);
        Rod(lamp+3.63f*U,lamp+4.22f*U-X*.7f,.032f,.032f,iron);
        Rod(lamp+4.22f*U,lamp+4.22f*U-X*1.22f,.045f,.045f,iron);
        Box(new Vector3(.33f,4.19f,5.9f),.64f,.13f,.37f,dark);
        Box(new Vector3(.33f,4.10f,5.9f),.56f,.058f,.3f,glow,4);
        Chair(parent);
        for(int i=0;i<Hurdles.Length;i++)Blockade(parent,Hurdles[i],i==0);
        // Recessed memorial lights lead to the gate.
        for(int i=0;i<5;i++){
            float z=8+i*4.25f;
            for(int side=-1;side<=1;side+=2){
                Vector3 post=new Vector3(side*3.7f,0,z);
                Box(post+.5f*U,.36f,1,.36f,stone,5);
                Box(post+1.1f*U,.21f,.22f,.21f,red,3);
                Box(post+1.24f*U,.34f,.065f,.34f,iron);
                Solid(parent,post+.62f*U,new Vector3(.36f,1.24f,.36f));
                Vector3 grave=new Vector3(side*5.4f,0,z-.6f);
                Box(grave+.33f*U,.78f,.66f,.23f,stone,5);
                Box(grave+.89f*U,.12f,.5f,.12f,iron);
                Box(grave+.99f*U,.44f,.11f,.12f,iron);
                Solid(parent,grave+.45f*U,new Vector3(.78f,.9f,.23f));
            }
        }
        for(int i=0;i<2;i++){
            var wing=new Vector3(i==0?-7.1f:8.6f,0,i==0?37:41);
            Box(wing+U*4.8f,10.6f,9.6f,3,iron,5);
            for(int row=0;row<3;row++){
                Box(wing+U*(row+1)*3.2f,10.9f,.16f,3.25f,dark);
                for(int col=0;col<7;col++){
                    var pane=wing+new Vector3(-4.5f+1.5f*col,1.66f+3.2f*row,-1.54f);
                    bool lit=R(0,1)>.76f;
                    Box(pane,.87f,1.68f,.06f,lit?new Color32(171,155,104,255):dark,lit?3:0);
                    Box(pane-Z*.05f,.055f,1.7f,.05f,iron);
                    Box(pane-Z*.05f,.9f,.055f,.05f,iron);
                }
            }
        }
        var obj=new GameObject("North courtyard");
        obj.transform.SetParent(parent,false);
        mesh=new Mesh{name="Rain courtyard",indexFormat=IndexFormat.UInt32};
        mesh.SetVertices(verts);mesh.SetColors(colours);mesh.SetUVs(0,uv);mesh.SetTriangles(indices,0);
        mesh.RecalculateNormals();
        obj.AddComponent<MeshFilter>().sharedMesh=mesh;
        material=new Material(shader);
        material.SetFloat("_Opened",Time.time);
        obj.AddComponent<MeshRenderer>().sharedMaterial=material;
        mesh.UploadMeshData(true);
        verts.Clear();colours.Clear();uv.Clear();indices.Clear();
        verts.TrimExcess();colours.TrimExcess();uv.TrimExcess();indices.TrimExcess();
    }
    public void Dispose(){Object.Destroy(material);Object.Destroy(mesh);}
}
