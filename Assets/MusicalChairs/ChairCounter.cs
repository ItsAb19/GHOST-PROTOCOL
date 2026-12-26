using UnityEngine;
using UnityEngine.InputSystem;
using Motion = RefrainRig.Motion;

public sealed partial class MusicalChairs
{
    enum Attack { None, Warning, Counter, Impact }
    Attack attack;
    Transform attacker;
    Vector3 knockDirection;
    float attackTime, window, cooldown, feedback;
    int answer, attempts;
    bool blocked, heldMovement;
    static readonly Key[] Keys = { Key.LeftArrow, Key.UpArrow, Key.RightArrow, Key.DownArrow };
    static readonly string[] Directions = { "LEFT", "UP", "RIGHT", "DOWN" };
    static readonly Vector2[] Offsets = { Vector2.left, Vector2.down, Vector2.right, Vector2.up };

    void ClearAttack()
    {
        if (heldMovement && player) player.enabled = true;
        heldMovement = false;
        attack = Attack.None;
        attacker = null;
        feedback = cooldown = 0;
        attempts = 0;
    }

    bool TryPush(Transform rival, Transform target, bool obstructed)
    {
        if (seat || cooldown > 0 || attempts >= (round >= 3 ? 2 : 1)) return false;
        Vector3 delta = Flat(player.transform.position - rival.position);
        if (delta.magnitude > 1.48f + round*.075f) return false;
        if (!obstructed && Flat(player.transform.position-target.position).magnitude > 2.35f) return false;
        attacker = rival;
        heldMovement = player.enabled;
        if (heldMovement) player.enabled = false;
        attempts++;
        attack = Attack.Warning;
        attackTime = .28f - .025f*round;
        rival.forward = delta.normalized;
        rigs[rival].motion = Motion.Brace;
        knockDirection = Flat(player.transform.position - target.position).normalized;
        if (knockDirection == Vector3.zero) knockDirection = rival.forward;
        // A shove straight back into a solid attacker would be absorbed by its collider.
        if (Vector3.Dot(knockDirection,rival.forward) < .1f)
        {
            var side = Vector3.Cross(Vector3.up,rival.forward);
            if (Vector3.Dot(side,knockDirection) < 0) side = -side;
            knockDirection = (side + rival.forward*.1f).normalized;
        }
        return true;
    }

    void ResolveCounter(bool success)
    {
        blocked = success;
        feedback = .64f;
        attack = Attack.Impact;
        attackTime = .19f;
        if (blocked) rigs[attacker].stunned = 1.05f - round*.055f;
    }

    // The race clock and all other rivals wait during the counter.
    void TickAttack()
    {
        float dt = Time.deltaTime;
        attackTime -= dt;
        var rig = rigs[attacker];
        if (attack == Attack.Warning)
        {
            if (attackTime > 0) return;
            attack = Attack.Counter;
            answer = Random.Range(0,4);
            window = attackTime = 1.1f - round*.1f;
        }
        else if (attack == Attack.Counter)
        {
            int pressed = CounterInput();
            if (attackTime <= 0 || pressed != -1)
                ResolveCounter(attackTime > 0 && pressed == answer);
        }
        else
        {
            rig.motion = blocked ? Motion.Stumble : Motion.Push;
            float step = Mathf.Min(dt, Mathf.Max(0,attackTime+dt)) / .19f;
            if (blocked) MoveRival(attacker, attacker.position-attacker.forward, step*.47f);
            else controller.Move(knockDirection * ((1.05f+.14f*round)*step));
            if (attackTime <= 0)
            {
                attack = Attack.None;
                if (heldMovement) player.enabled = true;
                heldMovement = false;
                cooldown = 1.4f;
            }
        }
    }

    static Rect ActionArea => new Rect(Screen.width*.18f, Screen.height*.8f, Screen.width*.64f, Screen.height*.13f);
    static Rect Choice(int i)
    {
        float size = Mathf.Min(Screen.width*.26f,Screen.height*.14f);
        var center = new Vector2(Screen.width*.5f,Screen.height*.68f) + Offsets[i]*size*1.05f;
        return new Rect(center.x-size*.5f,center.y-size*.5f,size,size);
    }

    static Vector2 GuiPoint(Vector2 p) => new Vector2(p.x,Screen.height-p.y);

    static bool Tapped(Rect rect)
    {
        if (Touchscreen.current == null) return false;
        foreach (var finger in Touchscreen.current.touches)
            if (finger.press.wasPressedThisFrame && rect.Contains(GuiPoint(finger.position.ReadValue())))
                return true;
        return false;
    }

