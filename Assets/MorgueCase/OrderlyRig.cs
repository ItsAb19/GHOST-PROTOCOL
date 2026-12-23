using UnityEngine;
using static UnityEngine.Mathf;

// The mortuary instance shares its two original meshes with the diner. Bind private
// copies so neither the source geometry nor the other instance is animated here.
internal sealed class OrderlyRig
{
    const int Base = 0, Spine = 1, Neck = 2, Skull = 3, Jaw = 4, Left = 5, Right = 9;
    readonly Transform[] bones = new Transform[13];
    readonly Transform root;
    readonly Mesh[] meshes = new Mesh[2];
    readonly Vector3 jawRest;
    readonly Vector3 neckRest;

    public Vector3 Mouth => bones[Skull].TransformPoint(new Vector3(.018f, -.048f, .132f));

    public OrderlyRig(Transform actor)
    {
        root = actor;
        bones[Base] = actor;
        Bone(Spine, Base, "Chest", new Vector3(0, 1.19f, -.035f));
        Bone(Neck, Spine, "Throat", new Vector3(0, 2.105f, -.053f));
        Bone(Skull, Neck, "Occiput", new Vector3(0, 2.31f, .012f));
        Bone(Jaw, Skull, "Mandible", new Vector3(.017f, 2.299f, .09f));
        jawRest = bones[Jaw].localPosition;
        neckRest = bones[Neck].localPosition;
        for (int side = -1; side <= 1; side += 2)
        {
            int i = side < 0 ? Left : Right;
            string prefix = side < 0 ? "L " : "R ";
            Bone(i, Spine, prefix + "Shoulder", new Vector3(.288f * side, 2.012f, -.038f));
            Bone(i+1, i, prefix + "Elbow", new Vector3(.488f * side, 1.729f, -.035f));
            Bone(i+2, i+1, prefix + "Wrist", new Vector3(.609f * side, 1.467f, .019f));
            Bone(i+3, i+2, prefix + "Talons", new Vector3(.64f * side, 1.012f, .108f));
        }

        Bind(root.Find("Uniform"), 0);
        Bind(root.Find("Neck/Bandaged Head"), 1);
    }

    void Bone(int index, int parent, string label, Vector3 point)
    {
        Transform joint = new GameObject(label).transform;
        joint.SetParent(bones[parent], false);
        joint.position = root.TransformPoint(point);
        bones[index] = joint;
    }

    static float Ramp(float a, float b, float x) => SmoothStep(0, 1, InverseLerp(a, b, x));

    static BoneWeight Mix(int a, int b, float w) => new BoneWeight
    {
        boneIndex0 = a, boneIndex1 = b, weight0 = 1 - w, weight1 = w
    };

    static BoneWeight Weight(Vector3 p, bool face)
    {
        // The jaw hangs diagonally. Keep both rows of teeth rigid while the cheek stretches.
        if (face)
        {
            float height = p.y - .32f * p.x;
            return Mix(Skull, Jaw, Ramp(2.306f, 2.22f, height) * Ramp(.01f, .092f, p.z));
        }

        float x = Abs(p.x);
        if (x > (p.y > 1.75f ? .30f : .36f))
        {
            int arm = p.x < 0 ? Left : Right;
            if (p.y > 1.823f) return Mix(Spine, arm, Ramp(.3f, .405f, x));
            if (p.y > 1.59f) return Mix(arm, arm+1, Ramp(1.823f, 1.627f, p.y));
            if (p.y > 1.25f) return Mix(arm+1, arm+2, Ramp(1.54f, 1.39f, p.y));
            return Mix(arm+2, arm+3, Ramp(1.23f, .78f, p.y));
        }
        if (p.y > 2.04f) return Mix(Spine, Neck, Ramp(2.09f, 2.23f, p.y));
        return Mix(Base, Spine, Ramp(.97f, 1.53f, p.y));
    }

