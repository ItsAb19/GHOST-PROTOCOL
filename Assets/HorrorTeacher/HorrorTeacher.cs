using UnityEngine;

namespace GhostProtocol
{
    [RequireComponent(typeof(Animator), typeof(ExaminerRig))]
    public sealed class HorrorTeacher : MonoBehaviour
    {
        [Header("Stage offsets in metres from the desk mark")]
        [SerializeField] private Vector3 roomCenter = new Vector3(-3.83f, 1.72f, -1.76f);
        [SerializeField] private Vector3 roomSize = new Vector3(11.56f, 3.4f, 6.94f);
        [SerializeField] private Vector3 corner = new Vector3(0, 0, -1.93f);
        [SerializeField] private Vector3 front = new Vector3(-2.77f, 0, -1.93f);
        [SerializeField] private Vector3 paperView = new Vector3(-4.81f, 1.55f, -1.93f);
        [Header("Practical lights")]
        public Light faceLight, aisleLight;
        [Header("Sound")]
        public AudioClip breath, hush, shoe, crack, nails, pulse, whisper, scream;

        private enum Phase { Waiting, Entry, Observing, Test, Silence, Scare, Dissolving, Gone }
        private Phase phase;
        private Animator animator;
        private ExaminerRig rig;
        private AudioSource voice, effects, heart, lungs;
        private Transform player;
        private Camera eye;
        private Renderer playerMesh;
        private bool hiddenPlayer;
        private Vector3 initialCameraPosition;
        private Quaternion initialCameraRotation;
        private float initialNear, initialFov;
        private bool framing;
        private Vector3 home;
        private Quaternion away;
        private Bounds room;
        private float distance, bend, limit, elapsed, beat, rest, rage, urgency, gait;
        private float patrolGoal, approachGoal, nextMove, scratchAt, nextBreath, nextHush;
        private float head, eyes, agitation;
        private bool finalQuestion, returning;
        private string motion;
        public bool DeathReady => phase == Phase.Gone;
        public bool ShowingPass => phase == Phase.Dissolving;

        public void Bind(Transform subject)
        {
            player = subject;
            eye = subject.GetComponentInChildren<Camera>();
            playerMesh = subject.GetComponent<Renderer>();
        }

        private AudioSource Source(float spatial)
        {
            var a = gameObject.AddComponent<AudioSource>();
            a.playOnAwake = false;
            a.spatialBlend = spatial;
            a.dopplerLevel = 0;
            a.minDistance = 2f;
            a.maxDistance = 14f;
            return a;
        }

        private void Awake()
        {
            animator = GetComponent<Animator>();
            animator.updateMode = AnimatorUpdateMode.UnscaledTime;
            rig = GetComponent<ExaminerRig>();
            home = transform.position;
            away = transform.rotation;
            room = new Bounds(home + roomCenter, roomSize);
            bend = corner.magnitude;
            limit = bend + (front - corner).magnitude;
            voice = Source(.12f);
            effects = Source(.69f);
            heart = Source(0);
            lungs = Source(.74f);
            faceLight.enabled = aisleLight.enabled = false;
            animator.Play("Idle");
        }

        private void Play(string state, float blend = .21f)
        {
            animator.speed = state == "Drag" ? (phase == Phase.Test ? .62f + urgency * .35f : 1.32f) : 1;
            if (motion == state) return;
            motion = state;
            animator.CrossFadeInFixedTime(state, blend, 0, 0);
        }

        private void Begin(Phase state)
        {
            phase = state;
            elapsed = 0;
        }

        public void OpenPaper()
        {
            Begin(Phase.Test);
            finalQuestion = false;
            approachGoal = Mathf.Max(distance + .24f, limit - .96f);
            beat = .1f;
            rest = rage = urgency = 0;
            head = eyes = 1;
            framing = true;
            initialCameraPosition = eye.transform.localPosition;
            initialCameraRotation = eye.transform.localRotation;
            initialNear = eye.nearClipPlane;
            initialFov = eye.fieldOfView;
            eye.nearClipPlane = .035f;
            if (playerMesh)
            {
                hiddenPlayer = playerMesh.forceRenderingOff;
                playerMesh.forceRenderingOff = true;
            }
            effects.Stop();
            lungs.Stop();
            voice.Stop();
            voice.PlayOneShot(whisper, .78f);
            nextHush = 9f;
            nextBreath = 3.6f;
        }

        public void Answer(bool correct, bool final)
        {
            finalQuestion = final;
            rest = correct ? 1.45f : 0;
            rage = correct ? 0 : 1.02f;
            if (!correct)
            {
                approachGoal = Mathf.Min(limit, approachGoal + .32f);
                effects.pitch = 1;
                effects.PlayOneShot(crack, .89f);
                Play("Anger", .06f);
            }
        }

        public void Countdown(float seconds)
        {
            urgency = seconds <= 10 ? Mathf.Lerp(1, .72f, seconds * .1f) : 0;
        }

