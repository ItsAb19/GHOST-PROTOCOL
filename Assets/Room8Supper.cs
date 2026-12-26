using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Events;
#if UNITY_EDITOR
using UnityEditor;
#endif

public class Room8Supper : MonoBehaviour
{
    static readonly string[] Food={"Apple","Bread","Egg","Cheese","Steak","Cake"};
    static readonly int[] Price={2,3,5,7,9,12};
    public Transform room, board, counter, head;
    public GameObject[] dishes=new GameObject[6];
    public UnityEvent onFed=new UnityEvent();
    public bool Solved {get;private set;}
    GluttonActor glutton;
    Camera eye;
    int order,mask,focus;
    bool inside,dead,reading,announced;
    float messageUntil,previousScale;
    string reason;
    Vector3 resting;

    static int Cost(int selection){
        int sum=0;
        for(int i=0;i<6;i++) if((selection&(1<<i))!=0) sum+=Price[i];
        return sum;
    }
    void NewOrder(){
        mask=0;
        int picks;
        do { picks=Random.Range(1,63);order=Cost(picks); } while(order<17 || order>26);
        foreach(var item in dishes)item.SetActive(true);
        announced=false;
    }
    void Start(){
        eye=GameObject.FindGameObjectWithTag("Player").GetComponentInChildren<Camera>();
        resting=head.localPosition;
        glutton=GluttonActor.Install(counter,head);
        NewOrder();
        if(WardProgress.Won(this)){Solved=true;if(glutton)glutton.Rest();}
    }
    void OnDisable(){if(dead){if(glutton)glutton.Retry();Time.timeScale=previousScale;dead=false;}}
    void Update(){
        var pad=Gamepad.current;
        if(dead){
            if(pad!=null && pad.buttonEast.wasPressedThisFrame){
                Time.timeScale=previousScale;dead=false;
                if(glutton)glutton.Retry();
                NewOrder();
            }
            return;
        }
        if(!eye || Time.timeScale<=0)return;
        var p=room.InverseTransformPoint(eye.transform.position);
        inside=p.x>-28.8f && p.x< -15 && p.z> -30.9f && p.z< -15.2f && p.y>0 && p.y<3.6f;
        if(glutton)glutton.Visit(inside);
        if(!inside){reading=false;return;}
        if(!glutton)head.localPosition=resting+Vector3.up*(.035f*Mathf.Sin(Time.time*2)+(Solved?-.28f:0));
        if(Solved)return;
        if(!announced){announced=true;messageUntil=Time.time+5;}
        focus=-1;
        float best=.78f;
        for(int i=0;i<8;i++){
            Vector3 target=i==7?counter.position+Vector3.up*.45f:i==6?board.position:dishes[i].transform.position;
            Vector3 delta=target-eye.transform.position;
            float dot=Vector3.Dot(delta.normalized,eye.transform.forward);
            if(delta.magnitude<(i==7?3.2f:2.65f) && dot>best){focus=i;best=dot;}
        }
        if(focus!=6) reading=false;
        if(pad==null)return;
        if(pad.buttonWest.wasPressedThisFrame){
            if(focus==6)reading=!reading;
            else if(focus>=0 && focus<6){
                mask^=1<<focus;
                dishes[focus].SetActive((mask&(1<<focus))==0);
            }
        }
        if(pad.buttonEast.wasPressedThisFrame)reading=false;
        if(focus==7 && pad.buttonSouth.wasPressedThisFrame){
            int total=Cost(mask);
            if(total==order){Solved=true;if(glutton)glutton.Feed(dishes,mask);WardProgress.Complete(this);onFed.Invoke();}
            else{
                reason=(total<order?"Too little.":"Too much.")+"   You served £"+total+". I asked for £"+order+".";
                previousScale=Time.timeScale;Time.timeScale=0;dead=true;
                if(glutton)glutton.Seize(eye);
            }
        }
    }
    void OnGUI(){
        if(dead && glutton && glutton.Attacking)return;
        if(!inside || (!dead && Time.timeScale==0))return;
        var old=GUI.matrix;
        GUI.matrix=Matrix4x4.Scale(new Vector3(Screen.width/1280f,Screen.height/720f,1));
        var style=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold};
        void Label(float y,string s,int size){
            style.fontSize=size;
            style.normal.textColor=new Color(1,.91f,.72f);
            GUI.Label(new Rect(0,y,1280,size*1.6f),s,style);
        }
        void Panel(float x,float y,float w,float h){
            var c=GUI.color;GUI.color=new Color(.045f,.025f,.027f,.94f);
            GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);GUI.color=c;
        }
        if(dead){
            Panel(0,0,1280,720);Label(240,"YOU DIED",56);Label(343,reason,25);Label(422,"B / Circle    •    Retry the meal",20);
        }else if(Solved){
            Panel(370,26,540,60);Label(37,"“Exactly right.”     /     Room 8 complete",22);
        }else if(reading){
            Panel(390,96,500,528);Label(125,"NIGHT MENU",34);
            for(int i=0;i<6;i++)Label(200+i*48,Food[i]+"     /     £"+Price[i],25);
            Label(514,"One of each. Serve exactly £"+order+".",20);Label(560,"B / Circle    •    Close",17);
        }else{
            string tray="";
            for(int i=0;i<6;i++)if((mask&(1<<i))!=0)tray+=(tray==""?"":"   /   ")+Food[i];
            Panel(230,22,820,88);
            Label(28,"“I want £"+order+" worth. No more. No less.”",24);
            Label(71,"TRAY     "+(mask==0?"Empty":tray),17);
            string prompt=focus==7?"A / Cross    •    Serve tray   (final)":focus==6?"X / Square    •    Read menu":
                focus>=0?"X / Square    •    "+(dishes[focus].activeSelf?"Take ":"Return ")+Food[focus]:
                Time.time<messageUntil?"Check the menu. A wrong total means death.":"";
            if(prompt!=""){Panel(304,603,672,56);Label(613,prompt,21);}
        }
        GUI.matrix=old;
    }
