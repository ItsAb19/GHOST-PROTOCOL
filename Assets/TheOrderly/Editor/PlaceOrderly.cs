using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEditor.SceneManagement;
public static class PlaceOrderly {
 const string Folder="Assets/TheOrderly/";
 static Mesh Read(BinaryReader r,string id){
  var path=Folder+id+".asset";
  int n=r.ReadInt32(),t=r.ReadInt32();
  var v=new Vector3[n];var normal=new Vector3[n];var col=new Color32[n];var indices=new int[t];
  Vector3 Next()=>new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
  for(int i=0;i<n;i++)v[i]=Next();
  for(int i=0;i<n;i++)normal[i]=Next();
  for(int i=0;i<n;i++)col[i]=new Color32(r.ReadByte(),r.ReadByte(),r.ReadByte(),r.ReadByte());
  for(int i=0;i<t;i++)indices[i]=r.ReadInt32();
  var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
  if(!mesh){
   mesh=new Mesh{name=id,vertices=v,normals=normal,colors32=col,triangles=indices};
   mesh.RecalculateBounds();mesh.Optimize();AssetDatabase.CreateAsset(mesh,path);
  }
  return mesh;
 }
 [MenuItem("Tools/Add The Orderly to Room 8")]
 static void Place(){
  var s=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
  if(Application.isPlaying||s.name!="Show")return;
  var game=Object.FindFirstObjectByType<Room8Supper>();
  if(!game||!game.counter||!game.head||game.head.name!="The diner"){Debug.LogWarning("Expected original Room 8 diner.");return;}
  var table=game.counter;
  var shader=AssetDatabase.LoadAssetAtPath<Shader>(Folder+"Orderly.shader");
  if(!shader||ShaderUtil.ShaderHasError(shader)){Debug.LogError("Check Orderly shader");return;}
  var mat=AssetDatabase.LoadAssetAtPath<Material>(Folder+"Orderly.mat");
  if(!mat){mat=new Material(shader);AssetDatabase.CreateAsset(mat,Folder+"Orderly.mat");}
  var path=Folder+"TheOrderly.prefab";
  var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);
  if(!prefab){
   var root=new GameObject("TheOrderly");
   try{
    using(var r=new BinaryReader(File.OpenRead(Folder+"Editor/OrderlyData.bytes"))){
     Transform Add(string label,Transform parent){
      var part=new GameObject(label);part.transform.SetParent(parent,false);
      part.AddComponent<MeshFilter>().sharedMesh=Read(r,label);
      part.AddComponent<MeshRenderer>().sharedMaterial=mat;
      return part.transform;
     }
     Add("Uniform",root.transform);
     var neck=new GameObject("Neck").transform;neck.SetParent(root.transform,false);
     neck.localScale=Vector3.one*.23f;
     var h=Add("Bandaged Head",neck);h.localScale=Vector3.one/.23f;
    }
    prefab=PrefabUtility.SaveAsPrefabAsset(root,path);
   }finally{Object.DestroyImmediate(root);}
  }
  if(!prefab)return;
  int group=Undo.GetCurrentGroup();Undo.SetCurrentGroupName("Replace Room 8 diner");
  var character=(GameObject)PrefabUtility.InstantiatePrefab(prefab,table);
  Undo.RegisterCreatedObjectUndo(character,"Add The Orderly");
  character.transform.localPosition=new Vector3(0,-.83194f,-1.28f);
  character.transform.localRotation=Quaternion.identity;
  var original=game.head;
  Undo.RecordObject(game,"Connect breathing");
  game.head=character.transform.Find("Neck/Bandaged Head");
  foreach(Transform child in table){
   if(child==original || (child.name=="Sphere" && child.GetComponent<MeshRenderer>())){
    Undo.RecordObject(child.gameObject,"Hide placeholder");child.gameObject.SetActive(false);
   }
  }
  var light=table.GetComponentInChildren<Light>();
  if(light){
   Undo.RecordObject(light,"Adjust serving light");
   light.color=new Color(1,.29f,.18f);light.intensity=2.3f;
  }
  var key=new GameObject("Cold overhead");Undo.RegisterCreatedObjectUndo(key,"Add overhead light");
  key.transform.SetParent(table,false);key.transform.localPosition=new Vector3(-.57f,2.01f,-.53f);
  var l=key.AddComponent<Light>();l.range=2.55f;l.intensity=2.7f;l.color=new Color(.66f,.88f,1);l.renderMode=LightRenderMode.ForcePixel;
  Undo.CollapseUndoOperations(group);EditorSceneManager.MarkSceneDirty(s);
  Selection.activeGameObject=character;
  var sv=SceneView.lastActiveSceneView;
  if(sv!=null)sv.LookAtDirect(table.TransformPoint(0,1.25f,-1.16f),Quaternion.Euler(5,180,0),1.06f);
  Debug.Log("Orderly linked to Room 8: "+game.head.position);
 }
}