        public void EndPaper(bool passed)
        {
            Begin(passed ? Phase.Dissolving : Phase.Silence);
            StopSound();
            if (passed)
            {
                Play("Unravel", .25f);
                lungs.pitch = .65f;
                lungs.PlayOneShot(breath, .43f);
            }
            else
            {
                finalQuestion = true;
                Play("Watching", .1f);
            }
        }

        private void StopSound()
        {
            voice.Stop();
            lungs.Stop();
            heart.Stop();
            effects.Stop();
        }

        public void ReleaseView()
        {
            if (!framing) return;
            framing = false;
            if (eye)
            {
                eye.transform.SetLocalPositionAndRotation(initialCameraPosition, initialCameraRotation);
                eye.nearClipPlane = initialNear;
                eye.fieldOfView = initialFov;
            }
            if (playerMesh) playerMesh.forceRenderingOff = hiddenPlayer;
        }

        private void OnDisable() => ReleaseView();

        private void LeaveClass()
        {
            Begin(Phase.Waiting);
            StopSound();
            faceLight.enabled = aisleLight.enabled = false;
            distance = patrolGoal = gait = head = eyes = agitation = 0;
            transform.SetPositionAndRotation(home, away);
            Play("Idle");
        }

        private void Update()
        {
            if (!player || !eye || phase == Phase.Gone) return;
            if (phase <= Phase.Observing)
            {
                if (!room.Contains(player.position))
                {
                    if (phase != Phase.Waiting) LeaveClass();
                    return;
                }
                if (phase == Phase.Waiting)
                {
                    Begin(Phase.Entry);
                    nextBreath = .23f;
                    nextHush = 5;
                    returning = false;
                }
            }

            float dt = Mathf.Min(.07f, Time.unscaledDeltaTime);
            elapsed += dt;
            float fury = 0;
            switch (phase)
            {
                case Phase.Entry:
                    eyes = Mathf.SmoothStep(0, 1, (elapsed - .25f) / 1.5f);
                    head = Mathf.SmoothStep(0, 1, (elapsed - 1.4f) / 3.5f);
                    float turn = Mathf.SmoothStep(0, 1, (elapsed - 4.45f) / 2.7f);
                    transform.rotation = Quaternion.Euler(0, away.eulerAngles.y + turn * 180, 0);
                    if (elapsed > 7.2f)
                    {
                        Begin(Phase.Observing);
                        scratchAt = .5f;
                        nextMove = 6.4f;
                        nextHush = 9;
                        nextBreath = 1;
                    }
                    break;
                case Phase.Observing:
                    Observe(dt);
                    break;
                case Phase.Test:
                    rest = Mathf.Max(0, rest - dt);
                    rage = Mathf.Max(0, rage - dt);
                    fury = Mathf.Max(urgency, Mathf.Clamp01(5 * rage));
                    bool walking = rest <= 0 && Advance(approachGoal, rage > 0 ? 1.13f : .275f + .16f * urgency, dt);
                    if (rage > 0) Play("Anger", .08f);
                    else if (walking) Play("Drag");
                    else Play("Watching");
                    if (!walking && rest <= 0 && rage <= 0) FaceStudent(dt);
                    beat -= dt;
                    if (beat <= 0)
                    {
                        float near = distance / limit;
                        heart.PlayOneShot(pulse, .22f + near * .43f);
                        beat = Mathf.Lerp(1.04f, .48f, Mathf.Clamp01(near * .83f + .27f * urgency));
                    }
                    break;
                case Phase.Silence:
                    fury = .65f;
                    if (elapsed > .55f)
                    {
                        Begin(Phase.Scare);
                        Play("Lunge", .036f);
                        voice.PlayOneShot(scream, .88f);
                    }
                    break;
                case Phase.Scare:
                    fury = 1;
                    if (elapsed > 1.37f) Vanish();
                    break;
                case Phase.Dissolving:
                    fury = Mathf.Sin(Mathf.Clamp01(elapsed / 3.6f) * Mathf.PI);
                    head = Mathf.Clamp01(1 - elapsed);
                    if (elapsed > 3.62f) Vanish();
                    break;
            }
            if (phase == Phase.Gone) return;
            agitation = Mathf.MoveTowards(agitation, fury, dt * 5);
            if (phase <= Phase.Test) Ambience();
            float lightLevel = phase == Phase.Silence ? .08f :
                phase == Phase.Dissolving ? Mathf.Clamp01(1 - elapsed / 3.6f) : 1;
            float sputter = Mathf.PerlinNoise(2.37f, Time.unscaledTime * 8);
            float flicker = 1 - (.21f + .33f * agitation) * Mathf.SmoothStep(0, 1, (sputter - .48f) * 5);
            faceLight.enabled = aisleLight.enabled = true;
            faceLight.intensity = lightLevel * flicker * (phase == Phase.Scare ? 2.65f : 1.64f);
            aisleLight.intensity = lightLevel * flicker * .94f;
            aisleLight.transform.position = home + new Vector3(-1.57f, 2.76f, -1.82f);
        }

        private void Vanish()
        {
            Begin(Phase.Gone);
            StopSound();
            ReleaseView();
            gameObject.SetActive(false);
        }