#if UNITY_EDITOR
    const string Root="Room 8 - Midnight Supper";
    [MenuItem("Tools/Build Room 8 Supper")]
    static void Build(){
        if(Application.isPlaying || UnityEngine.SceneManagement.SceneManager.GetActiveScene().name!="Show" || GameObject.Find(Root))return;
        var dining=GameObject.Find("DiningRoom").transform;
        var root=new GameObject(Root);
        Undo.RegisterCreatedObjectUndo(root,"Create supper puzzle");
        root.transform.SetPositionAndRotation(dining.TransformPoint(-21.75f,.032f,-23),dining.rotation);
        var game=root.AddComponent<Room8Supper>();game.room=dining;
        Transform At(Transform parent,string name,float x,float y,float z){
            var t=new GameObject(name).transform;t.SetParent(parent,false);t.localPosition=new Vector3(x,y,z);return t;
        }
        Transform Table(int index,string name){
            var table=dining.Find("TableWhiteKitchen"+(index==0?"":" ("+index+")"));
            var b=table.GetComponent<Renderer>().bounds;
            var t=At(root.transform,name,0,0,0);
            t.position=new Vector3(b.center.x,b.max.y+.004f,b.center.z);return t;
        }
        string folder="Assets/Room8Materials";
        if(!AssetDatabase.IsValidFolder(folder))AssetDatabase.CreateFolder("Assets","Room8Materials");
        Transform Shape(Transform parent,string hex,float x,float y,float z,float w,float h,float d,int kind=0,float tilt=0){
            var obj=GameObject.CreatePrimitive(kind==0?PrimitiveType.Sphere:kind==1?PrimitiveType.Cube:PrimitiveType.Cylinder);
            DestroyImmediate(obj.GetComponent<Collider>());
            var t=obj.transform;t.SetParent(parent,false);t.localPosition=new Vector3(x,y,z);
            t.localScale=new Vector3(w,kind==2?h*.5f:h,d);t.localRotation=Quaternion.Euler(0,0,tilt);
            string path=folder+"/Supper_"+hex+".mat";
            var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!mat){
                mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));
                ColorUtility.TryParseHtmlString("#"+hex,out Color color);mat.color=color;
                mat.EnableKeyword("_EMISSION");mat.SetColor("_EmissionColor",color.linear*(hex=="FF491B"?4f:.25f));
                AssetDatabase.CreateAsset(mat,path);
            }
            obj.GetComponent<Renderer>().sharedMaterial=mat;return t;
        }
        void Glow(Transform t,float y,Color c,float range,float power){
            var l=At(t,"Pool of light",0,y,.18f).gameObject.AddComponent<Light>();
            l.color=c;l.range=range;l.intensity=power;
        }
        const string bone="F6E5C3",black="150D11",red="8B1F25",gold="E9A544";
        int[] ids={0,9,3,8,1,11};
        for(int i=0;i<6;i++){
            var table=Table(ids[i],Food[i]+" station");
            Shape(table,bone,0,.022f,0,.52f,.04f,.52f,2);
            Shape(table,"384D50",0,.044f,0,.46f,.008f,.46f,2);
            Glow(table,.58f,new Color(1,.78f,.48f),1.65f,1.8f);
            var t=At(table,Food[i],0,.05f,0);game.dishes[i]=t.gameObject;
            switch(i){
                case 0:
                    for(int j=-1;j<=1;j+=2)Shape(t,"DD2820",j*.04f,.123f,0,.205f,.25f,.25f);
                    Shape(t,"533124",0,.258f,0,.022f,.11f,.022f,2,-15);
                    Shape(t,"699635",.07f,.28f,0,.14f,.045f,.065f,0,24);break;
                case 1:
                    Shape(t,"BC6023",0,.095f,0,.43f,.19f,.24f);
                    for(int j=-1;j<=1;j++)Shape(t,"F2B966",j*.095f,.178f,0,.038f,.028f,.13f);break;
                case 2:
                    Shape(t,bone,0,.024f,0,.39f,.05f,.32f);Shape(t,"FFAC18",0,.055f,0,.16f,.11f,.16f);break;
                case 3:
                    Shape(t,"FFC035",0,.083f,0,.3f,.16f,.22f,1);
                    for(int j=-1;j<=1;j++)Shape(t,"C27618",j*.085f,.163f,j==0?.054f:-.03f,.055f,.008f,.055f,2);break;
                case 4:
                    Shape(t,"EDB990",0,.048f,0,.42f,.098f,.28f);
                    Shape(t,red,0,.066f,0,.39f,.102f,.24f);
                    for(int j=-1;j<=1;j++)Shape(t,"50201C",j*.078f,.111f,0,.016f,.014f,.14f);break;
                case 5:
                    for(int j=0;j<4;j++)Shape(t,j%2==0?"562621":bone,0,.026f+j*.05f,0,.32f,.05f,.32f,2);
                    Shape(t,"DD2820",0,.225f,0,.08f,.08f,.08f);break;
            }
        }
        var btm=Table(7,"Menu stand");
        game.board=At(btm,"Night menu",0,.64f,0);
        Shape(btm,black,0,.64f,0,1.28f,1.28f,.07f,1);
        for(int side=-1;side<=1;side+=2){
            Shape(btm,gold,0,.64f+side*.61f,0,1.3f,.025f,.09f,1);
            Shape(btm,gold,side*.62f,.64f,0,.025f,1.24f,.09f,1);
            var face=At(game.board,"Menu face",0,0,.045f*side);
            face.localRotation=Quaternion.Euler(0,side==1?180:0,0);
            void Write(string s,float x,float y,float size,TextAnchor anchor){
                var t=At(face,s,x,y,0).gameObject.AddComponent<TextMesh>();
                t.anchor=anchor;t.fontSize=80;t.characterSize=size;t.text=s;
                t.color=new Color(1,.87f,.63f);
            }
            Write("NIGHT MENU",0,.445f,.018f,TextAnchor.MiddleCenter);
            for(int j=0;j<6;j++){
                Write(Food[j],-.445f,.246f-j*.133f,.014f,TextAnchor.MiddleLeft);
                Write("£"+Price[j],.445f,.246f-j*.133f,.014f,TextAnchor.MiddleRight);
            }
        }
        game.counter=Table(4,"Serve here");
        var c=game.counter;
        Shape(c,black,0,.026f,0,.8f,.05f,.55f,1);
        Shape(c,gold,0,.055f,0,.72f,.012f,.48f,1);
        Shape(c,red,0,.064f,0,.69f,.01f,.45f,1);
        Glow(c,1.12f,new Color(1,.25f,.1f),3.6f,5);
        const string skin="563039";
        Shape(c,skin,0,.22f,-1.18f,1.5f,2.1f,.96f);
        var h=game.head=At(c,"The diner",0,1.16f,-.88f);
        Shape(h,skin,0,0,0,1.23f,1.32f,1.03f);
        Shape(h,red,0,-.15f,.4f,1.05f,.82f,.34f);
        Shape(h,black,0,-.15f,.44f,.99f,.74f,.34f);
        for(int s=-1;s<=1;s+=2){
            Shape(h,black,s*.26f,.267f,.415f,.37f,.24f,.15f,0,s*23);
            Shape(h,"FF491B",s*.26f,.26f,.49f,.14f,.115f,.06f);
            Shape(h,black,s*.26f,.26f,.52f,.028f,.09f,.02f);
            Shape(c,skin,s*.71f,.44f,-.63f,.37f,.43f,1.35f,0,s*-20);
            for(int k=0;k<3;k++)Shape(c,skin,s*(.52f+.085f*k),.17f,-.14f,.09f,.38f,.16f,0,-s*12);
            for(int j=-4;j<=4;j++){
                float x=.098f*j;
                Shape(h,bone,x,-.15f+s*(.276f-x*x*.96f),.59f-x*x*.56f,.067f,.17f+.04f*(j%2),.075f,0,s*x*58);
            }
        }
        Selection.activeGameObject=root;
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(root.scene);
        Debug.Log("Room 8 ready: six dishes, menu and diner. Counter at "+c.position);
    }
#endif
}

