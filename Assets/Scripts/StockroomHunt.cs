using System.Collections.Generic;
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
    public float chaseSpeed = 2.3f;

    private BoxCollider room;
    private Vector3 spawn;
    private Quaternion spawnRotation;
    private Bounds[] obstacles;
    private Vector3[] nodes;
    private List<int>[] neighbours;
    private bool[] visited;
    private readonly Queue<int> frontier = new Queue<int>();
    private PlayableGraph graph;
    private AnimationClipPlayable stride;
    private Vector3 destination;
    private float repathAt;
    private float resumeAt;
    private bool hunting;
    private int collected;

    void Start()
    {
        room = GetComponent<BoxCollider>();
        spawn = monster.position;
        spawnRotation = monster.rotation;
        prompt.gameObject.SetActive(false);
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

        bool inside = room.bounds.Contains(player.transform.position);
        if (collected == kits.Length)
        {
            if (!inside || Time.time >= resumeAt)
            {
                prompt.gameObject.SetActive(false);
                enabled = false;
            }
            return;
        }

        if (!inside)
        {
            if (hunting)
            {
                hunting = false;
                prompt.gameObject.SetActive(false);
                ResetHunt();
            }
            return;
        }

        if (!hunting)
        {
            hunting = true;
            prompt.gameObject.SetActive(true);
            resumeAt = Time.time + 1f;
        }

        Vector3 target = player.transform.position;
        target.y = spawn.y;
        if (Time.time >= resumeAt)
        {
            if (!graph.IsPlaying())
                graph.Play();
            if (stride.GetTime() >= run.length)
                stride.SetTime(stride.GetTime() % run.length);

            if (Time.time >= repathAt)
            {
                destination = NextTurn(target);
                repathAt = Time.time + 0.1f;
            }

            Vector3 heading = destination - monster.position;
            if (heading.sqrMagnitude > 0.0001f)
            {
                monster.rotation = Quaternion.RotateTowards(monster.rotation,
                    Quaternion.LookRotation(heading), 540f * Time.deltaTime);
                monster.position = Vector3.MoveTowards(monster.position, destination,
                    (chaseSpeed + collected * 0.2f) * Time.deltaTime);
            }

            if ((monster.position - target).sqrMagnitude < 0.95f * 0.95f && Clear(monster.position, target))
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

        if (Time.time >= resumeAt - 1f)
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
                graph.Stop();
                monster.gameObject.SetActive(false);
                prompt.text = "All medical kits recovered. The way out is clear.";
                resumeAt = Time.time + 4f;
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
            // Reserve shoulder clearance on either side of the path.
            obstacles[i].Expand(new Vector3(0.72f, 1f, 0.72f));
        }

        nodes = new Vector3[aisles.childCount];
        neighbours = new List<int>[nodes.Length];
        visited = new bool[nodes.Length];
        for (int i = 0; i < nodes.Length; i++)
        {
            nodes[i] = aisles.GetChild(i).position;
            neighbours[i] = new List<int>();
            for (int j = 0; j < i; j++)
            {
                if (!Clear(nodes[i], nodes[j]))
                    continue;
                neighbours[i].Add(j);
                neighbours[j].Add(i);
            }
        }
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

    // Search back from all visible approaches to the player, then cut clear corners.
    Vector3 NextTurn(Vector3 target)
    {
        if (Clear(monster.position, target))
            return target;

        frontier.Clear();
        for (int i = 0; i < nodes.Length; i++)
        {
            visited[i] = Clear(nodes[i], target);
            if (visited[i])
                frontier.Enqueue(i);
        }

        while (frontier.Count > 0)
        {
            int i = frontier.Dequeue();
            if (Clear(monster.position, nodes[i]))
                return nodes[i];
            foreach (int j in neighbours[i])
            {
                if (visited[j])
                    continue;
                visited[j] = true;
                frontier.Enqueue(j);
            }
        }
        return monster.position;
    }
}
