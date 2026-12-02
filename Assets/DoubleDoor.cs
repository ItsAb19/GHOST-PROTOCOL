
using UnityEngine;
using UnityEngine.InputSystem;

public class DoubleDoor : MonoBehaviour
{
    public Transform leftDoor;
    public Transform rightDoor;

    public bool requiresKey = true;
    public float interactDistance = 3f;
    public float openAngle = 90f;
    public float openSpeed = 30f;

    private Transform player;
    private bool isOpen = false;

    private Quaternion leftTarget;
    private Quaternion rightTarget;

    void Start()
    {
        player = GameObject.FindGameObjectWithTag("Player").transform;

        leftTarget = leftDoor.localRotation;
        rightTarget = rightDoor.localRotation;
    }

    void Update()
    {
        float distance = Vector3.Distance(
            player.position, transform.position);

        if (!isOpen && distance <= interactDistance)
        {
            if (Gamepad.current != null &&
                Gamepad.current.buttonWest.wasPressedThisFrame)
            {
                if (!requiresKey || KeyPickup.hasKey)
                {
                    isOpen = true;

                    leftTarget = leftDoor.localRotation *
                        Quaternion.Euler(0, openAngle, 0);

                    rightTarget = rightDoor.localRotation *
                        Quaternion.Euler(0, -openAngle, 0);

                    Debug.Log("Doors opened!");
                }
                else
                {
                    Debug.Log("You need a key!");
                }
            }
        }

        if (isOpen)
        {
            leftDoor.localRotation = Quaternion.RotateTowards(
                leftDoor.localRotation,
                leftTarget,
                openSpeed * Time.deltaTime);

            rightDoor.localRotation = Quaternion.RotateTowards(
                rightDoor.localRotation,
                rightTarget,
                openSpeed * Time.deltaTime);
        }
    }
}
