using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class VisitingRoom {
    // Each bit describes a contradiction between the admission sheet and independent evidence.
    readonly int[] mismatch=new int[4];
    readonly int[] order={0,1,2,3};
    static readonly string[] patients={"Edith Vale","Jonah Moss","Ruth Bell","Felix Reed"};
    static readonly string[] guests={"Ada Vale","Peter Moss","Elsie Bell","Anne Reed"};
    static readonly string[] dates={"09","11","14","16"};
    int serial;
    internal void Roll(){
        int previous=target;
        int swap=Random.Range(0,3);
        target=previous<0?Random.Range(0,4):(previous+swap+1)%4;
        serial=Random.Range(23,84);
        for(int i=3;i>0;i--){
            int j=Random.Range(0,i+1);
            (order[i],order[j])=(order[j],order[i]);
        }
        for(int i=0;i<4;i++)mismatch[i]=i==target?7:1<<((++swap)%3);
    }
    static readonly Color paper=new Color32(226,219,196,255), charcoal=new Color32(26,29,28,255),
        blood=new Color32(124,33,31,255),amber=new Color32(244,192,116,255),pale=new Color32(242,238,221,255),
        night=new Color(.016f,.019f,.021f,.93f);
    GUIStyle type;
    Texture2D edges;
    void Lens(float w,float h,float opacity,bool cctv){
        if(!edges){
            const int size=192;
            edges=art.Own(new Texture2D(size,size,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp});
            var pixels=new Color32[size*size];
            for(int y=0;y<size;y++)for(int x=0;x<size;x++){
                float u=x*2f/size-1,v=y*2f/size-1;
                float shade=SmoothStep(0,1,InverseLerp(.04f,1.72f,u*u+v*v));
                pixels[y*size+x]=new Color32(11,6,7,(byte)(shade*242));
            }
            edges.SetPixels32(pixels);edges.Apply(false,true);
        }
        var old=GUI.color;
        GUI.color=new Color(1,1,1,opacity);
        GUI.DrawTexture(new Rect((1280-w)/2,(720-h)/2,w,h),edges);
        GUI.color=old;
        if(cctv){
            RectAt((1280-w)/2,(720-h)/2,w,h,new Color(.02f,.16f,.15f,.17f));
            for(float y=(720-h)/2;y<(720+h)/2;y+=6)
                RectAt((1280-w)/2,y,w,1,new Color(0,0,0,.14f));
            RectAt(48,39,274,46,night);
            RectAt(66,55,13,13,new Color(.92f,.18f,.09f));
            TextAt(95,39,218,46,"REC   /   BOOTH  13",20,pale,false,true);
            TextAt(990,39,245,46,"19 : 00 : 0"+FloorToInt(age),24,pale,true,true);
        }
    }
    void RectAt(float x,float y,float w,float h,Color c)=>WardProgress.Fill(new Rect(x,y,w,h),c);
    void TextAt(float x,float y,float w,float h,string line,int size,Color c,bool centre=false,bool bold=false){
        type??=new GUIStyle(GUI.skin.label){padding=new RectOffset(),clipping=TextClipping.Clip};
        type.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;type.fontSize=size;
        type.alignment=centre?TextAnchor.MiddleCenter:TextAnchor.MiddleLeft;
        type.normal.textColor=type.hover.textColor=type.active.textColor=type.focused.textColor=c;GUI.Label(new Rect(x,y,w,h),line,type);
    }
    string inspect=>WardKeyRing.PlayStation?"Square":"X";
    string yes=>WardKeyRing.PlayStation?"Cross":"A";
    string cancel=>WardKeyRing.PlayStation?"Circle":"B";
    void Cue(string s){
        RectAt(190,635,900,53,night);RectAt(190,635,4,53,amber);
        TextAt(195,635,890,53,s,23,pale,true,true);
    }
    void Folder(){
        int id=order[page],mask=mismatch[page];
        string code="K-"+(serial*10+id);
        string band=(mask&1)!=0?"K-"+(serial*10+id+5):code;
        string visitor=guests[(id+((mask&2)!=0?1:0))%4];
        int day=int.Parse(dates[id]);
        string admission=dates[id]+" OCT  1968";
        string death=(day+((mask&4)!=0?-3:5)).ToString("00")+" OCT  1968";
        RectAt(0,0,1280,720,new Color(0,0,0,.47f));
        RectAt(190,96,916,521,new Color(0,0,0,.53f));
        RectAt(184,88,912,520,paper);
        RectAt(184,88,12,520,blood);
        RectAt(216,118,62,64,blood);
        TextAt(216,118,62,64,"0"+(page+1),31,pale,true,true);
        TextAt(300,113,440,30,"VISITING ROOM    /    TABLE 0"+(page+1),16,blood,false,true);
        TextAt(298,140,480,48,patients[id],34,charcoal,false,true);
        for(int i=0;i<4;i++){
            float x=823+i*60;
            if(i==page)RectAt(x,120,50,48,charcoal);
            TextAt(x,120,50,48,(seen&(1<<i))!=0?"0"+(i+1):"–",20,i==page?paper:charcoal,true,true);
        }
        RectAt(216,204,844,2,charcoal);
        TextAt(224,214,395,34,"ADMISSION FILE",18,blood,false,true);
        TextAt(662,214,394,34,"WARD EVIDENCE",18,blood,false,true);
        RectAt(636,220,1,217,new Color(0,0,0,.28f));
        void Row(float y,string l,string v,string r,string w){
            TextAt(224,y,178,48,l,19,charcoal);TextAt(392,y,236,48,v,21,charcoal,false,true);
            TextAt(662,y,175,48,r,19,charcoal);TextAt(818,y,245,48,w,21,charcoal,false,true);
            RectAt(216,y+53,844,1,new Color(0,0,0,.25f));
        }
        Row(256,"Patient ID",code,"Wristband",band);
        Row(318,"Visitor pass",guests[id],"Signed in",visitor);
        Row(380,"Admitted",admission,"Death register",death);
        TextAt(224,453,835,36,"Look for a wrong ID, a wrong visitor AND a death before admission.",20,blood,false,true);
        TextAt(224,499,838,33,"D-pad left / right   Browse collected files",19,charcoal);
        TextAt(224,539,835,43,(seen==15?yes+"   Accuse this patient":"Read all four files before accusing anyone")+"       /       "+cancel+"   Close",21,charcoal,false,true);
        if(state==Phase.Confirm){
            RectAt(184,88,912,520,new Color(.03f,.02f,.015f,.86f));
            RectAt(272,245,736,208,night);
            RectAt(272,245,736,4,blood);
            TextAt(280,264,720,52,"Report "+patients[id]+" at table 0"+(page+1)+"?",30,pale,true,true);
            TextAt(280,322,720,40,"A false report will wake the entire room.",21,amber,true);
            TextAt(280,382,720,42,yes+"   Confirm          /          "+cancel+"   Review",23,pale,true,true);
        }
    }
    void OnGUI(){
        if(!player||Time.timeScale<=0||(!Busy&&!atDoor))return;
        float s=Min(Screen.width/1280f,Screen.height/720f);
        var old=GUI.matrix;int depth=GUI.depth;GUI.depth=-85;
        float w=Screen.width/s,h=Screen.height/s;
        GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1280*s)/2,(Screen.height-720*s)/2),Quaternion.identity,Vector3.one*s);
        void Shade(float a){RectAt((1280-w)/2,(720-h)/2,w,h,new Color(.004f,.002f,.003f,Clamp01(a)));}
        if(Busy && state!=Phase.Dead)Lens(w,h,state==Phase.Attack?1:.83f,state==Phase.Reflection);
        if(!Busy){if(atDoor)Cue(inspect+"    Open visiting room");}
        else if(state==Phase.Attack){
            if(age>=1.29f)RectAt((1280-w)/2,(720-h)/2,w,h,new Color(.44f,.004f,.009f,.21f));
            if(age>.79f && age<1.29f)Shade(1);
            else if(age>=1.29f)Shade((age-1.91f)*4);
        }else if(state==Phase.Dead){
            Shade(1);
            TextAt(0,220,1280,94,"YOU NEVER LEFT",52,pale,true,true);
            TextAt(0,317,1280,48,remaining<=0?"Visiting hours expired.":"You reported a registered patient.",24,amber,true);
            TextAt(0,416,1280,44,yes+"   /   "+cancel+"      Retry visiting hours",23,pale,true,true);
        }else if(state==Phase.Reward){
            Shade(1-age*2);
            Cue(near<0?"Take the white key from table 0"+(target+1):inspect+"    Take white key");
        }else if(state==Phase.Reflection){
            Shade(Max(1-age*3,(age-3.48f)*3));
            RectAt(375,562,530,57,night);
            TextAt(0,563,1280,55,age<1.7f?"WHITE KEY   /   RECEIVED":"PATIENT 13     /     YOU",26,pale,true,true);
        }else{
            Shade(Max(.94f-age*1.7f,blink*2.24f));
            if(state==Phase.Search){
                if(clock<8){
                    RectAt(226,495,828,91,night);
                    TextAt(242,498,796,39,"WARD PA    /    Visiting hours are over.",21,amber,true,true);
                    TextAt(242,536,796,43,"One of these patients was never admitted. Find them.",24,pale,true);
                }
                if(latch.enabled && (pos-entry).sqrMagnitude<2.6f && Vector3.Dot(eye.forward,Vector3.left)>.65f)Cue("Door locked    /    Identify the unregistered patient");
                else Cue(near<0?"Face a file on the centre aisle   /   "+inspect+"   Inspect":inspect+"   Read file    /    Table 0"+(near+1));
            }else Folder();
            int total=CeilToInt(remaining);
            RectAt(331,18,618,56,night);
            TextAt(352,18,330,54,"13    /    VISITING HOURS",21,pale,false,true);
            int count=0;for(int i=0;i<4;i++)if((seen&(1<<i))!=0)count++;
            TextAt(648,18,136,54,count+" / 4 FILES",18,amber,true,true);
            TextAt(804,18,130,54,(total/60).ToString("00")+":"+(total%60).ToString("00"),28,remaining<=15?new Color(1,.32f,.26f):pale,true,true);
            RectAt(331,71,618*remaining/90,3,remaining<=15?Color.red:amber);
        }
        GUI.matrix=old;GUI.depth=depth;
    }
}
