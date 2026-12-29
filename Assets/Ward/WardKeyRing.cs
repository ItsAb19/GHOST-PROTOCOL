using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;

// The room win set also owns the keys, so exam retries restore both together.
internal sealed class WardKeyRing
{
    internal static readonly (string id, string room, string name, Color color)[] keys = {
        ("stockroom","Stockroom Hunt","Red",new Color32(255,87,77,255)),
        ("supper","Midnight Supper","Orange",new Color32(255,154,58,255)),
        ("surgery","Mortician","Green",new Color32(111,221,126,255)),
        ("reports","Patient Reports","Blue",new Color32(86,154,255,255)),
        ("exam","Classroom Exam","Yellow",new Color32(255,233,81,255)),
        ("morgue","Morgue","Violet",new Color32(181,132,255,255)),
        ("signal","TV Anomaly","Cyan",new Color32(76,229,234,255)),
        ("chairs","Musical Chairs","Pink",new Color32(255,133,195,255)),
        ("visiting","Visiting Room","White",new Color32(241,244,243,255))
    };
    internal static readonly Color brass = new Color32(241,193,108,255);
    static readonly Color paper = new Color32(240,234,218,255);
    static readonly Color muted = new Color32(166,170,168,255);
    static readonly Color ink = new Color32(19,22,24,252);
    static readonly int[] cuts = {0,96,144,192,240,288,336};
    Texture2D icon;
    GUIStyle text;
    bool open;
    internal bool IsOpen => open;
    bool testKeys;
    internal bool Owns(HashSet<string> wins,string id) => testKeys || wins.Contains(id);
    internal bool BrassReady(SeveredHunt hunt) => testKeys || (hunt && hunt.Total>0 && hunt.Count==hunt.Total);
#if UNITY_EDITOR
    internal void GiveAllForTesting() => testKeys=true;
#endif
    internal static bool PlayStation => Gamepad.current is DualShockGamepad;
    internal static string CollectionButton => PlayStation ? "Touchpad" : "View/Select";

    public void UpdateInput(bool visible)
    {
        var pad=Gamepad.current;
        if(!visible || pad==null){
            open=false;
            return;
        }
        var button=pad is DualShockGamepad sony ? sony.touchpadButton : pad.selectButton;
        if(button?.wasPressedThisFrame==true)open=!open;
    }

    int latest;
    float until;

    public void Award(string id)
    {
        for(int i=0;i<keys.Length;i++)
            if(keys[i].id==id){latest=i;until=Time.time+3f;return;}
    }

    public void Dispose(){if(icon) Object.Destroy(icon);}

    // A single stamped metal silhouette, split at the bow, shaft and teeth.
    static Texture2D MakeIcon()
    {
        var t=new Texture2D(336,96,TextureFormat.RGBA32,false);
        t.wrapMode=TextureWrapMode.Clamp;
        var pixels=new Color32[336*96];
        for(int y=0;y<96;y++)
        for(int x=0;x<336;x++){
            float r=Mathf.Sqrt((x-46)*(x-46)+(y-48)*(y-48));
            bool bow=r<43 && r>25;
            bool bar=x>=76 && y>=39 && y<=57;
            bool collar=(x>=79 && x<93 || x>=226 && x<236) && y>=32 && y<=64;
            bool bit=y<40 && (x>=244 && x<264 && y>=9 || x>=264 && x<281 && y>=23 ||
                              x>=291 && x<309 && y>=17 || x>=317 && x<333 && y>=6);
            if(!(bow||bar||collar||bit))continue;
            float light=bow ? .72f+.26f*(y-5)/86f : .66f+.34f*Mathf.Clamp01(y/54f);
            if(bow && (r>40||r<28) || bar && y>51 || collar && x%8<3)light=1;
            if(bar && y<43)light=.5f;
            pixels[y*336+x]=new Color(light,light,light,1);
        }
        t.SetPixels32(pixels);
        t.Apply(false,true);
        return t;
    }

    void Write(float x,float y,float w,string value,Color color,int size=16,bool right=false)
    {
        text.fontSize=size;
        text.normal.textColor=color;
        text.alignment=right?TextAnchor.MiddleRight:TextAnchor.MiddleLeft;
        GUI.Label(new Rect(x,y,w,28),value,text);
    }

