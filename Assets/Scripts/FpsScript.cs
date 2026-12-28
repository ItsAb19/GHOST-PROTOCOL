using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    [SerializeField, Min(0f)] private float moveSpeed = 4f;
    [SerializeField, Min(1f)] private float sprintMultiplier = 1.75f;
    [SerializeField, Min(0f)] private float lookSpeed = 150f;

    private CharacterController controller;
    private Camera playerCamera;
    private float pitch;
    private float verticalSpeed;
    private bool isSprinting;
    [System.NonSerialized] public float theatreSpeed;

    // Cross is reserved for the courtyard run. Indoor interactions keep their original bindings.
    private bool courtyardRun;
    private int runStartedFrame;
    private float defaultStep, bufferedJump, grace;
    private const float JumpGravity = 23f;
    private const float JumpSpeed = 7.85f;

    internal bool Jumping { get; private set; }
    internal bool Sprinting => isSprinting;
    internal void ResumeSprint(bool sprint) => isSprinting = sprint;

    internal void SetCourtyardRun(bool active)
    {
        if (active == courtyardRun) return;
        courtyardRun = active;
        if (active)
        {
            runStartedFrame = Time.frameCount;
            defaultStep = controller.stepOffset;
            controller.stepOffset = 0;
        }
        else
        {
            if (controller) controller.stepOffset = defaultStep;
            if (Jumping) verticalSpeed = Mathf.Min(0, verticalSpeed);
            Jumping = false;
            bufferedJump = grace = 0;
        }
    }

    private void RunOutside(Vector3 horizontal, float dt)
    {
        // Resolve the arc in short steps so a low frame rate cannot skip the front rail.
        while (dt > 0)
        {
            float step = Mathf.Min(dt, 1f / 90f);
            dt -= step;
            if (controller.isGrounded && verticalSpeed <= 0)
            {
                grace = .085f;
                Jumping = false;
                verticalSpeed = -2;
            }
            if (bufferedJump > 0 && grace > 0 && !Jumping)
            {
                verticalSpeed = JumpSpeed;
                Jumping = true;
                bufferedJump = grace = 0;
            }
            float dy = step * (verticalSpeed - .5f * JumpGravity * step);
            verticalSpeed -= JumpGravity * step;
            var flags = controller.Move(horizontal * step + Vector3.up * dy);
            if ((flags & CollisionFlags.Above) != 0 && verticalSpeed > 0) verticalSpeed = 0;
            if ((flags & CollisionFlags.Below) != 0 && verticalSpeed <= 0) Jumping = false;
            grace -= step;
            bufferedJump -= step;
        }
    }


    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        playerCamera = GetComponentInChildren<Camera>();

        if (playerCamera == null || playerCamera.transform == transform)
        {
            Debug.LogError("Place the FPS camera under the Player in the Hierarchy.", this);
            enabled = false;
            return;
        }

        pitch = Mathf.DeltaAngle(0f, playerCamera.transform.localEulerAngles.x);
    }

    private void OnDisable()
    {
        if (courtyardRun) { SetCourtyardRun(false); verticalSpeed = 0; }
        isSprinting = false;
    }

    private void Update()
    {
        Gamepad pad = Gamepad.current;
        Vector2 moveInput = Vector2.zero;

        if (pad != null)
        {
            if (courtyardRun && Time.frameCount != runStartedFrame && Time.timeScale > 0 && pad.buttonSouth.wasPressedThisFrame)
                bufferedJump = .135f;
            Look(pad.rightStick.ReadValue());
            moveInput = pad.leftStick.ReadValue();
            if (pad.leftStickButton.wasPressedThisFrame)
            {
                isSprinting = true;
            }
        }

        // The Input System reports zero when the stick is inside its centre dead zone.
        if (moveInput.sqrMagnitude == 0f)
        {
            isSprinting = false;
        }

        float speed = isSprinting ? moveSpeed * sprintMultiplier : moveSpeed;
        Move(moveInput, theatreSpeed > 0 ? theatreSpeed : speed);
    }

    private void Look(Vector2 stick)
    {
        float turnStep = lookSpeed * Time.deltaTime;
        transform.Rotate(0f, stick.x * turnStep, 0f);

        pitch = Mathf.Clamp(pitch - stick.y * turnStep, -85f, 85f);
        playerCamera.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
    }

    private void Move(Vector2 stick, float speed)
    {
        stick = Vector2.ClampMagnitude(stick, 1f);
        Vector3 direction = transform.right * stick.x + transform.forward * stick.y;

        if (courtyardRun)
        {
            RunOutside(direction * speed, Time.deltaTime);
            return;
        }

        if (controller.isGrounded && verticalSpeed < 0f)
        {
            verticalSpeed = -2f;
        }

        verticalSpeed += Physics.gravity.y * Time.deltaTime;
        Vector3 velocity = direction * speed + Vector3.up * verticalSpeed;
        controller.Move(velocity * Time.deltaTime);
    }
}