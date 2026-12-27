using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;
using Motion = RefrainRig.Motion;

public sealed partial class MusicalChairs : MonoBehaviour
{
    [SerializeField] Transform room;
    [SerializeField] AudioClip track;

    enum Phase { Ready, Walking, Scramble, Seated, Lost, Won }
    Phase phase;
    readonly List<Transform> chairs = new();
    readonly List<Transform> openingSeats = new();
    readonly List<Transform> free = new();
    readonly List<Transform> rivals = new();
    readonly Dictionary<Transform, Pose> home = new();
    readonly Dictionary<Transform, Transform> taken = new();
    readonly Dictionary<Transform, RefrainRig> rigs = new();
    Mesh skin;
    PlayerMovement player;
    CharacterController controller;
    float clearance;
    Transform eye;
    AudioSource music;
    Vector3 standing;
    bool inside, paused;
    float timer, angle, previous, travel;
    int round;
    Transform seat;
    Transform finalChair;
    float finalBlend;
    const float Reach = 1.45f;
    static Vector3 Flat(Vector3 v) => new Vector3(v.x,0,v.z);
    void OnDestroy() { if (skin) Destroy(skin); }

    void Start()
    {
        player = FindFirstObjectByType<PlayerMovement>();
        if (player) eye = player.GetComponentInChildren<Camera>()?.transform;
        // Only the chairs on the ring participate. The old projector rows stay disabled.
        foreach (Transform child in room)
        {
            if (!child.name.StartsWith("ChairSchool")) continue;
            float radius = Flat(child.position - transform.position).magnitude;
            if (Mathf.Abs(radius - 2.3f) > .02f) continue;
            chairs.Add(child);
            if (child.gameObject.activeSelf) openingSeats.Add(child);
        }
        chairs.Sort((a, b) => Bearing(a).CompareTo(Bearing(b)));
        foreach (Transform child in transform)
            home.Add(child, new Pose(child.position, child.rotation));

        if (!eye || !track || chairs.Count != 12 || home.Count != 4 || openingSeats.Count != home.Count)
        {
            Debug.LogError("Check the musical chairs room, music and player references.", this);
            enabled = false;
            return;
        }
        controller = player.GetComponent<CharacterController>();
        var body = transform.GetChild(0).GetComponent<CapsuleCollider>();
        clearance = controller.radius * controller.transform.lossyScale.x
            + body.radius * body.transform.lossyScale.x + .04f;
        foreach (var rival in home.Keys) rigs.Add(rival,new RefrainRig(rival,ref skin));
        music = gameObject.AddComponent<AudioSource>();
        music.clip = track;
        music.volume = .5f;
        music.loop = true;
        music.playOnAwake = false;
    }

    float Bearing(Transform target)
    {
        Vector3 offset = target.position - transform.position;
        return Mathf.Atan2(offset.x, offset.z) * Mathf.Rad2Deg;
    }

    void ResetRoom(bool restoreChairs = true)
    {
        finalChair = null;
        foreach (var rig in rigs.Values) rig.FrameFinalSeat(null,Vector3.zero,0);
        if (music) music.Stop();
        paused = false;
        ClearAttack();
        foreach (var rig in rigs.Values) { rig.motion = Motion.Idle; rig.stunned = 0; }
        Stand();
        if (restoreChairs)
            foreach (var chair in chairs) if (chair) chair.gameObject.SetActive(openingSeats.Contains(chair));
        foreach (var pair in home)
        {
            if (!pair.Key) continue;
            pair.Key.gameObject.SetActive(true);
            var position = pair.Value.position;
            if (player && inside)
            {
                var away = position - player.transform.position;
                away.y = 0;
                if (away.magnitude < clearance)
                    position += pair.Value.rotation * Vector3.forward * (2 * clearance);
            }
            pair.Key.SetPositionAndRotation(position, pair.Value.rotation);
        }
        rivals.Clear();
        taken.Clear();
        free.Clear();
        phase = Phase.Ready;
    }

    void OnDisable()
    {
        if (music) ResetRoom();
    }

    void BeginRound()
    {
        ClearAttack();
        foreach (var rig in rigs.Values) { rig.motion = Motion.Idle; rig.stunned = 0; }
        Stand();
        round = 5 - rivals.Count;
        taken.Clear();
        free.Clear();
        if (round == 1) free.AddRange(openingSeats);
        // Keep the preview in place unless retrying on top of a hidden seat.
        if (round != 1 || openingSeats.Exists(c => !c.gameObject.activeSelf &&
            Flat(c.position - player.transform.position).magnitude < .91f))
        {
            int start = Random.Range(0, chairs.Count);
            for (int attempt = 0; attempt < chairs.Count; attempt++)
            {
                free.Clear();
                for (int i = 0; i < rivals.Count; i++)
                    free.Add(chairs[(start + attempt + i * chairs.Count / rivals.Count) % chairs.Count]);
                if (!Closest(player.transform.position, .91f)) break;
            }
        }
        foreach (var chair in chairs) chair.gameObject.SetActive(free.Contains(chair));
        finalChair = rivals.Count == 1 ? free[0] : null;
        finalBlend = 0;
        phase = Phase.Walking;
        previous = Bearing(player.transform);
        travel = 0;
        timer = Random.Range(5f, 8f);
        music.time = Random.Range(0f, Mathf.Max(0, track.length - 12));
        music.Play();
    }

