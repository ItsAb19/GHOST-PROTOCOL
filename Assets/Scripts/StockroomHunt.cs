using TMPro;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.InputSystem;
using UnityEngine.Playables;

[RequireComponent(typeof(BoxCollider))]
public class StockroomHunt : MonoBehaviour
{
    public CharacterController player;
    public Transform monster;
    public AnimationClip run;
    public TMP_Text prompt;
    public Transform restart;
    public Transform[] kits;
    public Transform aisles;
    public Transform shelves;
    public float chaseSpeed = 3.8f;
    public float speedPerKit = 0.4f;
    public float chargeBonus = 1.6f;

    private BoxCollider room;
    private Vector3 spawn;
    private Quaternion spawnRotation;
    private Bounds[] obstacles;
    private Vector3[] nodes;
    private float[,] routeLengths;
    private float[] approachCosts;
    private bool charging;
    private PlayableGraph graph;
    private AnimationClipPlayable stride;
    private Vector3 destination;
    private float repathAt;
    private float resumeAt;
    private bool hunting;
    private bool escaped;
    private int collected;

    void Start()
    {
        room = GetComponent<BoxCollider>();
        spawn = monster.position;
        spawnRotation = monster.rotation;
        prompt.gameObject.SetActive(false);
        if (WardProgress.Won(this))
        {
            foreach (var kit in kits) kit.gameObject.SetActive(false);
            monster.gameObject.SetActive(false);
            enabled = false;
            return;
        }
        BuildRoutes();

        // The imported run take is non-looping. Drive only this demon's animator.
        var animator = monster.GetComponentInChildren<Animator>();
        animator.runtimeAnimatorController = null;
        graph = PlayableGraph.Create("Stockroom chase");
        stride = AnimationClipPlayable.Create(graph, run);
        AnimationPlayableOutput.Create(graph, "Run", animator).SetSourcePlayable(stride);
    }

    void OnDestroy()
    {
        if (graph.IsValid())
            graph.Destroy();
    }

    void Update()
    {
        if (Time.timeScale == 0f)
            return;

        if (escaped)
        {
            if (Time.time >= resumeAt)
            {
                prompt.gameObject.SetActive(false);
                enabled = false;
            }
            return;
        }

        Vector3 target = player.transform.position;
        if (!room.bounds.Contains(target))
        {
            if (!hunting)
                return;

            // Retry faces into the maze, 0.9 m inside the doorway. The room trigger
            // stops short of the frame, so keep chasing until the player clears it.
            Vector3 doorway = restart.InverseTransformPoint(target);
            if (collected != kits.Length || Mathf.Abs(doorway.x) > 0.55f ||
                Mathf.Abs(doorway.y) > 1f || doorway.z >= 0f)
            {
                hunting = false;
                prompt.gameObject.SetActive(false);
                ResetHunt();
                return;
            }

            if (doorway.z <= -0.9f - player.radius)
            {
                escaped = true;
                graph.Stop();
                monster.gameObject.SetActive(false);
                prompt.text = "You escaped with all the medical kits!";
                resumeAt = Time.time + 3f;
                return;
            }
        }

        if (!hunting)
        {
            hunting = true;
            prompt.gameObject.SetActive(true);
            resumeAt = Time.time + 1f;
        }

        target.y = spawn.y;
        if (Time.time >= resumeAt)
        {
            if (!graph.IsPlaying())
                graph.Play();
            if (stride.GetTime() >= run.length)
                stride.SetTime(stride.GetTime() % run.length);

            if (Time.time >= repathAt || (destination - monster.position).sqrMagnitude < 0.01f)
            {
                destination = NextTurn(target);
                repathAt = Time.time + 0.065f;
            }

            Vector3 heading = destination - monster.position;
            if (heading.sqrMagnitude > 0.0001f)
            {
                monster.rotation = Quaternion.RotateTowards(monster.rotation,
                    Quaternion.LookRotation(heading), 720f * Time.deltaTime);
                float speed = chaseSpeed + collected * speedPerKit + (charging ? chargeBonus : 0f);
                stride.SetSpeed(speed / chaseSpeed);
                monster.position = Vector3.MoveTowards(monster.position, destination,
                    speed * Time.deltaTime);
            }

            if ((monster.position - target).sqrMagnitude < 1.1f * 1.1f && Clear(monster.position, target))
            {
                ResetHunt();
                player.enabled = false;
                player.transform.SetPositionAndRotation(restart.position, restart.rotation);
                player.enabled = true;
                resumeAt = Time.time + 2f;
                prompt.text = "Caught!  Find the medical kits again.";
                return;
            }
        }

        if (collected < kits.Length && Time.time >= resumeAt - 1f)
            CheckPickup(target);
    }

