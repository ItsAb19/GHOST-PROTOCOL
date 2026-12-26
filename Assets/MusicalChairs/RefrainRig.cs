using UnityEngine;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;

// The Refrain mesh has rigid mirror plates, with separate rods for each limb.
// Bind one shared runtime copy so the original asset and materials stay intact.
internal sealed class RefrainRig
{
    public enum Motion { Idle, Walk, Rush, Blocked, Brace, Push, Stumble, Sit }
    public Motion motion;
    public float stunned;
    readonly Transform[] bones = new Transform[13];
    readonly Transform poseRoot;
    readonly CapsuleCollider body;
    readonly float height;
    float cycle, sit, drive, stride, brace, thrust, flinch, reel;

    public RefrainRig(Transform root, ref Mesh skin)
    {
        body = root.GetComponent<CapsuleCollider>();
        height = body.height;
        cycle = root.position.x + root.position.z;
        var original = root.GetComponent<MeshRenderer>();
        poseRoot = new GameObject("Visual pose").transform;
        poseRoot.SetParent(root,false);
        for (int i = 0; i < bones.Length; i++)
        {
            bones[i] = new GameObject("Joint " + i).transform;
            bones[i].SetParent(poseRoot, false);
        }
        bones[0].localPosition = new V(0, 2.05f, 0);
        for (int side = 0; side < 2; side++)
        {
            int s = side * 2 - 1, k = 1 + side * 6;
            bones[k].localPosition = new V(s*.61f, 2.03f, 0);
            bones[k+1].localPosition = new V(s*1.13f, 1.58f, -.22f);
            bones[k+2].localPosition = new V(s*1.02f, .76f, .32f);
            bones[k+3].localPosition = new V(s*.3f, 1.51f, 0);
            bones[k+4].localPosition = new V(s*.55f, .87f, .23f);
            bones[k+5].localPosition = new V(s*.42f, .13f, -.15f);
        }
        if (!skin)
        {
            skin = Object.Instantiate(root.GetComponent<MeshFilter>().sharedMesh);
            var weights = new BoneWeight[skin.vertexCount];
            var bind = new Matrix4x4[bones.Length];
            for (int i = 0; i < bones.Length; i++)
                bind[i] = Matrix4x4.Translate(-bones[i].localPosition);
            for (int i = 0; i < weights.Length; i++) weights[i].weight0 = 1;
            // Each eight-sided capped rod contains 96 triangle vertices.
            // The two batches follow the eye geometry on each side.
            for (int side = 0; side < 2; side++)
            {
                int start = side == 0 ? 42252 : 45156;
                void Assign(int rod, int count, int joint)
                {
                    for (int i = start + rod*96; i < start + (rod+count)*96; i++)
                        weights[i].boneIndex0 = 1 + side*6 + joint;
                }
                Assign(0,3,0); Assign(3,3,1); Assign(6,3,3); Assign(9,3,4);
                Assign(12,1,0); Assign(13,11,2); Assign(24,3,5);
            }
            skin.bindposes = bind;
            skin.boneWeights = weights;
        }
        var visual = new GameObject("Articulated mirror").AddComponent<SkinnedMeshRenderer>();
        visual.transform.SetParent(poseRoot, false);
        visual.sharedMaterial = original.sharedMaterial;
        visual.bones = bones;
        visual.rootBone = poseRoot;
        visual.sharedMesh = skin;
        visual.localBounds = new Bounds(V.up*1.5f, new V(4,4,5));
        original.enabled = false;
    }

    // Compress only the distant part of the final lap. Leave the physics root
    // and all race distances intact, and align the mesh before player contact.
    public void FrameFinalSeat(Transform chair, V player, float blend)
    {
        if (!poseRoot) return;
        if (!chair)
        {
            poseRoot.localPosition = V.zero;
            return;
        }
        V origin = poseRoot.parent.position;
        V toward = chair.position - origin;
        toward.y = 0;
        player.y = origin.y;
        float excess = Max(0, toward.magnitude - 1.6f);
        float shift = excess * excess / (excess + 1.25f);
        // Never bring the visual into push range while its collider is farther away.
        float space = Max(0, V.Distance(origin,player) - 1.85f);
        poseRoot.position = origin + toward.normalized * Min(space, shift*blend);
    }

