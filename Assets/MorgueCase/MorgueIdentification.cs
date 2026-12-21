using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Events;

public class MorgueIdentification : MonoBehaviour
{
    public Transform report, orderly;
    public Transform[] bodies;
    public Light warningLight;
    public UnityEvent onIdentified = new UnityEvent();
    public bool Solved {get; private set;}
    public enum State { Explore, Report, Examine, Confirm, Attack, Dead, Cleared }
    public State Page {get; private set;}
    public int Target {get; private set;}
    public bool ReadReport {get;private set;}
    public int Focus {get;private set;}=-1;
    Camera eye;
    Vector3 initialPosition;
    Quaternion initialRotation;
    int selected;
    bool inside,paused;
    float oldTime,start;
    static readonly string[] bands={"Red band   /   one stripe","Red band   /   one stripe","Blue band   /   two stripes"};
    static readonly string[] effects={"Brass key","Pocket watch","Brass key"};
    static readonly string[] injuries={"Fractured right ankle","Fractured left ankle","Fractured left ankle"};
    static readonly string[] notes={
        "A porter found him pinned beneath the rear wheel.\nHis RIGHT ankle was broken. A brass key was still\nin his fist. We marked him with a red band.",
        "We lifted him out through the cab window.\nHis LEFT ankle was broken. I put his pocket watch\nin a bag and fastened a red band to his sheet.",
        "He was lying beyond the barrier with a broken\nLEFT ankle. We recovered a brass key from his coat.\nHis transfer band was blue."
    };
    void Start(){
        eye=GameObject.FindWithTag("Player").GetComponentInChildren<Camera>();
        initialPosition=orderly.position;initialRotation=orderly.rotation;
        Target=Random.Range(0,3);
    }
    void Open(State state){
        if(!paused){oldTime=Time.timeScale;Time.timeScale=0;paused=true;}
        Page=state;start=Time.unscaledTime;
    }
    void Close(){
        if(paused){Time.timeScale=oldTime;paused=false;}
        Page=State.Explore;
    }
    void ResetOrderly(){
        if(orderly)orderly.SetPositionAndRotation(initialPosition,initialRotation);
        if(warningLight)warningLight.enabled=false;
    }
    void OnDisable(){
        if(paused){ResetOrderly();Close();}
    }
    void Update(){
        var pad=Gamepad.current;
        bool x=pad!=null&&pad.buttonWest.wasPressedThisFrame;
        bool a=pad!=null&&pad.buttonSouth.wasPressedThisFrame;
        bool back=pad!=null&&pad.buttonEast.wasPressedThisFrame;
        float elapsed=Time.unscaledTime-start;
        if(Page==State.Attack){
            float t=Mathf.SmoothStep(0,1,elapsed/.58f);
            Vector3 goal=eye.transform.position+eye.transform.forward*.74f-Vector3.up*2.25f;
            orderly.position=Vector3.Lerp(initialPosition,goal,t);
            orderly.rotation=Quaternion.LookRotation(-Vector3.ProjectOnPlane(eye.transform.forward,Vector3.up).normalized);
            warningLight.transform.position=eye.transform.position+eye.transform.forward*.12f;
            warningLight.enabled=true;warningLight.intensity=1+t*2;
            if(elapsed>.95f){ResetOrderly();Open(State.Dead);}
            return;
        }
        if(Page==State.Dead){
            if(back){Target=(Target+Random.Range(1,3))%3;ReadReport=false;Close();}
            return;
        }
        if(Page==State.Cleared){if(back||a||elapsed>3.5f)Close();return;}
        if(Page==State.Report){if(back||x||a)Close();return;}
        if(Page==State.Examine){
            if(back)Close();
            else if(a&&ReadReport)Open(State.Confirm);
            return;
        }
        if(Page==State.Confirm){
            if(back)Open(State.Examine);
            else if(a){
                if(selected!=Target)Open(State.Attack);
                else{Solved=true;Open(State.Cleared);onIdentified.Invoke();}
            }
            return;
        }
        inside=false;Focus=-1;
        if(!eye||Time.timeScale<=0||Solved)return;
        var p=transform.InverseTransformPoint(eye.transform.position);
        inside=Mathf.Abs(p.x)<3.58f&&Mathf.Abs(p.z)<3.84f&&p.y>0&&p.y<3.75f;
        if(!inside)return;
        float score=.77f;
        for(int i=0;i<4;i++){
            var obj=i==3?report:bodies[i];
            Vector3 d=obj.position-eye.transform.position;
            float value=Vector3.Dot(d.normalized,eye.transform.forward)-d.magnitude*.028f;
            if(d.magnitude<2.48f&&value>score){score=value;Focus=i;}
        }
        if(!x||Focus<0)return;
        if(Focus==3){ReadReport=true;Open(State.Report);}
        else{selected=Focus;Open(State.Examine);}
    }
    void OnGUI(){
        if(!inside||(!paused&&(Time.timeScale<=0||Solved))||Page==State.Attack)return;
        var old=GUI.matrix;var depth=GUI.depth;GUI.depth=-150;
        float scale=Mathf.Min(Screen.width/1280f,Screen.height/720f);
        GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1280*scale)/2,(Screen.height-720*scale)/2,0),Quaternion.identity,Vector3.one*scale);
        Color ink=new Color(.104f,.109f,.10f),red=new Color(.48f,.10f,.064f),paper=new Color(.88f,.847f,.739f);
        void RectFill(float x,float y,float w,float h,Color c){
            var before=GUI.color;GUI.color=c;GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);GUI.color=before;
        }
        void Label(int x,int y,string text,int size,Color color,bool bold=false){
            var style=new GUIStyle(GUI.skin.label){fontSize=size,fontStyle=bold?FontStyle.Bold:FontStyle.Normal,alignment=TextAnchor.UpperLeft};
            style.normal.textColor=color;GUI.Label(new Rect(x,y,1230-x,300),text,style);
        }
        string id="M–0"+(selected+1);
        if(Page==State.Explore){
            RectFill(28,32,505,53,new Color(.02f,.04f,.04f,.83f));
            Label(45,45,ReadReport?"Identify the victim  •  Hold Y / Triangle for report":"Find the accident report on the desk",19,paper,true);
            if(Focus>=0){
                RectFill(425,604,430,56,new Color(0,0,0,.85f));
                Label(459,618,Focus==3?"X / Square     Read accident report":"X / Square     Inspect body M–0"+(Focus+1),21,paper,true);
            }
        }
        bool recall=ReadReport&&Gamepad.current!=null&&Gamepad.current.buttonNorth.isPressed&&(Page==State.Explore||Page==State.Examine);
        if(Page==State.Dead||Page==State.Cleared){
            RectFill(-2000,-2000,6000,6000,new Color(.025f,.012f,.012f,.97f));
            Label(312,240,Solved?"IDENTITY CONFIRMED":"YOU DIED",48,Solved?paper:new Color(.94f,.19f,.13f),true);
            Label(313,327,Solved?id+"   /   The Orderly accepts your finding.":id+" did not match the accident report.",25,paper);
            Label(313,437,Solved?"B / Circle    Continue":"B / Circle    Retry with a new report",20,paper,true);
        }else if(Page!=State.Explore||recall){
            RectFill(-2000,-2000,6000,6000,new Color(0,0,0,.64f));
            RectFill(232,93,816,534,paper);RectFill(232,93,11,534,red);
            Label(284,132,"ST. AGNES    /    MORTUARY                                      NIGHT SHIFT",19,red,true);
            RectFill(285,176,710,2,ink);
            if(Page==State.Report||recall){
                Label(284,197,"Accident report",38,ink,true);
                Label(284,260,"02:13    /    North gate    /    Prisoner transport",22,red,true);
                Label(284,312,"The van struck the gate. Three men arrived without ID.\n"+notes[Target],24,ink);
                Label(284,487,"Identify the man described above. Confirm only when certain.",20,red,true);
                Label(284,557,recall?"Release Y / Triangle to return":"B / Circle    Close report",20,ink,true);
            }else{
                Label(284,198,(Page==State.Confirm?"Confirm identity    /    ":"Intake record    /    ")+id,34,ink,true);
                Label(284,277,"TRANSFER TAG\n\nPROPERTY\n\nEXAMINATION",20,red,true);
                Label(552,273,bands[selected],23,ink);Label(552,323,effects[selected],23,ink);Label(552,373,injuries[selected],23,ink);
                Label(284,463,Page==State.Confirm?"A false identification will cost you your life.":ReadReport?"Hold Y / Triangle to compare the accident report.":"Read the report on the desk before identifying a body.",21,red,true);
                Label(284,551,Page==State.Confirm?"A / Cross    Confirm identity                B / Circle    Go back":ReadReport?"A / Cross    Select this body                B / Circle    Close":"B / Circle    Close",20,ink,true);
            }
        }
        GUI.matrix=old;GUI.depth=depth;
    }
}

