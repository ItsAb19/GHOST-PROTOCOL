#if UNITY_EDITOR
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using System.Linq;
using V=UnityEngine.Vector3;
using Phase=VisitingRoom.Phase;

public sealed partial class WardChecks {
    IEnumerator TestVisit(){
        yield return null;
        var v=FindFirstObjectByType<VisitingRoom>();
        var ward=FindFirstObjectByType<WardProgress>();
        var player=ward.player;
        var move=player.GetComponent<PlayerMovement>();
        var cam=player.GetComponentInChildren<Camera>();
        float fov=cam.fieldOfView,radius=player.radius;
        pad=InputSystem.AddDevice<Gamepad>();
        void Place(float x,float z,float yaw){
            player.enabled=false;
            player.transform.SetPositionAndRotation(new V(x,1.13f,z),Quaternion.Euler(0,yaw,0));
            player.enabled=true;Physics.SyncTransforms();
        }
        IEnumerator Walk(V goal){
            var end=Time.realtimeSinceStartup+2.7f;
            InputSystem.onAfterUpdate+=Drive;
            while(Time.realtimeSinceStartup<end){
                var d=V.ProjectOnPlane(goal-player.transform.position,V.up);
                if(d.magnitude<.093f)break;
                player.transform.rotation=Quaternion.LookRotation(d);
                controls=new GamepadState{leftStick=Vector2.up*Mathf.Clamp(d.magnitude*3,.32f,1)};
                yield return null;
            }
            controls=default;yield return null;
            InputSystem.onAfterUpdate-=Drive;
            Debug.Log($"VISIT route {player.transform.position:F2} goal {goal} radius {player.radius}");
            Check(V.ProjectOnPlane(goal-player.transform.position,V.up).magnitude<.23f,"visit path "+goal);
        }
        IEnumerator Shot(string label){
            yield return new WaitForEndOfFrame();
            var shot=ScreenCapture.CaptureScreenshotAsTexture();
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(Application.temporaryCachePath,"Visit-"+label+".png"),shot.EncodeToPNG());
            Destroy(shot);
        }
        for(int i=0;i<120;i++){
            v.Roll();
            var m=(int[])Get(v,"mismatch");
            Check(m.Count(x=>x==7)==1 && m[v.target]==7 && m.Distinct().Count()==4,"visit unique evidence");
        }
        Place(4.64f,-5.36f,180);
        yield return null;yield return Press(GamepadButton.West);
        yield return new WaitForSeconds(.85f);
        yield return Walk(new V(4.64f,0,-8.29f));
        yield return Walk(new V(7.89f,0,-8.29f));
        Check(v.state==Phase.Search,"visit triggered");
        if(v.state!=Phase.Search)yield break;
        player.transform.rotation=Quaternion.Euler(0,-90,0);
        yield return new WaitForSeconds(.65f);
        yield return Shot("locked");
        for(int i=0;i<20;i++)player.Move(V.left*.07f);
        Check(player.bounds.center.x>7.1f && ((BoxCollider)Get(v,"latch")).enabled,"visit locked door");
        yield return Walk(new V(7.88f,0,-8.29f));
        yield return Walk(new V(7.88f,0,-10.2f));
        player.transform.rotation=Quaternion.Euler(0,90,0);
        yield return new WaitForSeconds(.7f);
        yield return Shot("aisle");
        yield return Walk(new V(9.54f,0,-10.2f));
        Check(player.radius==radius,"visit normal body");
        v.remaining=.05f;
        yield return new WaitForSeconds(2.6f);
        Check(v.state==Phase.Dead,"visit timeout");
        yield return Press(GamepadButton.East);
        Check(v.state==Phase.Search && move.enabled && v.remaining>88,"visit retry");
        for(int attempt=0;attempt<2;attempt++){
            yield return Walk(new V(7.88f,0,-10.2f));
            foreach(int i in new[]{0,2,1,3}){
                yield return Walk(new V(i%2==0?9.54f:12.84f,0,-10.2f));
                player.transform.rotation=Quaternion.Euler(0,i<2?0:180,0);
                yield return null;
                yield return Press(GamepadButton.West);
                Check(v.state==Phase.File && v.page==i,"visit inspect "+i+" actual "+v.page);
                if(i==0){
                    yield return Press(GamepadButton.South);
                    Check(v.state==Phase.File,"visit early accusation");
                }
                if(i!=3)yield return Press(GamepadButton.East);
            }
            if(v.seen!=15){Debug.LogError("VISIT missing records "+v.seen);yield break;}
            yield return Shot("file");
            int pick=attempt==0?(v.target+1)%4:v.target;
            for(int i=0;i<4 && v.page!=pick;i++)yield return Press(GamepadButton.DpadRight);
            yield return Press(GamepadButton.South);
            Check(v.state==Phase.Confirm,"visit confirm");
            yield return Press(GamepadButton.East);
            Check(v.state==Phase.File,"visit cancel");
            yield return Press(GamepadButton.South);
            yield return Press(GamepadButton.South);
            if(attempt==0){
                yield return new WaitForSeconds(1.59f);
                yield return Shot("attack");
                yield return new WaitForSeconds(.93f);
                Check(v.state==Phase.Dead && !WardProgress.Won(v),"visit false report");
                yield return Press(GamepadButton.South);
            }
        }
        Check(v.state==Phase.Reward && !WardProgress.Won(v),"visit manual pickup");
        yield return Walk(new V(v.target%2==0?9.54f:12.84f,0,-10.2f));
        player.transform.rotation=Quaternion.Euler(0,v.target<2?0:180,0);
        yield return new WaitForSeconds(.42f);
        yield return Shot("reward");
        yield return Press(GamepadButton.West);
        Check(WardProgress.Won(v) && v.state==Phase.Reflection,"visit white key");
        yield return new WaitForSeconds(2.6f);
        yield return Shot("reflection");
        yield return new WaitForSeconds(1.5f);
        Check(v.state==Phase.Clear && move.enabled && cam.fieldOfView==fov,"visit release");
        yield return Walk(new V(7.87f,0,-10.2f));
        yield return Walk(new V(7.87f,0,-8.29f));
        yield return Walk(new V(4.64f,0,-8.29f));
        yield return Walk(new V(4.64f,0,-4.86f));
        Check(player.radius==radius,"visit reset in hall");
        yield return Press(GamepadButton.Select);
        yield return Shot("keys");
        yield return Press(GamepadButton.Select);
        WardProgress.RetryScene();
        UnityEngine.SceneManagement.SceneManager.LoadScene(ward.gameObject.scene.path);
        yield return null;yield return null;yield return null;
        v=FindFirstObjectByType<VisitingRoom>();
        Check(v.state==Phase.Clear && WardProgress.Won(v),"visit retained");
        // Use only the earned key after the reload, without the editor grant.
        ward=FindFirstObjectByType<WardProgress>();player=ward.player;
        var escape=(WardEscape)Get(ward,"escape");
        var door=(Transform)Get(escape,"entrance");
        float height=player.transform.position.y-player.bounds.min.y;
        player.enabled=false;
        player.transform.SetPositionAndRotation(door.TransformPoint(0,height+.04f,-1.45f),door.rotation);
        player.enabled=true;
        yield return new WaitForSeconds(.3f);
        yield return Shot("exit");
        yield return Press(GamepadButton.West);
        int slot=(int)Get(escape,"slot");
        Check(slot>=0 && slot<WardKeyRing.keys.Length && WardKeyRing.keys[slot].id=="visiting","visit selects white");
        InputSystem.onAfterUpdate+=Drive;
        float limit=Time.realtimeSinceStartup+7;
        while((int)Get(escape,"slot")>=0 && Time.realtimeSinceStartup<limit){
            controls=new GamepadState{leftStick=-((Vector2)Get(escape,"offset")).normalized,
                rightTrigger=1,rightStick=Vector2.right};
            yield return null;
        }
        controls=default;InputSystem.onAfterUpdate-=Drive;
        yield return null;
        Check((int)Get(escape,"remaining")==9 && (int)Get(escape,"slot")==-1,"visit only white released");
        Debug.Log("VISIT finished failures="+failures);
    }
}
#endif
