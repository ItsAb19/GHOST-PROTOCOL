using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
public static class MortuaryFinish {
 [MenuItem("Tools/Light Morgue Evidence")]
 static void Finish(){
  var r=Object.FindFirstObjectByType<MorgueIdentification>();
  var shader=Shader.Find("GhostProtocol/MortuaryEvidence");
  if(!r||!shader||ShaderUtil.ShaderHasError(shader)||Application.isPlaying)return;
  foreach(var t in r.bodies){
   var b=t.parent;
   foreach(var mr in b.GetComponentsInChildren<MeshRenderer>()){
    var m=mr.sharedMaterial;
    if(m==null||!AssetDatabase.GetAssetPath(m).StartsWith("Assets/MorgueCase/"))continue;
    var c=m.color;m.shader=shader;m.color=c;m.SetFloat("_Fill",mr.name=="Shroud"?.34f:.87f);EditorUtility.SetDirty(m);
   }
   void Lift(string id,float y,float angle){
    var obj=b.Find(id);Undo.RecordObject(obj,"Align evidence");var p=obj.localPosition;p.y=y;obj.localPosition=p;obj.localRotation=Quaternion.Euler(angle,0,0);
   }
   Lift("Property",.229f,-2);Lift("Transfer tag",.269f,0);Lift("Ankle dressing",.091f,-7);
  }
  AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(r.gameObject.scene);
  SceneView.lastActiveSceneView.LookAtDirect(r.transform.position+new Vector3(0,1,.45f),Quaternion.Euler(22,48,0),3.35f);
  Debug.Log("Morgue evidence aligned.");
 }
}
