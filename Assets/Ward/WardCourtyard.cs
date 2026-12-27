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
        // Keep the middle open for the chase. Recessed memorial lights lead to the gate.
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