        private void Ambience()
        {
            if (elapsed >= nextBreath)
            {
                lungs.pitch = Random.Range(.79f, .96f);
                lungs.PlayOneShot(breath, .29f);
                nextBreath = elapsed + Random.Range(7, 10);
            }
            if (elapsed >= nextHush)
            {
                voice.PlayOneShot(hush, .17f);
                nextHush = elapsed + Random.Range(9, 16);
            }
        }

        private void Observe(float dt)
        {
            Vector3 sight = eye.WorldToViewportPoint(transform.position + Vector3.up * 1.63f);
            bool unseen = sight.z <= 0 || sight.x < -.11f || sight.x > 1.11f;
            if (elapsed >= nextMove && unseen)
            {
                patrolGoal = returning ? 0 : limit - .54f;
                returning = !returning;
                nextMove = elapsed + 11;
            }
            if (unseen && Advance(patrolGoal, .69f, dt))
            {
                Play("Drag");
                scratchAt = elapsed + 1.8f;
                return;
            }

            if (distance < .02f)
            {
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.Euler(0, -90, 0), dt * 90);
                if (elapsed >= scratchAt && Quaternion.Angle(transform.rotation, Quaternion.Euler(0, -90, 0)) < 5)
                {
                    Play("Tap", .36f);
                    effects.pitch = 1;
                    effects.PlayOneShot(nails, .49f);
                    scratchAt = elapsed + 9;
                }
                if (motion == "Tap" && scratchAt - elapsed > 6.32f) return;
            }
            Play(Mathf.Repeat(elapsed, 11) < 5.2f ? "Watching" : "Idle", .32f);
        }

        // The measured L-shaped route clears the office desk, chair backs and wall.
        private bool Advance(float goal, float speed, float dt)
        {
            if (Mathf.Abs(goal - distance) < .001f) return false;
            float step = Mathf.MoveTowards(distance, goal, speed * dt);
            Vector3 point = home + (step <= bend ? Vector3.Lerp(Vector3.zero, corner, step / bend)
                : Vector3.Lerp(corner, front, (step - bend) / (limit - bend)));
            Vector3 dir = point - transform.position;
            if (dir.sqrMagnitude < 1e-9f) return false;
            if (phase == Phase.Observing && Vector3.Distance(point + Vector3.up, player.position) < .93f)
                return false;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(dir), 178 * dt);
            if (Vector3.Dot(transform.forward, dir.normalized) < .8f) return true;
            gait += Mathf.Abs(distance - step);
            transform.position = point;
            distance = step;
            if (gait >= .46f)
            {
                gait -= .46f;
                effects.pitch = Random.Range(.84f, 1.02f);
                effects.PlayOneShot(shoe, .66f);
            }
            return true;
        }

        private void FaceStudent(float dt)
        {
            Vector3 d = eye.transform.position - transform.position;
            d.y = 0;
            if (d.sqrMagnitude > .001f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d), 120 * dt);
        }

        private void LateUpdate()
        {
            if (!eye || phase == Phase.Waiting || phase == Phase.Gone) return;
            float dt = Time.unscaledDeltaTime;
            Vector3 mark = home + paperView;
            float dissolve = phase == Phase.Dissolving ? Mathf.SmoothStep(0, 1, elapsed / 3.6f) : 0;
            if (framing)
            {
                Vector3 subject = transform.position + Vector3.up * 2.12f;
                if (phase == Phase.Scare || phase == Phase.Silence)
                {
                    // Stage the lunge along the clear camera axis, never across a desk collider.
                    Vector3 axis = (mark - transform.position).normalized;
                    axis.y = 0;
                    axis.Normalize();
                    transform.rotation = Quaternion.LookRotation(axis);
                    float rush = phase == Phase.Silence ? 0 : Mathf.SmoothStep(0, 1, elapsed / .265f);
                    float tremor = .018f * rush * Mathf.Exp(-Mathf.Abs(elapsed - .29f) * 4);
                    Vector3 close = transform.position + axis * 1.21f + Vector3.up * 1.94f;
                    eye.transform.position = Vector3.Lerp(mark, close, rush) + transform.right * (tremor * Mathf.Sin(elapsed * 77));
                    eye.fieldOfView = Mathf.Lerp(50, 57, rush);
                    subject = Vector3.Lerp(subject, rig.Face, rush);
                }
                else
                {
                    eye.transform.position = mark;
                    eye.fieldOfView = Mathf.Lerp(33, 51, distance / limit);
                    float distanceToFace = Vector3.Distance(mark, subject);
                    subject.y -= distanceToFace * Mathf.Tan(eye.fieldOfView * .5f * Mathf.Deg2Rad) * .52f;
                    subject.y -= .42f * dissolve;
                }
                eye.transform.LookAt(subject);
            }
            rig.Pose(eye.transform.position, head, eyes, finalQuestion, agitation, dissolve, dt);
            faceLight.transform.position = rig.Face + (eye.transform.position - rig.Face).normalized * .73f
                + Vector3.up * .31f - eye.transform.right * .4f;
            if (phase == Phase.Scare) eye.transform.LookAt(rig.Face);
        }
    }
}
