using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using System.Linq;
public static class MorgueSetup {
 const string Root="Morgue - Accident identification";
 const string Folder="Assets/MorgueCase/";
 [MenuItem("Tools/Build Morgue Identification")]
 static void Build(){
  var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
  if(Application.isPlaying||scene.name!="Show"||GameObject.Find(Root))return;
  var room=GameObject.Find("Asylum").transform.Find("Basement/Morgue");
  var anchor=room.Find("MorgueWheelBed").position;
  var order=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<Transform>(true)).First(t=>t.name.StartsWith("TheOrderly")&&Vector3.Distance(t.position,anchor)<6);
  var root=new GameObject(Root);Undo.RegisterCreatedObjectUndo(root,"Build morgue puzzle");
  root.transform.position=room.TransformPoint(28.03f,-3.839f,-3.58f);
  var r=root.AddComponent<MorgueIdentification>();r.orderly=order;r.bodies=new Transform[3];
  Transform Child(Transform par,string label,Vector3 pos){
   var t=new GameObject(label).transform;t.SetParent(par,false);t.localPosition=pos;return t;
  }
  Material Mat(string hex){
   string path=Folder+"M_"+hex+".mat";
   var m=AssetDatabase.LoadAssetAtPath<Material>(path);
   if(!m){
    m=new Material(Shader.Find("Standard"));ColorUtility.TryParseHtmlString("#"+hex,out Color col);m.color=col;
    m.SetFloat("_Glossiness",.18f);m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",col.linear*.16f);AssetDatabase.CreateAsset(m,path);
   }return m;
  }
  Transform Box(Transform parent,string name,Vector3 pos,Vector3 scale,string hex,bool round=false){
   var o=GameObject.CreatePrimitive(round?PrimitiveType.Sphere:PrimitiveType.Cube);o.name=name;
   Object.DestroyImmediate(o.GetComponent<Collider>());o.transform.SetParent(parent,false);
   o.transform.localPosition=pos;o.transform.localScale=scale;o.GetComponent<Renderer>().sharedMaterial=Mat(hex);return o.transform;
  }
  Light Lamp(Transform par,Vector3 pos,float power){
   var l=Child(par,"Task light",pos).gameObject.AddComponent<Light>();l.range=1.65f;l.color=new Color(.81f,.94f,1);l.intensity=power;l.renderMode=LightRenderMode.ForcePixel;return l;
  }
  var desk=room.Find("TableWhite").GetComponent<Renderer>().bounds;
  var report=Child(root.transform,"Incident 047",Vector3.zero);
  report.position=new Vector3(desk.center.x-.22f,desk.max.y+.019f,desk.center.z+.095f);
  report.rotation=Quaternion.Euler(0,167,0);
  r.report=report;
  Box(report,"Clipboard",Vector3.zero,new Vector3(.346f,.022f,.456f),"492D21");
  Box(report,"Accident report",new Vector3(0,.014f,0),new Vector3(.305f,.006f,.411f),"F8E6BD");
  Box(report,"Clip",new Vector3(0,.024f,.195f),new Vector3(.13f,.022f,.045f),"52595A");
  Box(report,"Incident stamp",new Vector3(-.053f,.019f,.134f),new Vector3(.139f,.002f,.033f),"8C231B");
  for(int i=0;i<10;i++)Box(report,"Statement",new Vector3(-.012f,.019f,.076f-i*.021f),new Vector3(i%3==2?.16f:.224f,.002f,.005f),"514632");
  Lamp(report,new Vector3(0,.58f,0),2.4f).color=new Color(1,.75f,.43f);
  var tray=room.Find("MorgueBox (1)/MorgueBox_Bed4");
  Undo.RecordObject(tray,"Pull out mortuary tray");
  tray.position=new Vector3(tray.position.x,tray.position.y,-.115f);
  PrefabUtility.RecordPrefabInstancePropertyModifications(tray);
  var tables=new[]{room.Find("MorgueWheelBed"),room.Find("MorgueTable"),tray};
  for(int i=0;i<3;i++){
   var bed=tables[i];var mf=bed.GetComponent<MeshFilter>();var bounds=bed.GetComponent<Renderer>().bounds;
   var sz=mf.sharedMesh.bounds.size;
   var axis=bed.TransformVector(Vector3.right*sz.x);var other=bed.TransformVector(Vector3.forward*sz.z);
   if(other.magnitude>axis.magnitude)axis=other;
   axis.y=0;if(i==2)axis=Vector3.forward*axis.magnitude;
   var body=Child(root.transform,"M-0"+(i+1),Vector3.zero);
   body.position=new Vector3(bounds.center.x,bounds.max.y+.008f,bounds.center.z);
   body.rotation=Quaternion.LookRotation(axis.normalized);
   body.localScale=new Vector3(1,1,Mathf.Clamp(axis.magnitude/2.04f,.81f,1));
   Debug.Log("Mortuary bed "+i+" "+bounds+" axis "+axis);
   var v=new System.Collections.Generic.List<Vector3>();var tri=new System.Collections.Generic.List<int>();
   float G(float a,float b,float w)=>Mathf.Exp(-Mathf.Pow((a-b)/w,2));
   for(int j=0;j<=92;j++){
    float z=j*.02f-.92f;
    float width=.128f+.135f*G(z,.39f,.27f)+.117f*G(z,.01f,.33f)+.052f*G(z,-.46f,.33f);
    width*=Mathf.Sqrt(Mathf.Clamp01((.925f-Mathf.Abs(z))/.105f));
    for(int k=0;k<=36;k++){
     float u=k/18f-1;float x=width*u;
     float h=.09f+.156f*G(z,.377f,.26f)+.107f*G(z,-.04f,.29f)+.072f*G(z,-.44f,.19f)+.136f*G(z,.758f,.123f)+.061f*G(z,.774f,.043f)*G(x,0,.038f)+.1f*G(z,-.836f,.066f);
     h-=.067f*G(x,0,.041f)*Mathf.Clamp01(-z*4);
     h+=.009f*Mathf.Sin(46*z+12*u+2*Mathf.Sin(4*u))+ .006f*Mathf.Sin(24*u+z*14);
     h*=Mathf.Sqrt(Mathf.Clamp01(1-u*u))*Mathf.Sqrt(Mathf.Clamp01((.923f-Mathf.Abs(z))/.084f));
     v.Add(new Vector3(x,h+.003f,z));
     if(j*k>0){int n=v.Count-1;tri.AddRange(new[]{n-38,n-1,n,n-38,n,n-37});}
    }
   }
   var cloth=Child(body,"Shroud",Vector3.zero).gameObject;
   var path=Folder+"Shroud.asset";var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
   if(!mesh){mesh=new Mesh();mesh.SetVertices(v);mesh.SetTriangles(tri,0);mesh.RecalculateNormals();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,path);}
   cloth.AddComponent<MeshFilter>().sharedMesh=mesh;cloth.AddComponent<MeshRenderer>().sharedMaterial=Mat(i==1?"B4B4A1":"CAC8B8");
   r.bodies[i]=Child(body,"Examine",new Vector3(0,.195f,0));
   var tag=Child(body,"Transfer tag",new Vector3(.014f,.265f,.34f));
   Box(tag,"Tag",Vector3.zero,new Vector3(.183f,.011f,.128f),i==2?"1959C3":"BE231D");
   for(int j=0;j<(i==2?2:1);j++)Box(tag,"Stripe",new Vector3(-.06f+j*.025f,.007f,0),new Vector3(.014f,.004f,.12f),"FAF3D4");
   var ankle=Child(body,"Ankle dressing",new Vector3(i==0?-.078f:.078f,.084f,-.66f));
   for(int j=0;j<4;j++)Box(ankle,"Gauze",new Vector3(0,0,j*.031f),new Vector3(.139f,.144f,.066f),"E1DAC4",true);
   var pouch=Child(body,"Property",new Vector3(0,.213f,-.035f));
   Box(pouch,"Evidence envelope",Vector3.zero,new Vector3(.184f,.009f,.174f),"AB9470");
   if(i==1){
    Box(pouch,"Watch",new Vector3(0,.016f,0),new Vector3(.102f,.021f,.102f),"80552A",true);
    Box(pouch,"Dial",new Vector3(0,.025f,0),new Vector3(.085f,.007f,.085f),"F9E9BD",true);
    Box(pouch,"Hand",new Vector3(.011f,.031f,.009f),new Vector3(.006f,.004f,.038f),"201C18").localRotation=Quaternion.Euler(0,45,0);
   }else{
    Box(pouch,"Bow",new Vector3(0,.012f,.039f),new Vector3(.06f,.012f,.056f),"D59432",true);
    Box(pouch,"Key",new Vector3(0,.013f,-.019f),new Vector3(.013f,.012f,.094f),"D59432");
    Box(pouch,"Bit",new Vector3(.012f,.013f,-.056f),new Vector3(.029f,.012f,.018f),"D59432");
   }
   Lamp(body,new Vector3(0,.79f,0),.76f);
  }
  r.warningLight=Lamp(root.transform,Vector3.zero,1);r.warningLight.color=new Color(1,.16f,.08f);r.warningLight.enabled=false;
  EditorSceneManager.MarkSceneDirty(scene);Selection.activeGameObject=root;Debug.Log("Morgue identification ready at "+report.position);
 }
 const string Key="MorgueTestRequested";
 [MenuItem("Tools/Test Morgue Identification")]
 static void Run(){
  if(EditorApplication.isPlayingOrWillChangePlaymode||!GameObject.Find(Root))return;
  SessionState.SetBool(Key,true);EditorApplication.isPlaying=true;
 }
 [InitializeOnLoadMethod] static void Hook(){
  EditorApplication.playModeStateChanged+=s=>{
   if(s!=PlayModeStateChange.EnteredPlayMode||!SessionState.GetBool(Key,false))return;
   SessionState.SetBool(Key,false);step=0;frame=Time.frameCount+9;
   EditorWindow.GetWindow(System.Type.GetType("UnityEditor.GameView,UnityEditor")).Focus();
   InputSystem.onAfterUpdate+=Test;
  };
 }
 static Gamepad pad;static int step,frame;static float deadline;
 static void Test(){
  if(!EditorApplication.isPlaying){InputSystem.onAfterUpdate-=Test;return;}
  if(InputState.currentUpdateType!=InputUpdateType.Dynamic||Time.frameCount<frame)return;
  frame=Time.frameCount+3;
  try{
   var r=Object.FindFirstObjectByType<MorgueIdentification>();
   var player=GameObject.FindWithTag("Player");
   var cam=player.GetComponentInChildren<Camera>().transform;
   void Aim(Transform p){
    cam.position=Vector3.MoveTowards(p.position,r.transform.position,1.1f)+Vector3.up*.98f;
    cam.LookAt(p);
   }
   void Check(bool ok){if(!ok)throw new System.Exception("Morgue test failed "+step+" "+r.Page+" focus "+r.Focus);}
   void Press(GamepadButton button){pad.MakeCurrent();InputState.Change(pad,new GamepadState().WithButton(button));}
   if(step==0){
    player.GetComponent<PlayerMovement>().enabled=false;player.GetComponent<CharacterController>().enabled=false;
    pad=InputSystem.AddDevice<Gamepad>();pad.MakeCurrent();Aim(r.bodies[0]);
   }else if(step%2==0)InputState.Change(pad,new GamepadState());
   else switch(step){
    case 1:Press(GamepadButton.West);break;
    case 3:Press(GamepadButton.South);break;
    case 5:Check(!r.ReadReport&&r.Page==MorgueIdentification.State.Examine);Press(GamepadButton.East);break;
    case 7:Aim(r.report);Press(GamepadButton.West);break;
    case 9:Check(r.ReadReport);Press(GamepadButton.East);break;
    case 11:Aim(r.bodies[(r.Target+1)%3]);Press(GamepadButton.West);break;
    case 13:Press(GamepadButton.North);break;
    case 15:Press(GamepadButton.South);break;
    case 17:Check(r.Page==MorgueIdentification.State.Confirm);Press(GamepadButton.East);break;
    case 19:Check(r.Page==MorgueIdentification.State.Examine);Press(GamepadButton.South);break;
    case 21:Press(GamepadButton.South);deadline=Time.unscaledTime+3;break;
    case 23:if(r.Page==MorgueIdentification.State.Attack&&Time.unscaledTime<deadline)return;Check(r.Page==MorgueIdentification.State.Dead);Press(GamepadButton.East);break;
    case 25:Check(!r.ReadReport&&Time.timeScale>0);Aim(r.report);Press(GamepadButton.West);break;
    case 27:Press(GamepadButton.East);break;
    case 29:Aim(r.bodies[r.Target]);Press(GamepadButton.West);break;
    case 31:Press(GamepadButton.South);break;
    case 33:Press(GamepadButton.South);break;
    case 35:Check(r.Solved);Press(GamepadButton.East);break;
    case 37:Check(Time.timeScale>0);Debug.Log("Morgue PASS: note required, comparison, cancel, attack, retry and identification");Stop();return;
   }step++;
  }catch(System.Exception e){Debug.LogException(e);Stop();}
 }
 static void Stop(){InputSystem.onAfterUpdate-=Test;if(pad!=null&&pad.added)InputSystem.RemoveDevice(pad);EditorApplication.isPlaying=false;}
}