    internal void Key(float x,float y,float width,Color color)
    {
        if(!icon)icon=MakeIcon();
        GUI.color=color;
        GUI.DrawTexture(new Rect(x,y,width,width*96/336),icon);
        GUI.color=Color.white;
    }

    void Pieces(SeveredHunt hunt,float x,float y,float scale)
    {
        bool complete=BrassReady(hunt);
        foreach(var trial in hunt.trials){
            int i=trial.index;
            if(i<0||i>=cuts.Length-1)continue;
            int start=cuts[i], width=cuts[i+1]-start;
            float gap=complete||i==0?0:3;
            GUI.color=complete || trial.Collected>0?brass:new Color(.32f,.34f,.35f,.75f);
            GUI.DrawTextureWithTexCoords(new Rect(x+(start+gap)*scale,y,(width-gap)*scale,96*scale),
                icon,new Rect((start+gap)/336f,0,(width-gap)/336f,1));
        }
        GUI.color=Color.white;
    }

    public void Draw(HashSet<string> wins,SeveredHunt hunt,float hudScale)
    {
        if(Event.current.type!=EventType.Repaint)return;
        if(!icon)icon=MakeIcon();
        text ??= new GUIStyle(GUI.skin.label){fontStyle=FontStyle.Bold};
        int count=0;
        foreach(var k in keys)if(Owns(wins,k.id))count++;
        string total=count+" / "+keys.Length;
        if(!open){
            const float x=24, y=23;
            float height=hunt?86:61;
            WardProgress.Fill(new Rect(x,y,280,height),new Color(.037f,.028f,.028f,.82f));
            WardProgress.Fill(new Rect(x,y,3,height),brass);
            Write(x+15,y+3,145,"COLLECTION",brass,13);
            Write(x+145,y+3,120,"Press "+CollectionButton,paper,13,true);
            Write(x+15,y+29,145,"Puzzle keys",paper,15);
            Write(x+145,y+29,120,total,paper,15,true);
            if(hunt){
                Write(x+15,y+53,145,"Brass key",paper,15);
                Write(x+145,y+53,120,BrassReady(hunt)?"Assembled":hunt.Count+" / "+hunt.Total+" pieces",paper,15,true);
            }
            if(Time.time<until){
                var k=keys[latest];
                float top=y+height+8;
                WardProgress.Fill(new Rect(x,top,280,50),ink);
                
                Write(x+15,top+11,250,k.name+" key found",k.color);
            }
            return;
        }

        float s=Mathf.Min(Screen.width/792f,Screen.height/674f,2f);
        GUI.matrix=Matrix4x4.Scale(new Vector3(s,s,1));
        float w=Screen.width/s,h=Screen.height/s;
        WardProgress.Fill(new Rect(0,0,w,h),new Color(0,0,0,.6f));
        GUI.BeginGroup(new Rect(24,23,744,627));
        WardProgress.Fill(new Rect(0,0,744,627),ink);
        WardProgress.Fill(new Rect(0,0,744,4),brass);
        Write(26,22,410,"KEY COLLECTION",paper,23);
        Write(444,22,274,total+"   PUZZLE KEYS",brass,16,true);
        for(int i=0;i<keys.Length;i++){
            var k=keys[i];
            bool owned=Owns(wins,k.id);
            float l=26+i%2*352, top=68+i/2*73;
            WardProgress.Fill(new Rect(l,top,340,65),new Color(.16f,.18f,.19f));
            if(owned)WardProgress.Fill(new Rect(l,top,3,65),k.color);
            Key(l+14,top+20,87,owned?k.color:Color.gray);
            Write(l+114,top+6,140,k.name+" key",k.color,17);
            Write(l+114,top+31,220,k.room,paper,15);
            Write(l+245,top+6,82,owned?"FOUND":"MISSING",owned?k.color:muted,13,true);
        }
        if(hunt){
            WardProgress.Fill(new Rect(26,447,692,1),muted);
            Write(28,474,290,"BRASS KEY",brass,20);
            Write(28,508,290,BrassReady(hunt)?"Assembled":hunt.Count+" / "+hunt.Total+" fragments",paper,17);
            Pieces(hunt,356,461,1);
        }
        Write(26,576,692,"Press "+CollectionButton+" to close",muted,15,true);
        GUI.EndGroup();
        GUI.matrix=Matrix4x4.Scale(new Vector3(hudScale,hudScale,1));
    }
}