    // Take a step without entering the player capsule. Report contact for the flinch.
    bool MoveRival(Transform rival, Vector3 goal, float distance)
    {
        Vector3 current = rival.position;
        Vector3 center = player.transform.position;
        center.y = current.y;
        float step = Mathf.Min(distance, clearance * .4f);
        Vector3 next = Vector3.MoveTowards(current, goal, step);
        bool contact = (next - center).sqrMagnitude < clearance * clearance;
        if (contact)
        {
            Vector3 normal = (current - center).normalized;
            if (normal == Vector3.zero) normal = -rival.forward;
            Vector3 tangent = Vector3.Cross(Vector3.up, normal);
            if (Vector3.Dot(tangent, goal - center) < 0) tangent = -tangent;
            next = center + normal * clearance;
            if ((goal - center).sqrMagnitude > clearance * clearance)
                next += tangent * step;
        }
        rival.position = next;
        return contact;
    }

    void Walk(Vector3 offset)
    {
        float bearing = Bearing(player.transform);
        float radius = offset.magnitude;
        if (radius > 2.6f && radius < 4.65f)
            travel += Mathf.DeltaAngle(previous, bearing);
        previous = bearing;
        angle += Time.deltaTime * (38 + 4 * round);
        for (int i = 0; i < rivals.Count; i++)
        {
            var rival = rivals[i];
            var rotation = Quaternion.Euler(0, angle + i * 360f / rivals.Count, 0);
            var goal = transform.position + rotation * Vector3.forward * 3.85f;
            bool contact = MoveRival(rival, goal, 5.5f * Time.deltaTime);
            rival.rotation = Quaternion.LookRotation(rotation * Vector3.right);
            rigs[rival].motion = contact ? Motion.Blocked : Motion.Walk;
        }
        if (timer > 0 || Mathf.Abs(travel) < 90 || radius < 2.6f || radius > 4.65f) return;
        // Don't start a sprint the player cannot physically win. Estimate the
        // fastest opponent's arrival at the player's nearest seat.
        var near = Closest(player.transform.position,float.PositiveInfinity);
        float arrival = Mathf.Max(0,Flat(near.position-player.transform.position).magnitude-Reach)/4f;
        foreach (var rival in rivals)
        {
            float gap = Vector3.Distance(rival.position,near.position-near.forward*.25f);
            if (arrival + .19f > Reaction + Mathf.Max(0,gap-.51f)/RushSpeed) return;
        }
        music.Stop();
        phase = Phase.Scramble;
        timer = 0;
    }

    Transform Closest(Vector3 position, float range)
    {
        Transform closest = null;
        foreach (var chair in free)
        {
            float distance = Flat(chair.position - position).magnitude;
            if (distance >= range) continue;
            range = distance;
            closest = chair;
        }
        return closest;
    }

    float Reaction => .34f - .055f*round;
    float RushSpeed => 4.4f + round*.65f;

    void Race(bool grab)
    {
        timer += Time.deltaTime;
        cooldown -= Time.deltaTime;
        // Challenges only start within reach of the player during an actual race.
        if (!seat && cooldown <= 0)
        {
            foreach (var rival in rivals)
            {
                if (taken.ContainsKey(rival) || rigs[rival].stunned > 0) continue;
                var target = Closest(rival.position,float.PositiveInfinity);
                if (target && TryPush(rival,target,false)) return;
            }
        }
        if (grab && !seat)
        {
            seat = Closest(player.transform.position, Reach);
            if (seat)
            {
                free.Remove(seat);
                standing = eye.localPosition;
                player.enabled = false;
            }
        }

        // No reservations. All runners pursue their nearest remaining chair.
        // Give the player a short reaction margin, including on the final sprint.
        foreach (var rival in rivals)
        {
            if (taken.ContainsKey(rival)) continue;
            var rig = rigs[rival];
            if (rig.stunned > 0)
            {
                rig.stunned -= Time.deltaTime;
                rig.motion = Motion.Stumble;
                continue;
            }
            var chair = Closest(rival.position,float.PositiveInfinity);
            if (!chair || timer < Reaction) { rig.motion = Motion.Idle; continue; }
            var goal = chair.position - chair.forward*.25f;
            Vector3 direction = goal-rival.position;
            if (direction.sqrMagnitude > .001f) rival.forward = direction.normalized;
            bool contact = MoveRival(rival,goal,RushSpeed*Time.deltaTime);
            rig.motion = contact ? Motion.Blocked : Motion.Rush;
            if (contact && TryPush(rival,chair,true)) return;
        }

        // Resolve simultaneous arrivals by distance, independent of hierarchy order.
        for (int i = free.Count-1; i >= 0; i--)
        {
            var chair = free[i];
            Transform winner = null;
            float best = .51f;
            foreach (var rival in rivals)
            {
                if (taken.ContainsKey(rival) || rigs[rival].stunned > 0) continue;
                float gap = Vector3.Distance(rival.position,chair.position-chair.forward*.25f);
                if (gap < best && timer >= Reaction)
                {
                    best = gap;
                    winner = rival;
                }
            }
            if (!winner) continue;
            free.RemoveAt(i);
            taken.Add(winner,chair);
        }
        MoveToSeats();
        if (free.Count != 0) return;
        phase = seat ? Phase.Seated : Phase.Lost;
        timer = 0;
    }

