#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using System;
using System.Collections;

// Play-mode smoke test. No scene serialization or Editor player preferences.
public sealed partial class MorticianRoom {
    const string CheckFlag="GP.Mortician.PlayCheck";
    [MenuItem("Tools/Test Mortician in Play Mode %#&F8")]
    static void StartCheck(){
        if(EditorApplication.isPlayingOrWillChangePlaymode || !UnityEngine.Object.FindFirstObjectByType<PatientSurgeryManager>())return;
        SessionState.SetBool(CheckFlag,true);EditorApplication.isPlaying=true;
    }
    [InitializeOnLoadMethod]
    static void SetupCheck(){
        EditorApplication.playModeStateChanged-=Change;
        EditorApplication.playModeStateChanged+=Change;
    }
    static void Change(PlayModeStateChange change){
        if(change==PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(CheckFlag,false)){
            SessionState.SetBool(CheckFlag,false);EditorApplication.delayCall+=BeginCheck;
        }
        if(change==PlayModeStateChange.ExitingPlayMode){SessionState.SetBool(CheckFlag,false);EndCheck();}
    }
    static Gamepad testPad;
    static GamepadState buttons;
    static void Supply(){
        if(testPad!=null && testPad.added && InputState.currentUpdateType==InputUpdateType.Dynamic){
            testPad.MakeCurrent();InputState.Change(testPad,buttons);
        }
    }
    static void EndCheck(){
        InputSystem.onAfterUpdate-=Supply;
        if(testPad!=null && testPad.added)InputSystem.RemoveDevice(testPad);
        testPad=null;buttons=default;
    }
    static void BeginCheck(){
        if(!EditorApplication.isPlaying)return;
        var room=UnityEngine.Object.FindFirstObjectByType<MorticianRoom>();
        if(!room){Debug.LogError("Mortician check failed: actor missing");EditorApplication.isPlaying=false;return;}
        testPad=InputSystem.AddDevice<Gamepad>();InputSystem.onAfterUpdate+=Supply;
        room.manager.StartCoroutine(room.RunChecks());
    }
    IEnumerator RunChecks(){
        var test=Steps();
        while(true){
            try{if(!test.MoveNext())break;}
            catch(Exception e){Debug.LogError("Mortician check failed: "+e);break;}
            yield return test.Current;
        }
        EndCheck();EditorApplication.isPlaying=false;
    }
    IEnumerator Steps(){
        void Require(bool b,string msg){if(!b)throw new Exception(msg+" / panel "+panel+" / focus "+focus);}
        yield return null;yield return null;
        movement.enabled=false;capsule.enabled=false;
        player.position=new Vector3(-10.65f,4.84f,-8.68f);yield return null;
        Debug.Log("Mortician test: instruments "+moved.Count+", home "+home+", reachable "+grid.Route(Index(home),Index(player.position)).Count);
        Require(inside && actor && moved.Count>=5,"installation");
        Require(grid.Route(Index(home),Index(player.position)).Count>2,"path");
        buttons=new GamepadState().WithButton(GamepadButton.RightStick);yield return null;yield return null;
        Require(crouch,"R3");buttons=default;yield return null;Duck(false);
        eye.LookAt(stations[4]);yield return null;
        buttons=new GamepadState().WithButton(GamepadButton.West);yield return null;yield return null;
        Require(panel<0,"early selection");buttons=default;yield return null;
        player.position=new Vector3(-9.44f,4.84f,-9.34f);eye.LookAt(stations[0]);yield return null;
        buttons=new GamepadState().WithButton(GamepadButton.West);yield return null;yield return null;
        Require(panel==0,"open cabinet");buttons=default;yield return null;
        buttons=new GamepadState().WithButton(GamepadButton.East);yield return null;yield return null;
        Require(panel==-1,"cancel cabinet");buttons=default;yield return null;
        rules.age=99;Noise(player.position,300,"Click");
        Require(rules.State==4,"hunt");Vector3 saved=destination;
        player.position+=Vector3.forward*.23f;prev=player.position;yield return null;
        Require(destination==saved,"silent tracking");
        beast.position=Ground(player.position)+Vector3.right*.34f;route.Clear();way=0;
        yield return null;yield return null;Require(dead,"hunt contact");yield return new WaitForSecondsRealtime(.62f);
        var framed=scareCam.WorldToViewportPoint(actor.Faces.position);
        Require(framed.z>0 && Mathf.Abs(framed.x-.5f)<.23f && Mathf.Abs(framed.y-.5f)<.23f && sting.clip,"jumpscare framing and sound");
        yield return new WaitForSecondsRealtime(ScareDuration-.40f);
        buttons=new GamepadState().WithButton(GamepadButton.South);yield return null;yield return null;
        Require(!dead && Mathf.Approximately(oldFov,scareCam.fieldOfView) && Mathf.Approximately(oldClip,scareCam.nearClipPlane) && rules.collected==0 && rules.level==0,"restart");buttons=default;yield return null;
        // Drive the final step at each station through the real input path.
        Require(stations.Length==5,"no floating charts");
        for(int station=0;station<4;station++){
            Open(station);
            if(station==0){rules.digits=new[]{7,2,4};buttons=new GamepadState().WithButton(GamepadButton.South);yield return null;yield return null;
                Require(rules.unlocked,"unlock");rules.opening=.99999f;buttons=new GamepadState{leftStick=new Vector2(0,.48f)};}
            if(station==1){rules.drawer=.99999f;buttons=new GamepadState{leftStick=new Vector2(0,rules.Centre)};}
            if(station==2){rules.wireIndex=2;rules.cursor=1;buttons=new GamepadState().WithButton(GamepadButton.South);}
            if(station==3){rules.trayCount=2;rules.holding=true;rules.trayX=.6f;buttons=new GamepadState().WithButton(GamepadButton.South);}
            yield return null;yield return null;
            Require(rules.Complete(station),"station "+station);
            buttons=default;yield return null;yield return null;
        }
        Require(records==7,"three batch IDs recorded");
        Debug.Log("Mortician PASS: four station completions from virtual controller");
        Open(4);choice=0;
        buttons=new GamepadState().WithButton(GamepadButton.South);yield return null;yield return null;
        Require(!done && !dead && rules.level>0,"wrong selection");buttons=default;yield return null;
        Open(4);choice=Array.IndexOf(tools.correctEquipment,true);
        buttons=new GamepadState().WithButton(GamepadButton.West);yield return null;yield return null;
        Require(done && !beast.gameObject.activeSelf,"exact selection");
        Debug.Log("Mortician PASS: installation, route, R3, X, B, last sound, death, retry, incorrect and correct selection");
    }
}
#endif

