#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEditor;
using System.Collections;
using System.Linq;
using System.Reflection;
public sealed class KeyChecks:MonoBehaviour {
    const string key="GP.KeyTest";
    [MenuItem("Tools/Test Key Rooms")]
    static void Run(){
        if(EditorApplication.isPlayingOrWillChangePlaymode||!Object.FindFirstObjectByType<WardProgress>())return;
        SessionState.SetBool(key,true);EditorApplication.isPlaying=true;
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot(){
        if(!SessionState.GetBool(key,false))return;
        SessionState.SetBool(key,false);
        var go=new GameObject("Ward checks");DontDestroyOnLoad(go);go.AddComponent<KeyChecks>();
    }
    Gamepad pad;
    IEnumerator Press(GamepadButton b){
        pad.MakeCurrent();
        bool sent=false; void Send(){if(InputState.currentUpdateType!=InputUpdateType.Dynamic||sent)return;pad.MakeCurrent();InputState.Change(pad,new GamepadState().WithButton(b));sent=true;} InputSystem.onAfterUpdate+=Send; while(!sent)yield return null;InputSystem.onAfterUpdate-=Send;
        bool released=false; void Release(){if(InputState.currentUpdateType!=InputUpdateType.Dynamic||released)return;InputState.Change(pad,new GamepadState());released=true;} InputSystem.onAfterUpdate+=Release;while(!released)yield return null;InputSystem.onAfterUpdate-=Release;yield return null;
    }
    const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Public;
    void Set(object o,string name,object value)=>o.GetType().GetField(name,flags).SetValue(o,value);
    object Get(object o,string name)=>o.GetType().GetField(name,flags).GetValue(o);
    void Call(object o,string name,params object[] args)=>o.GetType().GetMethod(name,flags).Invoke(o,args);
    int failures;
    void Check(bool ok,string s){if(!ok){failures++;Debug.LogError("WARD FAIL "+s);}}
    void OnDestroy(){if(pad!=null&&pad.added)InputSystem.RemoveDevice(pad);}
    IEnumerator Start(){
        var test=Test();
        while(true){
            bool more;
            try{more=test.MoveNext();}
            catch(System.Exception e){Debug.LogException(e);break;}
            if(!more)break;
            yield return test.Current;
        }
        Time.timeScale=1;EditorApplication.isPlaying=false;
    }
    IEnumerator Test(){
        yield return null;
        pad=InputSystem.AddDevice<Gamepad>();pad.MakeCurrent();
        
        var m=FindFirstObjectByType<WardProgress>();var h=m.GetComponent<SeveredHunt>();
        var player=m.player;var movement=player.GetComponent<PlayerMovement>();movement.enabled=false;
        var eye=player.GetComponentInChildren<Camera>().transform;
        void Move(Vector3 p){
            player.enabled=false;player.transform.position=p;player.enabled=true;Physics.SyncTransforms();
        }
        Check(h.Count==0&&h.Total==6,"fresh key count");
        foreach(var d in h.broken){
            Move(d.frame.position+d.frame.forward*1.25f);eye.LookAt(d.frame);
            yield return null;yield return Press(GamepadButton.West);
            Check(d.source.isPlaying&&d.frame.GetComponent<BoxCollider>().enabled,"broken "+d.frame.name);
            for(int i=0;i<22;i++)player.Move(-d.frame.forward*.1f);
            Check(d.frame.InverseTransformPoint(player.transform.position).z>.25f,"broken collision "+d.frame.name);
        }
        int run=0;
        foreach(var trial in h.trials){
            var room=m.rooms.First(x=>x.puzzle==trial);
            var g=room.exits[0];var t=g.threshold;
            Debug.Log("KEY beginning "+trial.name);
            h.seconds=run==0?20:2.6f;
            Move(t.position-t.forward*1.44f);eye.LookAt(t);
            yield return null;yield return Press(GamepadButton.West);yield return new WaitForSeconds(.7f);
            Check(g.opening>.97f&&h.active==null,trial.name+" open");
            for(int i=0;i<29;i++)player.Move(t.forward*.1f);
            Debug.Log("KEY crossing "+trial.name+" "+t.InverseTransformPoint(player.transform.position));
            Check(t.InverseTransformPoint(player.transform.position).z>.65f,trial.name+" traversal");
            Move(t.position+t.forward*.24f);yield return null;
            Check(!room.locked,trial.name+" partial");
            Move(t.position+t.forward*.91f);yield return null;yield return null;
            Check(room.locked&&h.active==trial,trial.name+" enter");
            if(h.active!=trial)break;
            if(run==0){
                var head=(Transform)Get(h,"head");eye.LookAt(head.position);yield return new WaitForEndOfFrame();
                var shot=ScreenCapture.CaptureScreenshotAsTexture();
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(Application.temporaryCachePath,"SeveredLive.png"),shot.EncodeToPNG());Destroy(shot);
            }
            float stop=Time.realtimeSinceStartup+45;bool captured=false;
            while(h.state!=SeveredHunt.Phase.Dead&&Time.realtimeSinceStartup<stop){
                if(run==0&&h.remaining<3.7f&&!captured){
                    captured=true;
                    var head=(Transform)Get(h,"head");
                    player.transform.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(head.position-eye.position,Vector3.up));
                    movement.enabled=true;
                    yield return new WaitForEndOfFrame();
                    var shot2=ScreenCapture.CaptureScreenshotAsTexture();
                    System.IO.File.WriteAllBytes(System.IO.Path.Combine(Application.temporaryCachePath,"SeveredNear.png"),shot2.EncodeToPNG());Destroy(shot2);
                    movement.enabled=false;
                    Debug.Log("KEY full duration check "+h.remaining+" clip "+((AudioSource)Get(h,"voice")).clip.name);
                }
                if(h.remaining>0)Check(h.state==SeveredHunt.Phase.Search,"early kill");
                yield return null;
            }
            Check(h.state==SeveredHunt.Phase.Dead&&g.seal.enabled&&h.Count==run,trial.name+" timeout");
            h.seconds=20;yield return Press(GamepadButton.East);
            Check(h.remaining>17&&h.Count==run&&h.active==trial&&Time.timeScale==1,trial.name+" retry");
            var piece=trial.fragments[0];var point=piece.position;bool reached=false;
            // Flood-fill standing positions from inside the door, never crossing a wall.
            var start=t.position+t.forward*.94f;start.y=point.y+1.04f;
            var queue=new System.Collections.Generic.Queue<Vector2Int>();
            var seen=new System.Collections.Generic.HashSet<Vector2Int>();
            queue.Enqueue(Vector2Int.zero);seen.Add(Vector2Int.zero);
            while(queue.Count>0&&seen.Count<2400){
                var cell=queue.Dequeue();var p=start+new Vector3(cell.x,0,cell.y)*.26f;
                if(Physics.OverlapCapsule(p-Vector3.up*.47f,p+Vector3.up*.47f,.46f,~0,QueryTriggerInteraction.Ignore).Any(c=>c!=player&&!c.transform.IsChildOf(player.transform)))continue;
                if(Vector3.Distance(p,point)<1.65f){
                    Move(p);eye.LookAt(point);
                    if(h.CanReach(piece)){reached=true;break;}
                }
                foreach(var step in new[]{Vector2Int.up,Vector2Int.right,Vector2Int.down,Vector2Int.left})if(seen.Add(cell+step))queue.Enqueue(cell+step);
            }
            Check(reached,trial.name+" accessible route "+seen.Count);
            if(!reached){Move(point+Vector3.up*1.04f);eye.LookAt(point);}
            yield return null;yield return Press(GamepadButton.West);
            // The victory animation releases the door and records the key on Explode.
            float deadline=Time.realtimeSinceStartup+h.explosionDelay+2f;
            while(h.state==SeveredHunt.Phase.Victory && Time.realtimeSinceStartup<deadline)
                yield return null;
            Check(h.state==SeveredHunt.Phase.Idle,trial.name+" victory finished");
            Check(h.Count==++run&&room.cleared&&!room.locked&&!g.seal.enabled&&g.stains!=null,trial.name+" win");
            Move(t.position-t.forward);yield return null;Move(t.position+t.forward);yield return null;
            Check(!room.locked&&h.active==null,trial.name+" revisit");
            Debug.Log("KEY done "+trial.name+" "+h.Count+" failures "+failures);
        }
        Check(h.Count==h.Total&&h.assembled.gameObject.activeSelf,"full key");
        WardProgress.RetryScene();
        UnityEngine.SceneManagement.SceneManager.LoadScene(m.gameObject.scene.path);
        yield return null;yield return null;yield return null;
        h=FindFirstObjectByType<SeveredHunt>();
        Check(h.Count==6&&h.trials.All(t=>!t.fragments[0].gameObject.activeSelf),"saved key after reload");
        Debug.Log("KEY finished "+failures);
    }
}
#endif