    public void Animate(float dt)
    {
        float Blend(float from, Motion pose, float speed) =>
            MoveTowards(from, motion == pose ? 1 : 0, dt*speed);
        sit = Blend(sit, Motion.Sit, 2.65f);
        drive = Blend(drive, Motion.Rush, 8);
        stride = MoveTowards(stride, motion == Motion.Walk || motion == Motion.Rush ? 1 : 0, dt*8);
        brace = Blend(brace, Motion.Brace, 8);
        thrust = Blend(thrust, Motion.Push, 15);
        flinch = Blend(flinch, Motion.Blocked, 10);
        reel = Blend(reel, Motion.Stumble, 6);
        cycle += dt * (2.2f + 10*stride + 6*drive);
        float low = SmoothStep(0,1,sit);
        float bob = .03f*Sin(cycle) + stride*.075f*Abs(Sin(cycle));
        V shift = new V(.04f*Sin(cycle*.5f) + .16f*reel*Sin(cycle*4),
            bob - .63f*low - .13f*brace - .12f*drive - .18f*reel,
            .17f*drive - .13f*brace + .24f*thrust - .2f*(flinch+reel));
        bones[0].localPosition = V.up*2.05f + shift;
        bones[0].localRotation = Quaternion.Euler(4*Sin(cycle)+15*drive-16*brace+20*thrust-24*reel,
            9*Sin(cycle*.57f), 5*Cos(cycle)+19*reel-12*flinch);
        float h = height - .63f*low;
        if (!Approximately(body.height,h)) { body.height = h; body.center = V.up*(h*.5f); }

        for (int side = 0; side < 2; side++)
        {
            int s = side*2-1, k = 1+side*6;
            float swing = s*Sin(cycle)*stride;
            V shoulder = new V(s*.61f,2.03f,0) + shift;
            Quaternion upper = Quaternion.Euler(swing*(30+18*drive)-28*low+21*brace-80*thrust-22*flinch,
                -s*38*thrust, s*(reel*63+flinch*14));
            Quaternion lower = Quaternion.Euler(swing*24-22*drive-53*brace-49*thrust-27*low-21*flinch,
                -s*15*thrust, s*(reel*43+brace*13));
            V elbow = shoulder + upper*new V(s*.52f,-.45f,-.22f);
            V wrist = elbow + lower*new V(-s*.11f,-.82f,.54f);
            bones[k].SetLocalPositionAndRotation(shoulder,upper);
            bones[k+1].SetLocalPositionAndRotation(elbow,lower);
            bones[k+2].SetLocalPositionAndRotation(wrist,Quaternion.Euler(-80*thrust-40*brace,0,12*s*Sin(cycle)));

            // Solve the knee between the moving hip and a planted or swinging foot.
            V hip = new V(s*.3f,1.51f,0) + shift;
            float lift = Max(0,s*Cos(cycle))*stride;
            V foot = new V(s*.42f,.13f+lift*(.21f+.12f*drive),
                -.09f + swing*(.36f+.12f*drive) + .83f*low);
            V thigh = new V(s*.25f,-.64f,.23f), shin = new V(-s*.13f,-.74f,-.38f);
            V axis = (foot-hip).normalized;
            float length = Min((foot-hip).magnitude,thigh.magnitude+shin.magnitude-.001f);
            float along = (length*length+thigh.sqrMagnitude-shin.sqrMagnitude)/(2*length);
            V bend = V.ProjectOnPlane(new V(s*.45f,0,1),axis).normalized;
            V knee = hip + axis*along + bend*Sqrt(Max(0,thigh.sqrMagnitude-along*along));
            foot = hip + axis*length;
            bones[k+3].SetLocalPositionAndRotation(hip,Quaternion.FromToRotation(thigh,knee-hip));
            bones[k+4].SetLocalPositionAndRotation(knee,Quaternion.FromToRotation(shin,foot-knee));
            bones[k+5].SetLocalPositionAndRotation(foot,Quaternion.Euler(-14*lift,0,0));
        }
    }
}