    void ResetHunt()
    {
        graph.Stop();
        monster.SetPositionAndRotation(spawn, spawnRotation);
        repathAt = 0f;
        collected = 0;
        foreach (var kit in kits)
            kit.gameObject.SetActive(true);
    }

    void CheckPickup(Vector3 target)
    {
        Transform nearby = null;
        foreach (var kit in kits)
        {
            Vector3 offset = target - kit.position;
            offset.y = 0;
            // The front of each kit faces its own aisle.
            if (kit.gameObject.activeSelf && offset.sqrMagnitude < 1.35f * 1.35f &&
                Vector3.Dot(offset, kit.forward) > 0.25f)
            {
                nearby = kit;
                break;
            }
        }

        if (nearby != null && (Keyboard.current?.eKey.wasPressedThisFrame == true ||
                              Gamepad.current?.buttonWest.wasPressedThisFrame == true))
        {
            nearby.gameObject.SetActive(false);
            nearby = null;
            if (++collected == kits.Length)
            {
                escaped = true;
                graph.Stop();
                monster.gameObject.SetActive(false);
                resumeAt = Time.time + 3f;
                WardProgress.Complete(this);
                prompt.SetText("All kits collected! <b>Escape through the entrance.</b>\n{0} / {1}", collected, kits.Length);
                return;
            }
        }

        prompt.SetText(nearby != null
            ? "<b>E / X / Square</b>  Pick up medical kit\n{0} / {1}"
            : "Find the medical kits. Keep moving!\n{0} / {1}", collected, kits.Length);
    }

    void BuildRoutes()
    {
        var racks = shelves.GetComponentsInChildren<BoxCollider>();
        obstacles = new Bounds[racks.Length];
        for (int i = 0; i < racks.Length; i++)
        {
            obstacles[i] = racks[i].bounds;
            // Keep the corners reachable even when the player's capsule hugs a rack.
            obstacles[i].Expand(new Vector3(0.58f, 1f, 0.58f));
        }

        nodes = new Vector3[aisles.childCount];
        routeLengths = new float[nodes.Length, nodes.Length];
        approachCosts = new float[nodes.Length];
        for (int i = 0; i < nodes.Length; i++)
        {
            nodes[i] = aisles.GetChild(i).position;
            for (int j = 0; j < i; j++)
            {
                routeLengths[i, j] = routeLengths[j, i] = Clear(nodes[i], nodes[j])
                    ? Vector3.Distance(nodes[i], nodes[j]) : float.PositiveInfinity;
            }
        }

        // Static racks allow us to compute shortest distances once for every pair of turns.
        for (int k = 0; k < nodes.Length; k++)
            for (int i = 0; i < nodes.Length; i++)
                for (int j = 0; j < nodes.Length; j++)
                    routeLengths[i, j] = Mathf.Min(routeLengths[i, j], routeLengths[i, k] + routeLengths[k, j]);
    }

    bool Clear(Vector3 from, Vector3 to)
    {
        Vector3 delta = to - from;
        float distance = delta.magnitude;
        if (distance < 0.001f)
            return true;
        var ray = new Ray(from, delta);
        foreach (var obstacle in obstacles)
            if (obstacle.IntersectRay(ray, out float hit) && hit <= distance)
                return false;
        return true;
    }

    Vector3 NextTurn(Vector3 target)
    {
        Vector3 from = monster.position;
        charging = Clear(from, target);
        if (charging)
            return target;

        // Include the distance from each end of the route to the nearest clear aisle.
        for (int i = 0; i < nodes.Length; i++)
            approachCosts[i] = Clear(nodes[i], target)
                ? Vector3.Distance(nodes[i], target) : float.PositiveInfinity;

        float best = float.PositiveInfinity;
        Vector3 turn = from;
        for (int i = 0; i < nodes.Length; i++)
        {
            float firstLeg = Vector3.Distance(from, nodes[i]);
            if (firstLeg < 0.01f || firstLeg >= best || !Clear(from, nodes[i]))
                continue;

            for (int j = 0; j < nodes.Length; j++)
            {
                float cost = firstLeg + routeLengths[i, j] + approachCosts[j];
                if (cost < best)
                {
                    best = cost;
                    turn = nodes[i];
                }
            }
        }
        return turn;
    }
}