    void Bind(Transform part, int index)
    {
        var mesh = meshes[index] = Object.Instantiate(part.GetComponent<MeshFilter>().sharedMesh);
        var points = mesh.vertices;
        var weights = new BoneWeight[points.Length];
        for (int i = 0; i < points.Length; i++) weights[i] = Weight(points[i], index == 1);
        var poses = new Matrix4x4[bones.Length];
        for (int i = 0; i < poses.Length; i++) poses[i] = bones[i].worldToLocalMatrix * root.localToWorldMatrix;
        mesh.bindposes = poses;
        mesh.boneWeights = weights;

        var original = part.GetComponent<MeshRenderer>();
        var skin = new GameObject(part.name + " (posed)").AddComponent<SkinnedMeshRenderer>();
        skin.transform.SetParent(root, false);
        skin.sharedMaterial = original.sharedMaterial;
        skin.bones = bones;
        skin.rootBone = root;
        skin.sharedMesh = mesh;
        skin.localBounds = new Bounds(new Vector3(0, 1.4f, .55f), new Vector3(3.8f, 3.35f, 3.8f));
        original.enabled = false;
    }

    public void Dispose()
    {
        foreach (var mesh in meshes) if (mesh) Object.Destroy(mesh);
    }

    public void Pose(float time, float yaw, float pitch, float tension, float coil, float strike, float recoil, float bite = 0)
    {
        float breath = Sin(time * 1.78f) + .29f * Sin(time * 3.56f + .6f);
        float tick = Repeat(time, 6.7f);
        float twitch = Exp(-Pow((tick - 3.1f) * 22, 2)) - .6f * Exp(-Pow((tick - 3.22f) * 26, 2));
        float still = 1 - coil;
        float tilt = still * (6 * Sin(.86f * time) + 8 * twitch);
        float reach = strike - recoil * .08f + bite * .09f;
        float bow = 5 + still * (1.6f * breath + tension * 4) - coil * 7 + reach * 37;
        bones[Spine].localRotation = Quaternion.Euler(bow, yaw * .26f, tilt * .26f - coil * 5 + 6 * strike);
        bones[Neck].localPosition = neckRest + Vector3.up * (.012f * breath * still - .035f * coil + .044f * reach);
        bones[Neck].localRotation = Quaternion.Euler(still * 3 + 17 * coil - 19 * strike, yaw * .32f, tilt * .42f);
        bones[Skull].localRotation = Quaternion.Euler(pitch - .65f * bow - coil * 23 + 16 * strike + 4 * recoil + 11 * bite,
            yaw * .42f + 13 * coil - 13 * strike + 5 * recoil, tilt + coil * 19 - 32 * strike - 7 * recoil + 13 * bite);
        float shut = .86f - still * (.07f * breath + tension * .21f + .13f * twitch) - 1.02f * strike + .1f * recoil + .57f * bite;
        bones[Jaw].localPosition = jawRest + new Vector3(-.026f, .083f, -.009f) * shut;
        bones[Jaw].localRotation = Quaternion.Euler(-7 * shut, 0, 0);
        Arm(Left, -1, time, tension, coil, strike, recoil);
        Arm(Right, 1, time, tension, coil, strike, recoil);
    }

    void Arm(int i, float side, float t, float tension, float coil, float reach, float recoil)
    {
        float swing = Sin(t * 1.74f + side * 1.17f);
        float lead = side < 0 ? reach : reach * reach;
        float flex = .5f + .5f * Sin(t * 2.12f + side + Sin(t * 3.1f));
        // Lift the blades at different speeds. Roll each wrist outward as it passes
        // the face so both hands close around the camera without crossing the lens.
        float lift = side < 0 ? coil : coil * coil;
        void Turn(int joint, Vector3 rest, Vector3 ready, Vector3 grab)
        {
            Vector3 pose = Vector3.Lerp(Vector3.Lerp(rest, ready, lift), grab, lead);
            bones[i + joint].localRotation = Quaternion.Euler(pose.x, pose.y * side, pose.z * side);
        }
        Turn(0, new Vector3(2 * swing - 3, -3, -7 + swing * 3),
            new Vector3(-31, -3, 21), new Vector3(-106 - 4 * recoil, -33, 0));
        Turn(1, new Vector3(-9 - 6 * flex - tension * 9, -8, -4),
            new Vector3(-56, -10, -13), new Vector3(-46, -10, -8));
        Turn(2, new Vector3(6 + swing * 5, 16 * flex - 7, -4 * tension),
            new Vector3(-19, 13, -7), new Vector3(5, 0, 25 + recoil * 6));
        Turn(3, new Vector3(5 * swing, 0, -4 - 7 * flex),
            new Vector3(-14, 0, -2), new Vector3(-12, 0, 3));
    }
}

