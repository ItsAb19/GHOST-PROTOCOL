using System.Collections.Generic;
using UnityEngine;

namespace GhostProtocol
{
    // Runs after Animator evaluation. The animated skull supplies the inertia for the crown.
    [RequireComponent(typeof(SkinnedMeshRenderer))]
    public sealed class ExaminerRig : MonoBehaviour
    {
        private sealed class Eye
        {
            public Transform ball, upper, lower;
            public Vector3 axis;
            public float nextBlink;
        }

        private sealed class Segment
        {
            public Transform joint;
            public Vector3 rest, angle, velocity;
        }

        private static readonly int Fall = Shader.PropertyToID("_Fall");
        private readonly Eye[] eyes = new Eye[8];
        private readonly Segment[,] strands = new Segment[14, 7];
        private MaterialPropertyBlock surface;
        private SkinnedMeshRenderer skin;
        private Transform skull;
        private Quaternion gaze = Quaternion.identity;
        private Vector3 previousForward, inertia;
        private float clock;
        private LineRenderer[] remnants;

        public Vector3 Face => skull.TransformPoint(new Vector3(0, .136f, .12f));

        private void Awake()
        {
            surface = new MaterialPropertyBlock();
            skin = GetComponent<SkinnedMeshRenderer>();
            var joints = new Dictionary<string, Transform>();
            foreach (Transform joint in skin.bones)
                joints.Add(joint.name, joint);

            skull = joints["Skull"];
            previousForward = skull.forward;
            float[] yaw = { -22.75f, 18.34f, -22.98f, 20.63f, -57.4f, 59.6f, -68.2f, 67.8f };
            for (int i = 0; i < eyes.Length; i++)
            {
                eyes[i] = new Eye
                {
                    ball = joints["Eye" + i],
                    upper = joints["Upper" + i],
                    lower = joints["Lower" + i],
                    axis = Quaternion.Euler(0, yaw[i], 0) * Vector3.right,
                    nextBlink = 1 + i * .62f
                };
            }

            for (int i = 0; i < strands.GetLength(0); i++)
            for (int j = 0; j < strands.GetLength(1); j++)
            {
                Transform joint = joints[$"Thread{i:00}_{j}"];
                strands[i, j] = new Segment { joint = joint, rest = joint.localPosition };
            }
        }

