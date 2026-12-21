#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using System.Linq;

public static class Room8Checks
{
    [MenuItem("Tools/Finish Room 8 lighting")]
    static void Finish(){
        var r=GameObject.Find("Room 8 - Midnight Supper").GetComponent<Room8Supper>();
        foreach(var m in r.GetComponentsInChildren<MeshRenderer>().Where(x=>!x.GetComponent<TextMesh>() && !x.GetComponent<TMPro.TMP_Text>()).Select(x=>x.sharedMaterial).Distinct()){
            ColorUtility.TryParseHtmlString("#"+m.name.Substring(7),out var color);
            m.shader=Shader.Find("Standard");m.color=color;
            m.SetFloat("_Glossiness",.28f);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor",color.linear*(m.name.EndsWith("FF491B")?4f:.29f));
            EditorUtility.SetDirty(m);
        }
        foreach(var t in r.board.GetComponentsInChildren<TextMesh>(true)){
            t.gameObject.SetActive(false);
            if(t.transform.parent.Find("Print "+t.text)) continue;
            var print=new GameObject("Print "+t.text,typeof(RectTransform));
            print.transform.SetParent(t.transform.parent,false);
            var txt=print.AddComponent<TMPro.TextMeshPro>();
            txt.font=AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            txt.rectTransform.sizeDelta=new Vector2(1.1f,.17f);
            txt.rectTransform.localPosition=new Vector3(0,t.transform.localPosition.y,-.012f);
            txt.alignment=t.anchor==TextAnchor.MiddleCenter?TMPro.TextAlignmentOptions.Center:t.anchor==TextAnchor.MiddleLeft?TMPro.TextAlignmentOptions.MidlineLeft:TMPro.TextAlignmentOptions.MidlineRight;
            txt.fontSize=t.anchor==TextAnchor.MiddleCenter?1.55f:1.23f;
            txt.color=t.anchor==TextAnchor.MiddleLeft?new Color(1,.91f,.76f):new Color(1,.65f,.28f);
            txt.text=t.text;txt.fontStyle=TMPro.FontStyles.Bold;
        }
        foreach(var light in r.GetComponentsInChildren<Light>())light.renderMode=LightRenderMode.ForcePixel;
        AssetDatabase.SaveAssets();
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(r.gameObject.scene);
        Debug.Log("Room 8 printed menu");
    }

    const string key="Room8TestPending";
    [MenuItem("Tools/Test Room 8 in Play Mode")]
    static void Run(){
        if(EditorApplication.isPlayingOrWillChangePlaymode || !GameObject.Find("Room 8 - Midnight Supper"))return;
        SessionState.SetBool(key,true);EditorApplication.isPlaying=true;
    }
    [InitializeOnLoadMethod]
    static void Hook(){
        EditorApplication.playModeStateChanged+=state=>{
            if(state==PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(key,false)){
                SessionState.SetBool(key,false);step=0;frame=Time.frameCount+8;EditorWindow.GetWindow(System.Type.GetType("UnityEditor.GameView,UnityEditor")).Focus();
                InputSystem.onAfterUpdate+=Test;
            }
        };
    }
    static int step,frame,solution;
    static Gamepad pad;
    static void Test(){
        if(!EditorApplication.isPlaying){InputSystem.onAfterUpdate-=Test;return;}
        if(InputState.currentUpdateType!=InputUpdateType.Dynamic || Time.frameCount<frame)return;
        frame=Time.frameCount+3;
        try{
            var r=GameObject.Find("Room 8 - Midnight Supper").GetComponent<Room8Supper>();
            var player=GameObject.FindWithTag("Player");
            var cam=player.GetComponentInChildren<Camera>().transform;
            object Field(string name)=>typeof(Room8Supper).GetField(name,System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).GetValue(r);
            void Check(bool ok,string name){if(!ok)throw new System.Exception("Room8 failed "+name+" at "+step+" focus "+Field("focus"));}
            void Aim(Vector3 p){
                cam.position=p+new Vector3(1.45f,.72f,.85f);cam.LookAt(p);
            }
            void Press(GamepadButton b){
                pad.MakeCurrent();
                InputState.Change(pad,new GamepadState().WithButton(b));
                Debug.Log("Room8 test "+step+" "+b+" current "+(Gamepad.current==pad)+" pressed "+pad.buttonWest.wasPressedThisFrame+" inside "+Field("inside"));
            }
            if(step==0){
                player.GetComponent<PlayerMovement>().enabled=false;
                player.GetComponent<CharacterController>().enabled=false;
                pad=InputSystem.AddDevice<Gamepad>();pad.MakeCurrent();Aim(r.board.position);
            }else if(step%2==0)InputState.Change(pad,new GamepadState());
            else if(step==1)Press(GamepadButton.West);
            else if(step==3){Check((bool)Field("reading"),"menu");Aim(r.counter.position+Vector3.up*.45f);Press(GamepadButton.South);}
            else if(step==5){Check((bool)Field("dead"),"under");Press(GamepadButton.East);}
            else if(step>=7 && step<=17){Aim(r.dishes[(step-7)/2].transform.position);Press(GamepadButton.West);}
            else if(step==19){Check((int)Field("mask")==63,"all six pickups");Aim(r.counter.position+Vector3.up*.45f);Press(GamepadButton.South);}
            else if(step==21){Check((bool)Field("dead"),"over");Press(GamepadButton.East);}
            else if(step==23){
                int[] prices={2,3,5,7,9,12};
                solution=Enumerable.Range(1,63).First(m=>prices.Where((v,i)=>(m&(1<<i))!=0).Sum()==(int)Field("order"));
                Aim(r.dishes[0].transform.position);Press(GamepadButton.West);
            }else if(step==25){Check((int)Field("mask")==1,"take");Press(GamepadButton.West);}
            else if(step>=27 && step<=37){
                if(step==27)Check((int)Field("mask")==0,"return");
                int i=(step-27)/2;if((solution&(1<<i))!=0){Aim(r.dishes[i].transform.position);Press(GamepadButton.West);}
            }else if(step==39){Aim(r.counter.position+Vector3.up*.45f);Press(GamepadButton.South);}
            else if(step==41){Check(r.Solved,"exact");Debug.Log("Room8 PASS: menu, under, retry, six pickups, over, return, exact");Stop();}
            step++;
        }catch(System.Exception e){Debug.LogException(e);Stop();}
    }
    static void Stop(){
        InputSystem.onAfterUpdate-=Test;
        if(pad!=null && pad.added)InputSystem.RemoveDevice(pad);
        EditorApplication.isPlaying=false;
    }
}
#endif
