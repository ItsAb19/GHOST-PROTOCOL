#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEditor;
using System.Collections;
using System.Linq;
using System.Reflection;
public sealed partial class WardChecks:MonoBehaviour {
    const string key="GP.WardTest";
    [MenuItem("Tools/Test Ward Progress")]
    static void Run()=>StartCheck(false);
    [MenuItem("Tools/Test Ward Escape")]
    static void RunEscape()=>StartCheck(true);
    [MenuItem("Tools/Test TV Door")]
    static void RunOffice()=>StartCheck(false,true);
    [MenuItem("Tools/Test Visiting Room")]
    static void RunVisit()=>StartCheck(false,false,true);
    static void StartCheck(bool escape,bool office=false,bool visit=false){
        if(EditorApplication.isPlayingOrWillChangePlaymode||!Object.FindFirstObjectByType<WardProgress>())return;
        SessionState.SetBool(key+".visit",visit);
        SessionState.SetBool(key+".office",office);
        SessionState.SetBool(key+".escape",escape);SessionState.SetBool(key,true);EditorApplication.isPlaying=true;
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot(){
        if(!SessionState.GetBool(key,false))return;
        SessionState.SetBool(key,false);
        var go=new GameObject("Ward checks");DontDestroyOnLoad(go);go.AddComponent<WardChecks>();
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
    void OnDestroy(){InputSystem.onAfterUpdate-=Drive;if(pad!=null&&pad.added)InputSystem.RemoveDevice(pad);}
    IEnumerator Start(){
        var test=SessionState.GetBool(key+".visit",false)?TestVisit():
            SessionState.GetBool(key+".office",false)?TestOffice():
            SessionState.GetBool(key+".escape",false)?TestEscape():Test();
        while(true){
            bool more;
            try{more=test.MoveNext();}
            catch(System.Exception e){Debug.LogException(e);break;}
            if(!more)break;
            yield return test.Current;
        }
        Time.timeScale=1;EditorApplication.isPlaying=false;
    }
    IEnumerator TestOffice(){
        yield return null;
        var tv=FindFirstObjectByType<TVAnomaly>();
        var player=FindFirstObjectByType<WardProgress>().player;
        var radius=player.radius;
        var centre=tv.entry.position+Vector3.down*.88f+Vector3.left*.53f;
        var forward=Vector3.back;
        pad=InputSystem.AddDevice<Gamepad>();
        void Place(float dx){
            player.enabled=false;
            player.transform.SetPositionAndRotation(centre-forward*1.4f+Vector3.right*dx,Quaternion.LookRotation(forward));
            player.enabled=true;
            Physics.SyncTransforms();
        }
        float Depth()=>Vector3.Dot(player.bounds.center-centre,forward);
        Place(0);
        yield return new WaitForSeconds(.25f);
        for(int i=0;i<26;i++)player.Move(forward*.08f);
        Check(Depth()<-.2f && player.radius==radius,"office closed door");
        Place(0);
        yield return null;
        yield return Press(GamepadButton.West);
        yield return new WaitForSeconds(1);
        Check((bool)Get(tv,"entryOpen"),"office opened");
        InputSystem.onAfterUpdate+=Drive;
        foreach(float dx in new[]{0f,-.16f,.16f}){
            Place(dx);
            yield return new WaitForSeconds(.15f);
            controls=new GamepadState{leftStick=Vector2.up};
            float end=Time.realtimeSinceStartup+1.5f;
            while(Depth()<1.95f && Time.realtimeSinceStartup<end)yield return null;
            controls=default;
            yield return null;
            Debug.Log($"OFFICE x={dx} inside {player.bounds.center:F3} radius={player.radius}");
            Check(Depth()>1.8f && player.radius==radius,"office in "+dx);
            controls=new GamepadState{leftStick=Vector2.down};
            end=Time.realtimeSinceStartup+1.5f;
            while(Depth()>-1.3f && Time.realtimeSinceStartup<end)yield return null;
            controls=default;
            yield return null;
            Debug.Log($"OFFICE x={dx} outside {player.bounds.center:F3} radius={player.radius}");
            Check(Depth()<-1.1f && player.radius==radius,"office out "+dx);
        }
        InputSystem.onAfterUpdate-=Drive;
        Debug.Log("OFFICE finished failures="+failures);
    }
    GamepadState controls;
    void Drive(){
        if(InputState.currentUpdateType!=InputUpdateType.Dynamic)return;
        pad.MakeCurrent();
        InputState.Change(pad,controls);
    }

    // Start at the entrance, then use the normal player controller and colliders.
    IEnumerator TestEscape(){
        yield return null;
        var ward=FindFirstObjectByType<WardProgress>();
        var escape=(WardEscape)Get(ward,"escape");
        var ring=(WardKeyRing)Get(ward,"keyRing");
        var door=(Transform)Get(escape,"entrance");
        var player=ward.player;
        var movement=player.GetComponent<PlayerMovement>();
        var camera=player.GetComponentInChildren<Camera>();
        float fov=camera.fieldOfView, near=camera.nearClipPlane;
        float Z()=>door.InverseTransformPoint(player.bounds.center).z;
        string Stage()=>Get(escape,"stage").ToString();
        if((bool)Get(escape,"opening")){
            Debug.LogError("Disable Start With Escape Doors Open before testing locks.");
            yield break;
        }
        float height=player.transform.position.y-player.bounds.min.y;
        player.enabled=false;
        player.transform.SetPositionAndRotation(door.TransformPoint(0,height+.04f,-1.45f),door.rotation);
        player.enabled=true;
        pad=InputSystem.AddDevice<Gamepad>();
        yield return Press(GamepadButton.Select);
        Check(ring.IsOpen,"View opens collection");
        yield return Press(GamepadButton.Select);
        Check(!ring.IsOpen,"View closes collection");
        yield return Press(GamepadButton.West);
        Check((int)Get(escape,"slot")==-1 && (bool)Get(escape,"near"),"locked entrance");
        ring.GiveAllForTesting();
        yield return Press(GamepadButton.West);
        Check(!movement.enabled,"inspect lock");
        yield return Press(GamepadButton.East);
        Check(movement.enabled && (int)Get(escape,"slot")==-1,"cancel lock");
        yield return Press(GamepadButton.West);
        InputSystem.onAfterUpdate+=Drive;
        float limit=Time.realtimeSinceStartup+65;
        while((int)Get(escape,"slot")>=0 && Time.realtimeSinceStartup<limit){
            controls=new GamepadState{
                leftStick=-((Vector2)Get(escape,"offset")).normalized,
                rightTrigger=1, rightStick=Vector2.right
            };
            yield return null;
        }
        controls=default;
        InputSystem.onAfterUpdate-=Drive;
        yield return null;
        Check((int)Get(escape,"remaining")==0 && movement.enabled,"all locks released");
        Debug.Log("ESCAPE locks complete, failures="+failures);
        yield return Press(GamepadButton.West);
        if(!(bool)Get(escape,"opening")){Check(false,"open doors");yield break;}

        // Stop after the reveal to force a catch. Sprint and jump on the retry.
        InputSystem.onAfterUpdate+=Drive;
        bool caught=false, retry=false, ambush=false;
        int rail=0;
        limit=Time.realtimeSinceStartup+30;
        while(!(bool)Get(escape,"escaped") && Time.realtimeSinceStartup<limit){
            string stage=Stage();
            float z=Z();
            ambush|=stage=="Ambush";
            caught|=stage=="Caught";
            if(caught && !retry && stage=="Yard"){
                Check(z<3 && movement.enabled && Mathf.Approximately(camera.fieldOfView,fov)
                    && Mathf.Approximately(camera.nearClipPlane,near),"capture recovery");
                retry=true;
                Debug.Log("ESCAPE retry at "+z);
            }
            controls=default;
            if((!ambush || retry) && (stage=="Doors" || stage=="Slam" || stage=="Yard" || stage=="Gate")){
                controls.leftStick=Vector2.up;
                if(!movement.Sprinting)controls=controls.WithButton(GamepadButton.LeftStick);
                if(rail<WardCourtyard.Hurdles.Length && WardCourtyard.Hurdles[rail]-z<2.6f){
                    controls=controls.WithButton(GamepadButton.South);
                    rail++;
                }
                if((bool)Get(escape,"gatePrompt"))controls=controls.WithButton(GamepadButton.West);
            }
            yield return null;
        }
        InputSystem.onAfterUpdate-=Drive;
        Check(ambush && retry && rail==2 && (bool)Get(escape,"escaped"),"escape at "+Stage()+" z="+Z()+" jumps="+rail);
        yield return new WaitForSecondsRealtime(1.3f);
        yield return Press(GamepadButton.East);
        Check(Stage()=="Returned" && Z()<0 && movement.enabled && Mathf.Approximately(camera.fieldOfView,fov),"return to ward");
        Debug.Log("ESCAPE finished failures="+failures);
    }

    IEnumerator Test(){
        yield return null;
        pad=InputSystem.AddDevice<Gamepad>();pad.MakeCurrent();
        int count=0;
        var m=FindFirstObjectByType<WardProgress>();
        Check(m.rooms.All(x=>!x.cleared),"new game");
        Check(m.stainShader.isSupported&&m.stains.All(t=>t)&&m.slam&&m.handle&&m.bolt&&m.release&&m.wet,"assets");
        Check(FindObjectsByType<SingleDoor>(FindObjectsSortMode.None).All(d=>d.doorHinge),"hinges");
        foreach(var id in new[]{"stockroom","supper","surgery","reports","morgue","exam"}){
            m=FindFirstObjectByType<WardProgress>();
            var player=m.player;var movement=player.GetComponent<PlayerMovement>();
            movement.enabled=false;
            var r=m.rooms.First(x=>x.id==id);
            var g=r.exits[0];
            
            void Move(float z){
                player.enabled=false;player.transform.position=g.threshold.TransformPoint(0,0,z);
                player.enabled=true;Physics.SyncTransforms();
            }
            Debug.Log("WARD begin "+id);
            Move(-1.5f);yield return null;
            yield return Press(GamepadButton.West);
            yield return new WaitForSeconds(.65f);
            Check(g.opening>.99f,id+" opened");
            Physics.SyncTransforms();
            var p=g.threshold.position;
            var hits=Physics.OverlapCapsule(p-Vector3.up*.48f,p+Vector3.up*.48f,.46f,~0,QueryTriggerInteraction.Ignore).Where(c=>c!=player).ToArray();
            Check(hits.Length==0,id+" clearance "+string.Join(",",hits.Select(c=>c.name)));
            for(int i=0;i<25;i++)player.Move(g.threshold.forward*.1f);
            Check(g.threshold.InverseTransformPoint(player.transform.position).z>.3f,id+" controller traversal "+g.threshold.InverseTransformPoint(player.transform.position));
            Move(.22f);yield return null;
            Check(!r.locked,id+" partial");
            Move(.93f);yield return null; if(id=="surgery")Debug.Log("WARD Mortician before impact "+Get(Get(FindFirstObjectByType<MorticianRoom>(),"rules"),"level"));yield return new WaitForSeconds(.45f);
            Check(r.locked&&g.hit&&g.seal.enabled&&g.opening==0,id+" slam");
            yield return Press(GamepadButton.West);
            Check(!g.open&&g.sound.isPlaying,id+" lock");
            for(int i=0;i<12;i++)player.Move(-g.threshold.forward*.1f);
            Check(g.threshold.InverseTransformPoint(player.transform.position).z>.32f,id+" physical lock");
            Move(.93f);
            if(r.puzzle is StockroomHunt stock){
                Call(stock,"ResetHunt");
                Check(!r.cleared&&r.locked,id+" retry");
                Set(stock,"collected",stock.kits.Length-1);
                var kit=stock.kits.Last();
                player.transform.position=kit.position+kit.forward*.7f;
                Set(stock,"resumeAt",Time.time+.8f);
                yield return Press(GamepadButton.West);
            }else if(r.puzzle is Room8Supper dinner){
                var cam=player.GetComponentInChildren<Camera>().transform;
                var pos=cam.localPosition;var rot=cam.localRotation;
                var aim=dinner.counter.position+Vector3.up*.45f;
                cam.position=aim+new Vector3(1.45f,.72f,.85f);cam.LookAt(aim);
                yield return Press(GamepadButton.South);
                Check(!r.cleared&&(bool)Get(dinner,"dead"),id+" wrong");
                yield return Press(GamepadButton.East);
                Check(!(bool)Get(dinner,"dead"),"supper retry");Set(dinner,"order",17);Set(dinner,"mask",36);
                cam.position=aim+new Vector3(1.45f,.72f,.85f);cam.LookAt(aim);
                yield return Press(GamepadButton.South);
                Debug.Log("WARD dinner solved "+dinner.Solved+" focus "+Get(dinner,"focus")+" order "+Get(dinner,"order")+" mask "+Get(dinner,"mask")+" dead "+Get(dinner,"dead"));cam.SetLocalPositionAndRotation(pos,rot);
            }else if(r.puzzle is PatientSurgeryManager surgery){
                var theatre=FindFirstObjectByType<MorticianRoom>();
                Debug.Log("WARD Mortician alert "+Get(Get(theatre,"rules"),"level"));
                surgery.TryInstrument(false);
                Call(theatre,"Die");Call(theatre,"Retry");
                Check(!r.cleared&&r.locked,id+" retry");
                theatre.RestoreVictory();surgery.TryInstrument(true);
            }else if(r.puzzle is SafeKeypad safe){
                safe.SubmitCode();Check(!r.cleared&&r.locked,id+" incorrect");
                Set(safe,"enteredCode",safe.correctCode);safe.SubmitCode();
            }else if(r.puzzle is MorgueIdentification morgue){
                Set(morgue,"selected",(morgue.Target+1)%3);
                Call(morgue,"Open",MorgueIdentification.State.Confirm);
                yield return Press(GamepadButton.South);
                Check(!r.cleared&&r.locked,id+" wrong");
                Set(morgue,"start",Time.unscaledTime-10);yield return null;
                yield return Press(GamepadButton.East);
                Set(morgue,"selected",morgue.Target);Call(morgue,"Open",MorgueIdentification.State.Confirm);
                yield return Press(GamepadButton.South);yield return Press(GamepadButton.East);
            }else if(r.puzzle is Room7TestPaper exam){
                Call(exam,"OpenTest");Call(exam,"FinishTest",true);
                Check(!r.cleared&&r.locked,id+" timeout");
                Call(exam,"CloseTest");yield return null;yield return null;
                m=FindFirstObjectByType<WardProgress>();
                Check(m.rooms.Count(x=>x.cleared)==5&&m.rooms.Where(x=>x.cleared).All(x=>x.exits[0].stains!=null),"scene retry");
                player=m.player;player.GetComponent<PlayerMovement>().enabled=false;
                r=m.rooms.First(x=>x.id==id);g=r.exits[0];
                Move(-1.5f);yield return null;yield return Press(GamepadButton.West);
                yield return new WaitForSeconds(.65f);Move(.94f);yield return null;
                exam=(Room7TestPaper)r.puzzle;
                Call(exam,"OpenTest");Set(exam,"score",((System.Array)Get(exam,"questions")).Length);
                Call(exam,"FinishTest",false);Call(exam,"CloseTest");
            }
            Time.timeScale=1;
            yield return new WaitForSeconds(.4f);
            Check(r.cleared&&!r.locked&&!g.seal.enabled&&g.reveal==1&&g.stains?.Count>=3,id+" victory");
            if(r.cleared)WardProgress.Complete(r.puzzle);
            if(id=="surgery"||id=="reports"){
                var eye=player.GetComponentInChildren<Camera>();
                var old=eye.transform.localRotation;
                Move(-2.75f);FindFirstObjectByType<PatientSurgeryManager>().resultPanel.SetActive(false);
                player.transform.rotation=g.threshold.rotation;
                eye.transform.localRotation=Quaternion.Euler(10,0,0);
                player.GetComponent<PlayerMovement>().enabled=true;
                yield return new WaitForEndOfFrame();
                Debug.Log("WARD pipeline "+UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline+" shader "+g.stains[0].shader+" reveal "+g.stains[0].GetFloat("_Reveal")+" tex "+g.stains[0].mainTexture+" centre "+g.stains[0].GetVector("_Centre")+" row "+g.stains[0].GetVector("_RowX"));var shot=ScreenCapture.CaptureScreenshotAsTexture();
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(Application.temporaryCachePath,"Ward-"+id+".png"),shot.EncodeToPNG());
                Debug.Log("WARD shot "+Application.temporaryCachePath);
                Destroy(shot);
                player.GetComponent<PlayerMovement>().enabled=false;
                eye.transform.localRotation=old;
            }
            Check(m.rooms.Count(x=>x.cleared)==++count,id+" count");
            Move(1.55f);yield return null;yield return Press(GamepadButton.West);yield return new WaitForSeconds(.67f);
            Check(g.opening>.99f,id+" released");Move(-1);yield return null;Move(1);yield return null;
            Check(!r.locked,id+" revisit");
            Debug.Log("WARD end "+id+" cumulative failures "+failures);
        }
        Debug.Log("WARD finished failures="+failures);
    }
}
#endif