        public void Pose(Vector3 target, float headAttention, float eyeAttention,
                         bool focused, float aggression, float collapse, float delta)
        {
            clock += delta;
            Vector3 direction = skull.parent.InverseTransformDirection(target - Face);
            float yaw = Mathf.Clamp(Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg, -142, 142);
            float pitch = -Mathf.Asin(Mathf.Clamp(direction.normalized.y, -.47f, .58f)) * Mathf.Rad2Deg;
            var desired = Quaternion.Euler(pitch * headAttention, yaw * headAttention, 0);
            gaze = Quaternion.Slerp(gaze, desired, 1 - Mathf.Exp(-delta * (focused ? 11 : 4.2f)));
            // Animator keys the local skull rotation on every frame, including the watching pose.
            skull.localRotation = gaze * skull.localRotation;
            for (int i = 0; i < eyes.Length; i++)
            {
                Eye e = eyes[i];
                Vector3 look = skull.InverseTransformDirection(target - e.ball.position);
                Vector3 socket = Vector3.Cross(e.axis, Vector3.up);
                float drift = focused ? 0 : 7 * Mathf.Sin(clock * 2.12f + 2.9f * i);
                var rotation = Quaternion.FromToRotation(socket, look.normalized);
                rotation = Quaternion.RotateTowards(Quaternion.identity, rotation, focused ? 65 : 39);
                e.ball.localRotation = Quaternion.Slerp(e.ball.localRotation,
                    Quaternion.Slerp(Quaternion.identity, rotation * Quaternion.Euler(drift, -drift, 0), eyeAttention),
                    1 - Mathf.Exp(-delta * (focused ? 14 : 6 + i)));

                float phase = (clock - e.nextBlink) / .21f;
                if (phase > 1) e.nextBlink = clock + 1.9f + 4 * Mathf.PerlinNoise(i + .3f, clock);
                float blink = focused ? 0 : Mathf.Sin(Mathf.PI * Mathf.Clamp01(phase));
                e.upper.localRotation = Quaternion.AngleAxis(blink * 107, e.axis);
                e.lower.localRotation = Quaternion.AngleAxis(-blink * 88, e.axis);
            }

            float dt = Mathf.Min(delta, .033f);
            inertia = Vector3.Lerp(inertia, skull.InverseTransformDirection(previousForward - skull.forward),
                                   1 - Mathf.Exp(-dt * 12));
            previousForward = skull.forward;

            for (int i = 0; i < strands.GetLength(0); i++)
            {
                Vector3 lag = new Vector3(inertia.y, -inertia.x, inertia.x) * 115;
                for (int j = 0; j < strands.GetLength(1); j++)
                {
                    var s = strands[i, j];
                    float wave = clock * (1.8f + .27f * (i % 5)) + i * 2.74f - j * .86f;
                    float amp = (2.6f + 1.05f * j) * (1 + aggression * .85f);
                    var bend = new Vector3(Mathf.Sin(wave), Mathf.Cos(wave * .76f),
                        Mathf.Sin(wave * 1.29f + .5f)) * amp;
                    bend += aggression * new Vector3(7 * Mathf.Sin(clock * 17 + j), 0, 9 * Mathf.Sin(clock * 14 + i - j));
                    bend += Vector3.ClampMagnitude(lag, 12) + collapse * new Vector3(14, i % 2 == 0 ? 15 : -15, 12);
                    s.velocity += ((bend - s.angle) * 170 - s.velocity * 15) * dt;
                    s.angle += s.velocity * dt;
                    lag = s.velocity * -.045f;
                    s.joint.localRotation = Quaternion.Euler(s.angle);
                    if (j > 0) s.joint.localPosition = s.rest * (1 + .46f * aggression + .34f * collapse);
                }
            }

            if (collapse > 0)
            {
                surface.SetFloat(Fall, collapse);
                skin.SetPropertyBlock(surface);
                Unravel(collapse);
            }
        }

        private void Unravel(float collapse)
        {
            if (collapse < .12f) return;
            const int points = 28;
            if (remnants == null)
            {
                // Reuse the same pitch as the animated crown for the strands left by the suit.
                Material pitch = skin.sharedMaterials[3];
                remnants = new LineRenderer[14];
                for (int i = 0; i < remnants.Length; i++)
                {
                    var strand = new GameObject("Filament " + i).AddComponent<LineRenderer>();
                    strand.transform.SetParent(transform, false);
                    strand.sharedMaterial = pitch;
                    strand.generateLightingData = true;
                    strand.positionCount = points;
                    strand.startWidth = .033f;
                    strand.endWidth = .001f;
                    strand.numCornerVertices = 2;
                    remnants[i] = strand;
                }
            }

            float loosen = Mathf.SmoothStep(0, 1, (collapse - .12f) / .55f);
            float sink = Mathf.SmoothStep(0, 1, (collapse - .62f) / .38f);
            Vector3 foot = transform.position + Vector3.up * .014f;
            for (int i = 0; i < remnants.Length; i++)
            {
                var strand = remnants[i];
                strand.widthMultiplier = loosen * (1 - sink) * (.7f + .25f * (i % 4));
                Vector3 root = Vector3.Lerp(strands[i, 0].joint.position, foot, sink);
                for (int j = 0; j < points; j++)
                {
                    float u = (float)j / (points - 1);
                    float theta = i * 2.4f + u * (5 + i % 4) + clock * (i % 2 == 0 ? 4 : -3);
                    float radius = (.24f + .065f * Mathf.Sin(u * 18 + i + clock * 5)) * Mathf.Sin(u * 2.2f);
                    Vector3 coil = new Vector3(Mathf.Cos(theta), 0, Mathf.Sin(theta)) * radius;
                    strand.SetPosition(j, Vector3.Lerp(root, foot, u) + coil * (1 - sink));
                }
            }
        }
    }
}