    void FinishRound()
    {
        MoveToSeats();
        timer += Time.deltaTime;
        if (timer < 1.15f) return;
        var loser = rivals.Find(r => !taken.ContainsKey(r));
        loser.gameObject.SetActive(false);
        rivals.Remove(loser);
        if (rivals.Count > 0) BeginRound();
        else
        {
            ResetRoom(false);
            phase = Phase.Won;
            WardProgress.AwardKey("chairs");
            timer = 3;
        }
    }

    void MoveToSeats()
    {
        foreach (var pair in taken)
        {
            var chair = pair.Value;
            MoveRival(pair.Key, chair.position - chair.forward*.25f, 5f*Time.deltaTime);
            pair.Key.rotation = Quaternion.RotateTowards(pair.Key.rotation,
                Quaternion.LookRotation(-chair.forward), 850*Time.deltaTime);
            rigs[pair.Key].motion = Motion.Sit;
        }
        if (phase == Phase.Seated)
            foreach (var rival in rivals)
                if (!taken.ContainsKey(rival)) rigs[rival].motion = Motion.Stumble;
    }

    void LateUpdate()
    {
        if (seat)
            eye.position = Vector3.Lerp(eye.position,seat.position+Vector3.up*1.18f,
                1-Mathf.Exp(-12*Time.deltaTime));
        if (!inside || Time.timeScale <= 0) return;
        if (finalChair)
        {
            finalBlend = Mathf.MoveTowards(finalBlend,1,Time.deltaTime*1.5f);
            rigs[rivals[0]].FrameFinalSeat(finalChair,player.transform.position,
                Mathf.SmoothStep(0,1,finalBlend));
        }
        foreach (var pair in rigs)
            if (pair.Key.gameObject.activeSelf && (attack == Attack.None || pair.Key == attacker))
                pair.Value.Animate(Time.deltaTime);
    }

    void Stand()
    {
        if (ReferenceEquals(seat,null)) return;
        if (eye) eye.localPosition = standing;
        if (player) player.enabled = true;
        seat = null;
    }

    void Update()
    {
        if (!player) return;
        if (Time.timeScale <= 0)
        {
            if (music.isPlaying) { music.Pause(); paused = true; }
            return;
        }
        if (paused) { music.UnPause(); paused = false; }
        Vector3 offset = player.transform.position - transform.position;
        bool wasInside = inside;
        inside = Mathf.Abs(offset.x) < 6.9f && offset.z > -8.7f && offset.z < 8.9f
            && offset.y > -1 && offset.y < 3.4f;
        if (!inside)
        {
            if (wasInside)
            {
                bool won = phase == Phase.Won;
                ResetRoom();
                if (won) phase = Phase.Won;
            }
            return;
        }

        feedback -= Time.deltaTime;
        if (attack != Attack.None) { TickAttack(); return; }
        if (!seat) RoomMovement();
        var pad = Gamepad.current;
        bool action = (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
            || Tapped(ActionArea);
        bool grab = action || (pad != null && pad.dpad.up.wasPressedThisFrame);
        switch (phase)
        {
            case Phase.Ready:
            case Phase.Lost:
                if (phase == Phase.Lost) MoveToSeats();
                if (phase == Phase.Ready ? grab : action || (pad != null && pad.dpad.down.wasPressedThisFrame))
                {
                    ResetRoom(false);
                    rivals.AddRange(home.Keys);
                    BeginRound();
                }
                break;
            case Phase.Walking:
                timer -= Time.deltaTime;
                Walk(Flat(offset));
                break;
            case Phase.Scramble: Race(grab); break;
            case Phase.Seated: FinishRound(); break;
            case Phase.Won: timer -= Time.deltaTime; break;
        }
    }
}


