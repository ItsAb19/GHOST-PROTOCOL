using UnityEngine;
using static UnityEngine.Mathf;

// All timing is relative to the unscaled case UI. The body stays in its clear
// space beside the cabinets, even when the player selects the farthest tray.
internal sealed class OrderlyEncounter
{
    const float Rush = .79f;
    const float Contact = 1.02f;
    public const float Duration = 2.24f;

    readonly MorgueIdentification scene;
    readonly Camera camera;
    readonly Transform actor;
    readonly OrderlyRig rig;
    readonly Light cold, warning;
    readonly AudioSource sound;
    Texture2D vignette;
    readonly Vector3 lightStart;
    readonly float lightStrength;
    Vector3 cameraStart;
    Quaternion rotationStart;
    float fieldOfView, nearClip, clock, yaw, pitch, tension;
    bool attacking, struck;
    Renderer player;
    bool wasHidden;
    float blackout;

    public OrderlyEncounter(MorgueIdentification owner, Camera eye)
    {
        scene = owner;
        camera = eye;
        actor = owner.orderly;
        rig = new OrderlyRig(actor);
        warning = owner.warningLight;
        lightStart = warning.transform.localPosition;
        lightStrength = warning.intensity;
        cold = new GameObject("Mortuary examination light").AddComponent<Light>();
        cold.transform.SetParent(actor, false);
        cold.transform.localPosition = new Vector3(-.58f, 2.59f, .91f);
        cold.color = new Color(.67f, .88f, 1);
        cold.range = 2.9f;
        cold.renderMode = LightRenderMode.ForcePixel;
        cold.enabled = false;
        sound = actor.gameObject.AddComponent<AudioSource>();
        sound.playOnAwake = false;
        sound.spatialBlend = 0;
        player = eye.GetComponentInParent<CharacterController>()?.GetComponent<Renderer>();
    }

    public void Watch(bool inside)
    {
        if (!inside && tension < .001f && !cold.enabled) return;
        float dt = Time.unscaledDeltaTime;
        clock += dt;
        bool listening = inside && !scene.Solved;
        var relative = actor.InverseTransformPoint(camera.transform.position) - Vector3.up * 2.28f;
        float aim = Atan2(relative.x, relative.z) * Rad2Deg;
        float down = Atan2(-relative.y, new Vector2(relative.x, relative.z).magnitude) * Rad2Deg;
        float response = 1 - Exp(-dt * (scene.ReadReport ? 4.4f : 2.2f));
        yaw = Lerp(yaw, listening ? Clamp(aim, -73, 73) : 0, response);
        pitch = Lerp(pitch, listening ? Clamp(down, -12, 35) : 22, response);
        tension = MoveTowards(tension, listening && scene.ReadReport ? 1 : 0, dt * 1.8f);
        rig.Pose(clock, yaw, pitch, tension, 0, 0, 0);
        cold.enabled = inside;
        cold.intensity = 1.45f + .22f * tension + .14f * Sin(clock * 3.1f);
    }

    public void DrawAttack()
    {
        if (!vignette)
        {
            const int size = 96;
            vignette = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = new Vector2(x - 47.5f, y - 47.5f).magnitude / 48;
                pixels[y * size + x] = new Color(0, .004f, .008f, .93f * Ease(.26f, 1.19f, d));
            }
            vignette.SetPixels32(pixels);
            vignette.Apply(false, true);
        }
        Rect screen = new Rect(0, 0, Screen.width, Screen.height);
        GUI.DrawTexture(screen, vignette);
        Color tint = GUI.color;
        GUI.color = new Color(0, 0, 0, blackout);
        GUI.DrawTexture(screen, Texture2D.whiteTexture);
        GUI.color = tint;
    }

    public void Begin()
    {
        cameraStart = camera.transform.localPosition;
        rotationStart = camera.transform.localRotation;
        nearClip = camera.nearClipPlane;
        fieldOfView = camera.fieldOfView;
        camera.nearClipPlane = .032f;
        if (player)
        {
            wasHidden = player.forceRenderingOff;
            player.forceRenderingOff = true;
        }
        attacking = true;
        struck = false;
        blackout = 1;
        sound.pitch = .78f;
        if (scene.snap) sound.PlayOneShot(scene.snap, .52f);
    }

    static float Ease(float start, float end, float t) => SmoothStep(0, 1, InverseLerp(start, end, t));

    public void Attack(float t)
    {
        if (!attacking) return;
        // Cut on the first crack. Let the viewer register the held pose before the strike.
        float coil = Ease(.12f, .63f, t);
        float rush = Ease(Rush, Contact, t);
        float since = Max(0, t - Contact);
        float recoil = Sin(since * 36) * Exp(-since * 5);
        float bite = Ease(1.39f, 1.56f, t);
        float lockOn = 1 - Ease(0, .24f, t);
        float twist = 1 - Ease(.38f, .51f, t);
        rig.Pose(clock, yaw * lockOn - 14 * twist, pitch * lockOn + 12 * twist, 1, coil, rush, recoil, bite);

        // The clip's initial draw of breath lasts half a second before the scream.
        if (!struck && t >= .48f)
        {
            struck = true;
            sound.Stop();
            sound.pitch = 1;
            if (scene.attackSound) sound.PlayOneShot(scene.attackSound, .82f);
        }

        float fade = Ease(1.55f, 1.635f, t);
        blackout = Max(1 - Ease(.06f, .15f, t), fade);
        float impact = Exp(-Abs(t - Contact) * 8);
        float rattle = impact * Sin(85 * t);
        float dolly = Ease(Rush + .04f, Contact + .035f, t);
        Vector3 start = new Vector3(-.42f + .19f * coil, 1.61f, 2.29f - .18f * coil);
        Vector3 end = new Vector3(.018f, 2.055f - .09f * bite, 1.215f + .045f * recoil - .108f * bite);
        var lens = camera.transform;
        lens.position = actor.TransformPoint(Vector3.Lerp(start, end, dolly) + new Vector3(.021f * rattle, .013f * recoil, 0));
        Vector3 center = rig.Mouth + Vector3.up * Lerp(-.27f, .046f, dolly);
        lens.rotation = Quaternion.LookRotation(center - lens.position) *
            Quaternion.Euler(1.4f * rattle, 0, 4 * coil - 10 * dolly + 3 * recoil - 7 * bite);
        camera.fieldOfView = Lerp(52, 58, dolly) + 7 * impact - 7 * bite;

        cold.enabled = true;
        cold.intensity = (1 - fade) * (2.55f - coil * 1.63f + 3.1f * impact + 1.2f * rush);
        warning.enabled = true;
        warning.transform.position = rig.Mouth + actor.TransformVector(.35f, -.21f, .54f);
        warning.intensity = (1 - fade) * (.17f + .31f * coil + 3.09f * rush + 2 * impact + 3.1f * bite);
    }

    public void Reset()
    {
        if (!attacking) return;
        attacking = false;
        blackout = 0;
        if (sound) sound.Stop();
        if (camera)
        {
            camera.transform.SetLocalPositionAndRotation(cameraStart, rotationStart);
            camera.fieldOfView = fieldOfView;
            camera.nearClipPlane = nearClip;
        }
        if (player) player.forceRenderingOff = wasHidden;
        if (warning)
        {
            warning.enabled = false;
            warning.transform.localPosition = lightStart;
            warning.intensity = lightStrength;
        }
        if (cold) cold.enabled = false;
        if (actor) rig.Pose(clock, yaw, pitch, 0, 0, 0, 0);
    }

    public void Dispose()
    {
        Reset();
        rig.Dispose();
        if (vignette) Object.Destroy(vignette);
    }
}

