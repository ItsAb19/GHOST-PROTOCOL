using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public sealed partial class MorticianRoom {
    Transform[] stations=new Transform[8],labels=new Transform[8];
    readonly string[] titles={"Instrument safe","Damaged drawer","Steriliser","Loose sharps","Surgical selection","Admission chart","Autoclave ticket","Ward register"};
    readonly string[] hints={"Recover the syringe","Large scissors","Surgical forceps","Small and medium scissors","Choose the instrument","08:40    /    Tray 2","09:05    /    Tray 4","07:15    /    Tray 7"};
    readonly List<Transform> moved=new List<Transform>();
    readonly List<int> stationFor=new List<int>();
    readonly Dictionary<string,AudioClip> clips=new Dictionary<string,AudioClip>();
    AudioSource breath,pulse;
    AudioSource[] sounds=new AudioSource[12];int voice;
    Light surgeryLamp,arc;
    GameObject flash;
    Transform lid,slide,door,cap;
    Material dark,metal,ivory,green,red,lightMat;
    Material Paint(Color color,bool glow=false){
        var sh=UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline?Shader.Find("Universal Render Pipeline/Lit"):Shader.Find("Standard");
        if(!sh)sh=Shader.Find("Sprites/Default");
        Material m=new Material(sh);m.color=color;
        if(glow && m.HasProperty("_EmissionColor")){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",color*.64f);}
        materials.Add(m);return m;
    }
    Transform Node(string label,Vector3 pos,Transform parent=null){
        var t=new GameObject(label).transform;t.SetParent(parent?parent:transform,false);t.localPosition=pos;return t;
    }
    Transform Part(Transform root,string label,Vector3 p,Vector3 size,Material m,bool solid=false){
        var o=GameObject.CreatePrimitive(PrimitiveType.Cube);o.name=label;o.transform.SetParent(root,false);
        o.transform.localPosition=p;o.transform.localScale=size;o.GetComponent<Renderer>().sharedMaterial=m;
        o.GetComponent<Collider>().enabled=solid;return o.transform;
    }
    AudioSource Source(Transform t,float space){
        var src=t.gameObject.AddComponent<AudioSource>();src.playOnAwake=false;src.spatialBlend=space;
        src.rolloffMode=AudioRolloffMode.Linear;src.minDistance=1;src.maxDistance=10;src.dopplerLevel=0;return src;
    }
    void Play(string name,Vector3 point,float volume){
        if(!inside || !clips.TryGetValue(name,out var clip) || !clip)return;
        var src=sounds[voice++%sounds.Length];src.transform.position=point+Vector3.up*.25f;
        src.pitch=Random.Range(.87f,1.13f);src.PlayOneShot(clip,volume);
    }
    void AudioActive(bool on){
        if(!breath || !pulse)return;
        if(on){breath.Play();pulse.Play();}
        else{breath.Stop();pulse.Stop();foreach(var src in sounds)if(src)src.Stop();}
    }
    void Build(TextAsset file,Shader shader){
        centre=new Vector3(-11.61f,Floor,-10.52f);
        home=centre-Vector3.forward*1.08f;
        beast=Node("The Mortician",home);actor=beast.gameObject.AddComponent<MorticianView>();actor.Load(file,shader);
        foreach(string key in new[]{"Breath","Buzz","Whisper","Shriek","Scrape","Step","Wet","Pulse","Crack","Click","Drop"})
            clips[key]=Resources.Load<AudioClip>("Mortician/"+key);
        for(int i=0;i<sounds.Length;i++)sounds[i]=Source(Node("Spatial effect",home),1);
        breath=Source(beast,1);breath.loop=true;breath.volume=.51f;breath.clip=clips["Breath"];
        pulse=Source(transform,0);pulse.loop=true;pulse.volume=0;pulse.clip=clips["Pulse"];
        dark=Paint(new Color(.085f,.139f,.14f));metal=Paint(new Color(.32f,.37f,.36f));
        ivory=Paint(new Color(.66f,.604f,.432f));green=Paint(new Color(.28f,.75f,.62f),true);
        red=Paint(new Color(.75f,.17f,.08f),true);lightMat=Paint(new Color(.66f,.83f,.8f),true);
        void Station(int i,float x,float y,float z,float yaw){
            var t=stations[i]=Node(titles[i],new Vector3(x,Floor+y,z));t.rotation=Quaternion.Euler(0,yaw,0);
            if(i!=4){
                bool paper=i>=5;
                Part(t,"Plate",Vector3.zero,paper?new Vector3(.29f,.372f,.018f):new Vector3(.581f,.39f,.338f),paper?ivory:dark,!paper);
                Part(t,"Indicator",new Vector3(0,.133f,paper?.014f:.179f),new Vector3(.218f,.029f,.012f),paper?dark:green);
                if(paper)for(int j=0;j<6;j++)Part(t,"Register",new Vector3(-.015f,.077f-.034f*j,.012f),new Vector3(.194f-.013f*(j%3),.008f,.004f),dark);
                if(!paper){
                    Part(t,"Base",new Vector3(0,-(y+.195f)/2,0),new Vector3(.49f,y-.195f,.297f),metal,true);
                    Part(t,"Skirting",new Vector3(0,-y+.051f,0),new Vector3(.558f,.099f,.355f),dark);
                }
            }
            labels[i]=Node("Marker",new Vector3(0,i==4?.16f:.304f,0),t);
        }
        Station(0,-7.99f,1.08f,-9.367f,-90);
        Station(1,-15.37f,.88f,-11.72f,90);
        Station(2,-9.32f,1.03f,-13.25f,0);
        Station(3,-13.37f,.88f,-7.94f,180);
        Station(4,-12.307f,.823f,-9.575f,180);
        Station(5,-12.24f,1.17f,-7.49f,180);
        Part(stations[5],"Chart stand",new Vector3(0,-.29f,-.032f),new Vector3(.035f,.26f,.035f),metal);
        Station(6,-8.01f,1.29f,-12.52f,-90);
        Station(7,-15.78f,1.42f,-11.46f,90);
        door=Node("Safe hinge",new Vector3(-.27f,0,.177f),stations[0]);
        Part(door,"Safe door",new Vector3(.27f,-.04f,0),new Vector3(.54f,.276f,.027f),metal);
        for(int i=0;i<3;i++)Part(door,"Tumbler",new Vector3(.18f+.076f*i,-.04f,.034f),new Vector3(.058f,.102f,.047f),dark);
        slide=Node("Drawer runners",Vector3.zero,stations[1]);
        Part(slide,"Drawer",new Vector3(0,-.039f,.134f),new Vector3(.53f,.24f,.123f),metal);
        Part(slide,"Pull",new Vector3(0,-.039f,.216f),new Vector3(.208f,.03f,.044f),dark);
        lid=Part(stations[2],"Hatch",new Vector3(0,-.04f,.189f),new Vector3(.476f,.245f,.03f),metal);
        for(int j=0;j<3;j++)Part(stations[2],"Fuse",new Vector3(-.185f+.041f*j,.128f,.185f),new Vector3(.025f,.044f,.017f),red);
        for(int j=0;j<6;j++)Part(stations[3],"Loose clamp",new Vector3(-.19f+j*.076f,.212f,.018f),new Vector3(.019f,.015f,.241f),metal).localRotation=Quaternion.Euler(0,5+j*7,0);
        var tray=GameObject.Find("Surgeon_assets");
        if(tray){
            var scissors=new List<Renderer>();
            foreach(var r in tray.GetComponentsInChildren<Renderer>(true)){
                string n=r.name.ToLowerInvariant();
                if(n.Contains("scissor")||n.Contains("forcep")||n.Contains("forecep"))scissors.Add(r);
                else if(n.Contains("syringe"))MoveInstrument(r,0);
            }
            scissors.Sort((a,b)=>b.bounds.size.sqrMagnitude.CompareTo(a.bounds.size.sqrMagnitude));
            int size=0;
            foreach(var r in scissors){
                var n=r.name.ToLowerInvariant();
                MoveInstrument(r,n.Contains("for")?2:size++==0?1:3);
            }
        }
        surgeryLamp=Node("Theatre lamp",centre+Vector3.up*2.83f).gameObject.AddComponent<Light>();
        surgeryLamp.type=LightType.Spot;surgeryLamp.transform.rotation=Quaternion.Euler(90,0,0);surgeryLamp.spotAngle=95;surgeryLamp.range=4.1f;
        surgeryLamp.color=new Color(.74f,1,.95f);surgeryLamp.shadows=LightShadows.Soft;surgeryLamp.intensity=1.8f;
        arc=Node("Electrical arc",new Vector3(0,.13f,.34f),stations[2]).gameObject.AddComponent<Light>();
        arc.range=1.85f;arc.color=new Color(.34f,.68f,1);arc.enabled=false;
        cap=Part(transform,"Discarded stopper",Vector3.zero,new Vector3(.055f,.062f,.055f),metal);cap.gameObject.SetActive(false);
        // A freestanding folded screen leaves a pocket between the fabric and the west wall.
        var screen=Node("Recovery bay privacy screen",new Vector3(-14.62f,Floor,-10.38f));
        screen.rotation=Quaternion.Euler(0,90,0);
        Part(screen,"Privacy backing",new Vector3(0,1,0),new Vector3(1.05f,1.54f,.036f),dark,true);
        for(int i=0;i<15;i++)Part(screen,"Canvas fold",new Vector3(-.49f+.07f*i,1.01f,.026f),new Vector3(.064f,1.51f,.047f),dark).localRotation=Quaternion.Euler(0,22,0);
        foreach(float x in new[]{-.53f,.53f})Part(screen,"Post",new Vector3(x,.91f,0),new Vector3(.04f,1.82f,.048f),metal,true);
        Part(screen,"Crossbar",new Vector3(0,1.8f,0),new Vector3(1.1f,.038f,.044f),metal);
        var sparks=Node("Blown fuse",new Vector3(0,.139f,.216f),stations[2]);
        for(int i=0;i<9;i++)Part(sparks,"Spark",new Vector3(.023f*i-.1f,.01f*(i%3),.045f),new Vector3(.007f,.008f,.09f+.015f*i),lightMat).localRotation=Quaternion.Euler(16*i,23*i,0);
        sparks.gameObject.SetActive(false);flash=sparks.gameObject;
        Map();ResetProps();
    }
    void MoveInstrument(Renderer r,int station){
        var holder=Node("Recovered "+r.name,stations[station].position+Vector3.up*.215f+Vector3.right*(station==3?.075f*(moved.Count%2==0?1:-1):0));
        r.transform.SetParent(holder,true);r.transform.position+=holder.position-r.bounds.center;
        holder.localScale=Vector3.one*Mathf.Min(1,.38f/Mathf.Max(.01f,r.bounds.size.magnitude));
        moved.Add(holder);stationFor.Add(station);
    }
    void ResetProps(){
        for(int i=0;i<moved.Count;i++)moved[i].gameObject.SetActive(stationFor[i]==3);
        door.localRotation=Quaternion.identity;slide.localPosition=Vector3.zero;lid.gameObject.SetActive(true);
        arc.enabled=false;flash.SetActive(false);cap.gameObject.SetActive(false);
    }
    void UpdateProps(float dt){
        pulse.volume=Mathf.Clamp01((rules.level-30)/65)*.52f;pulse.pitch=.92f+rules.level*.006f;
        surgeryLamp.intensity=1.76f+Mathf.Sin(Time.time*53)*.058f-(Mathf.Repeat(Time.time,8.2f)<.096f?.39f:0);
        door.localRotation=Quaternion.Euler(0,-91*rules.opening,0);slide.localPosition=Vector3.forward*rules.drawer*.19f;
        lid.gameObject.SetActive(!rules.Complete(2));
        arc.enabled=fxTime>Time.time;flash.SetActive(arc.enabled);if(arc.enabled)arc.intensity=Random.Range(1f,6f);
    }
    void Toss(){
        throwDelay=7;
        Vector3 p=eye.position,v=eye.forward;
        var end=Physics.Raycast(p,v,out var hit,5,~0,QueryTriggerInteraction.Ignore)?hit.point-v*.11f:p+5*v;
        if(!InRoom(Ground(end)+Vector3.up)){Notify("Aim at a surface inside the theatre.");throwDelay=0;return;}
        StartCoroutine(Flight(p,Ground(end)+Vector3.up*.05f));
    }
    IEnumerator Flight(Vector3 from,Vector3 to){
        cap.gameObject.SetActive(true);
        for(float t=0;t<1;t+=Time.deltaTime*1.9f){
            cap.position=Vector3.Lerp(from,to,t)+Vector3.up*Mathf.Sin(Mathf.PI*t)*.42f;yield return null;
        }
        cap.gameObject.SetActive(false);if(!dead && !done)Noise(to,cfg.distractionNoise,"Drop");
    }
}