    int CounterInput()
    {
        var key = Keyboard.current;
        if (key != null)
        {
            for (int i = 0; i < Keys.Length; i++)
                if (key[Keys[i]].wasPressedThisFrame) return i;
            foreach (var button in key.allKeys)
                if (button.wasPressedThisFrame) return -2;
        }
        var pad = Gamepad.current;
        if (pad != null)
        {
            if (pad.dpad.left.wasPressedThisFrame) return 0;
            if (pad.dpad.up.wasPressedThisFrame) return 1;
            if (pad.dpad.right.wasPressedThisFrame) return 2;
            if (pad.dpad.down.wasPressedThisFrame) return 3;
        }
        for (int i = 0; i < 4; i++) if (Tapped(Choice(i))) return i;
        return -1;
    }

    // Supplement the project's gamepad controller only within this room.
    void RoomMovement()
    {
        Vector2 move = Vector2.zero;
        float yaw = 0;
        var kb = Keyboard.current;
        if (kb != null)
        {
            move.x = kb.dKey.ReadValue() - kb.aKey.ReadValue();
            move.y = kb.wKey.ReadValue() - kb.sKey.ReadValue();
            yaw = (kb.rightArrowKey.ReadValue()-kb.leftArrowKey.ReadValue())*155*Time.deltaTime;
        }
        if (Touchscreen.current != null)
        {
            foreach (var finger in Touchscreen.current.touches)
            {
                if (!finger.press.isPressed) continue;
                Vector2 start = finger.startPosition.ReadValue();
                if (ActionArea.Contains(GuiPoint(start))) continue;
                if (start.x < Screen.width*.5f)
                    move = (finger.position.ReadValue()-start) / (Screen.height*.1f);
                else yaw += finger.delta.ReadValue().x*190/Screen.width;
            }
        }
        if (yaw != 0) player.transform.Rotate(Vector3.up,yaw);
        if (move.sqrMagnitude > 0)
        {
            move = Vector2.ClampMagnitude(move,1);
            controller.Move((player.transform.forward*move.y + player.transform.right*move.x)*4*Time.deltaTime);
        }
    }

    void OnGUI()
    {
        if (!inside || Time.timeScale <= 0 || (phase == Phase.Won && timer <= 0)) return;
        float h = Screen.height, w = Screen.width;
        var cream = new Color(1,.91f,.72f);
        var red = new Color(.65f,.085f,.06f);
        var dark = new Color(.055f,.035f,.035f,.93f);
        var style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter,
            fontStyle = FontStyle.Bold, wordWrap = true };
        void Panel(Rect rect, Color color, string text, float size)
        {
            Color old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect,Texture2D.whiteTexture);
            GUI.color = old;
            style.normal.textColor = cream;
            style.fontSize = Mathf.RoundToInt(Mathf.Min(h*size,w*size*.95f));
            GUI.Label(rect,text,style);
        }
        if (attack == Attack.Warning || attack == Attack.Counter)
        {
            bool warn = attack == Attack.Warning;
            Panel(new Rect(w*.2f,h*.29f,w*.6f,h*.14f),red,
                warn ? "PUSH INCOMING" : "BLOCK   D-PAD " + Directions[answer],.046f);
            if (warn) return;
            Panel(new Rect(w*.2f,h*.43f,w*.6f*Mathf.Clamp01(attackTime/window),h*.013f),cream,"",.02f);
            for (int i = 0; i < 4; i++)
                Panel(Choice(i),i == answer ? red : dark,Directions[i],.032f);
            return;
        }
        const string action = "D-pad Up";
        const string retry = "D-pad Down";
        string prompt = phase switch
        {
            Phase.Ready => action + " to start musical chairs",
            Phase.Walking => $"Round {round}/4    Circle the chairs. {action} to sit when the music stops.",
            Phase.Lost => "No seat left. " + retry + " to retry",
            Phase.Won => "You took the last seat.",
            _ when seat => "Safe",
            _ when Closest(player.transform.position, Reach) => action + " to sit",
            _ => "Find a free chair!"
        };
        Panel(ActionArea,dark,prompt,.03f);
        if (feedback > 0)
            Panel(new Rect(.32f*w,.25f*h,.36f*w,.085f*h),blocked ? dark : red,
                blocked ? "BLOCKED" : "PUSHED",.037f);
    }
}
