using UnityEngine;
using System;

public sealed partial class MorticianRoom {
    readonly string[] alerts={"CALM","LISTENING","INVESTIGATING","AGGRESSIVE","HUNTING"};
    readonly string[] terminals={"A   12 V","B   24 V","C    6 V"};
    readonly string[] supply={"6 V","12 V","24 V"};
    readonly string[] batch={"08:40   /   TRAY 2","09:05   /   TRAY 4","07:15   /   TRAY 7"};
    readonly string[] landmarks={"by the glass cabinets","beside the linen shelves","under the windows","near the entrance","beside the patient"};
    int records;
    int NextTask(){
        for(int i=1;i<=3;i++)if(!rules.Complete(i))return i;
        return rules.Complete(0)?4:0;
    }
    void Focus(){
        focus=-1;float best=.76f;
        for(int i=0;i<stations.Length;i++){
            if(i<4 && rules.Complete(i))continue;
            Vector3 delta=stations[i].position-eye.position;
            float score=Vector3.Dot(eye.forward,delta.normalized);
            if(delta.magnitude<2.32f && score>best){best=score;focus=i;}
        }
    }
    void Open(int i){
        if(i==4 && rules.collected!=31){Notify("Collect all five tools first. Follow the highlighted station.");return;}
        panel=i;Freeze(true);stickDelay=.18f;noticeEnd=0;
        if(i>=1 && i<=3)records|=1<<(i-1);
    }
    void Take(int i){
        rules.Finish(i);Close();Notify(hints[i].Replace("Recover the syringe","Syringe")+"   /   recovered");
        for(int j=0;j<moved.Count;j++)if(stationFor[j]==i){
            moved[j].gameObject.SetActive(true);moved[j].position=stations[4].position+new Vector3((j-2)*.086f,.021f,0);
        }
        Play("Click",stations[i].position,.45f);
    }
    void ErrorSound(string sound,float strength){
        if(clickDelay>0)return;
        clickDelay=.63f;Noise(stations[panel].position,strength,sound);
    }
    void InputPuzzle(float dt){
        if(pad.buttonEast.wasPressedThisFrame){Close();return;}
        bool ok=pad.buttonSouth.wasPressedThisFrame;
        Vector2 stick=pad.leftStick.ReadValue();
        var dir=pad.dpad.ReadValue();if(dir.sqrMagnitude<.1f)dir=stick;
        int x=0,y=0;
        if(stickDelay<=0 && dir.magnitude>.52f){
            if(Mathf.Abs(dir.x)>Mathf.Abs(dir.y))x=(int)Mathf.Sign(dir.x);else y=(int)Mathf.Sign(dir.y);
            stickDelay=.213f;
        }
        switch(panel){
            case 0:
                if(!rules.unlocked){
                    rules.codeIndex=(rules.codeIndex+x+3)%3;int i=rules.codeIndex;
                    rules.digits[i]=(10+rules.digits[i]+y)%10;
                    if(ok){
                        if(rules.CheckCode()){Play("Click",stations[0].position,.44f);Notify("Latch released. Ease it open.");}
                        else{ErrorSound("Click",cfg.wrongNoise);Notify("Wrong code. Sort the recorded trays by time.");}
                    }
                }else{
                    float push=Mathf.Max(0,stick.y);
                    if(push>.67f)ErrorSound("Scrape",cfg.cabinetNoise);
                    rules.opening=Mathf.Clamp01(rules.opening+push*dt/Mathf.Max(.4f,cfg.cabinetSeconds));
                    if(rules.opening>=1)Take(0);
                }break;
            case 1:
                if(!rules.Pull(stick.y,dt)){ErrorSound("Scrape",cfg.wrongNoise);Notify(stick.y>rules.Centre?"Ease off the left stick.":"Push the left stick a little further up.",.6f);}
                else if(stick.y>.09f)ErrorSound("Click",cfg.drawerNoise);
                if(rules.drawer>=1)Take(1);break;
            case 2:
                rules.cursor=(rules.cursor+x-y+3)%3;
                if(ok){
                    if(!rules.Connect()){fxTime=Time.time+.36f;ErrorSound("Buzz",cfg.wrongNoise);Notify("Overload. Match the voltage.");}
                    else if(rules.wireIndex==3){Noise(stations[2].position,cfg.machineNoise,"Buzz");Take(2);}
                    else Play("Click",stations[2].position,.45f);
                }break;
            case 3:
                if(!rules.holding){if(ok)rules.holding=true;}
                else{
                    if(!rules.Lift(stick.x,stick.y,dt)){ErrorSound("Click",cfg.wrongNoise);Notify("Metal contact. Go around the black blocks.",1.2f);}
                    if(ok){
                        if(!rules.Place()){clickDelay=0;ErrorSound("Drop",cfg.dropNoise);Notify("Dropped. Try again.");}
                        else if(rules.trayCount>=3)Take(3);
                        else Play("Click",stations[3].position,.3f);
                    }
                }break;
            case 4:
                choice=(choice+5+x)%5;
                if(ok || pad.buttonWest.wasPressedThisFrame){
                    if(!tools.correctEquipment[choice]){Wrong();break;}
                    Close();Duck(false);Vibrate(0);AudioActive(false);done=true;
                    StopAllCoroutines();cap.gameObject.SetActive(false);arc.enabled=false;flash.SetActive(false);
                    actor.gameObject.SetActive(false);manager.TryInstrument(true);
                    surgeryLamp.intensity=1.7f;
                }break;
            default:if(ok || pad.buttonWest.wasPressedThisFrame)Close();break;
        }
    }
    GUIStyle type;
    readonly Color paper=new Color(.89f,.88f,.79f),mint=new Color(.43f,.84f,.75f),ink=new Color(.026f,.052f,.055f,.96f);
    void RectFill(float x,float y,float w,float h,Color c){
        var old=GUI.color;GUI.color=c;GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);GUI.color=old;
    }
    void Label(float x,float y,float w,string s,int size,Color c,bool left=false){
        type.fontSize=size;type.normal.textColor=c;type.alignment=left?TextAnchor.MiddleLeft:TextAnchor.MiddleCenter;
        GUI.Label(new Rect(x,y,w,size*1.65f),s,type);
    }
    void Row(float y,string s,int size=22)=>Label(270,y,740,s,size,paper);
    void Bar(float y,float t){
        RectFill(422,y,436,9,Color.gray);RectFill(422,y,436*Mathf.Clamp01(t),9,mint);
    }
    void OnGUI(){
        if(!inside || done || !actor || Time.timeScale<=0)return;
        if(type==null)type=new GUIStyle(GUI.skin.label){fontStyle=FontStyle.Bold};
        var old=GUI.matrix;
        GUI.matrix=Matrix4x4.Scale(new Vector3(Screen.width/1280f,Screen.height/720f,1));
        try{
            if(dead){
                if(deadTime<ScareDuration){ScareOverlay();return;}
                RectFill(0,0,1280,720,Color.black);Row(232,"THE MORTICIAN HEARD YOU",39);
                Row(327,"Stop moving when it listens. Throw a cap to draw it away.");
                Row(421,"Cross    /    Retry the operation",23);return;
            }
            var c=rules.State==0?Color.white:rules.State==1?Color.yellow:rules.State==2?new Color(1,.53f,.11f):new Color(1,.24f,.19f);
            RectFill(30,31,255,69,ink);
            for(int i=0;i<7;i++){
                float height=6+Mathf.Abs(Mathf.Sin(i*2+Time.time*4))*rules.level*.26f;
                RectFill(45+i*5,58-height/2,3,height,c);
            }
            Label(94,42,179,alerts[rules.State]+"   "+Mathf.RoundToInt(rules.level),17,c,true);
            RectFill(45,81,222,5,Color.gray);RectFill(45,81,2.22f*rules.level,5,c);
            RectFill(1015,30,235,174,ink);Label(1030,39,212,"01   /   OPERATING ROOM",15,mint,true);
            for(int i=0;i<5;i++){bool got=(rules.collected&(1<<i))!=0;Label(1030,69+25*i,214,(got?"[+]  ":"[  ]  ")+tools.equipmentNames[i],14,got?mint:paper,true);}
            Label(34,659,400,(crouch?"CROUCHED":"R3   Crouch")+"     R1   "+(throwDelay>0?"Cap in "+Mathf.CeilToInt(throwDelay)+"s":"Throw cap"),15,paper,true);
            if(panel<0){
                int next=NextTask();
                string goal=next==4?"Choose the tool":next==0?"Unlock the safe":"Inspect the "+titles[next].ToLowerInvariant();
                var delta=stations[next].position-eye.position;
                float angle=Vector3.SignedAngle(Ground(eye.forward)-Ground(Vector3.zero),Ground(delta)-Ground(Vector3.zero),Vector3.up);
                string turn=Mathf.Abs(angle)<24?"Ahead":Mathf.Abs(angle)>145?"Behind you":angle<0?"Left":"Right";
                RectFill(30,108,357,76,ink);
                Label(45,113,335,goal,18,mint,true);
                Label(45,145,335,turn+"   /   "+landmarks[next],16,paper,true);
                for(int i=0;i<stations.Length;i++){
                    if(i<4 && rules.Complete(i))continue;
                    Vector3 pos=labels[i].position;var v=eye.GetComponent<Camera>().WorldToViewportPoint(pos);
                    if(v.z<=0 || v.z>7 || v.x<.025f || v.x>.975f || v.y<.06f || v.y>.9f)continue;
                    float px=v.x*1280,py=(1-v.y)*720;
                    if(i==next){RectFill(px-9,py-9,18,18,ink);RectFill(px-5,py-5,10,10,mint);}
                }
                if(focus>=0){RectFill(375,551,530,50,ink);Row(557,"Square    /    "+titles[focus]);}
            }else{
                RectFill(265,131,750,444,ink);Label(288,155,704,titles[panel].ToUpperInvariant(),29,mint);
                Row(206,hints[panel]+(panel>=1 && panel<=3?"     |     Safe clue saved   "+batch[panel-1]:""),18);
                switch(panel){
                    case 0:
                        if(!rules.unlocked){
                            Row(251,records==7?"Enter the three tray numbers, earliest time first.":"Inspect the drawer, steriliser and loose sharps for clues.",20);
                            for(int i=0;i<3;i++){
                                Label(455+i*124,296,120,rules.digits[i].ToString(),41,i==rules.codeIndex?mint:paper);
                                Label(329+i*210,388,202,(records&(1<<i))!=0?batch[i]:titles[i+1]+"  ?",17,paper);
                            }
                            Row(445,"D-pad left/right selects a digit. Up/down changes it. Cross tests.",18);
                        }else{Row(271,"Hold the left stick halfway up until the bar fills.",22);Row(315,"Push too hard and the door will scrape.",18);Bar(381,rules.opening);}
                        break;
                    case 1:
                        Row(250,"Tilt the left stick UP to move the white line right.",21);Row(286,"Keep it in the green area. Let go to pause silently.",18);
                        RectFill(422,329,436,27,Color.gray);
                        float lo=Mathf.Clamp01(rules.Centre-Mathf.Max(.07f,cfg.safeWidth));
                        RectFill(422+436*lo,329,436*(Mathf.Clamp01(rules.Centre+Mathf.Max(.07f,cfg.safeWidth))-lo),27,mint);
                        RectFill(419+436*Mathf.Max(0,pad==null?0:pad.leftStick.y.ReadValue()),322,6,41,Color.white);
                        Bar(422,rules.drawer);Row(451,"Drawer open   "+Mathf.RoundToInt(100*rules.drawer)+"%",18);break;
                    case 2:
                        for(int i=0;i<3;i++){
                            int j=rules.wires[i];float yy=265+i*52;
                            Label(390,yy,102,supply[i],22,i==rules.wireIndex?mint:paper);
                            Label(762,yy,149,terminals[i],22,rules.cursor==i?mint:paper);
                            if(j>=0)for(int k=0;k<=80;k++)RectFill(510+k*3,yy+18+(j-i)*52*k/80f,4,3,mint);
                        }
                        Row(441,"D-pad up/down selects a socket. Press Cross to match "+supply[rules.wireIndex]+".",18);
                        Row(472,"The last connection starts a noisy sterilisation cycle.",16);break;
                    case 3:
                        Row(244,"Clamp "+(rules.trayCount+1)+" of 3    /    Go above or below the black blocks to reach green.",18);
                        RectFill(390,289,500,168,Color.gray);
                        foreach(int side in new[]{-1,1})RectFill(640+side*72-30,350,60,44,ink);
                        RectFill(640+250*rules.Target-40,349,80,47,mint);
                        RectFill(634+250*rules.trayX,356-143*rules.trayY,12,34,rules.holding?Color.yellow:paper);
                        Row(470,rules.holding?"Left stick moves the clamp. Press Cross inside green to release.":"Press Cross to pick up the white clamp.",18);break;
                    case 4:
                        Row(257,"Patient chart   /   Extract a fragment without cutting or injecting.",18);
                        Row(313,"<   "+tools.equipmentNames[choice]+"   >",30);
                        Row(433,"D-pad left/right changes tools. Cross or Square confirms.",18);break;
                }
                Row(521,"Circle    /    Back",17);
            }
            if(Time.time<noticeEnd){RectFill(176,602,928,45,ink);Label(182,609,916,message,18,paper);}
        }finally{GUI.matrix=old;}
    }
}
