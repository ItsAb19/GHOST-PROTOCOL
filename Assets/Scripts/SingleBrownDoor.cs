
using UnityEngine;
using UnityEngine.InputSystem;

public class SingleDoor : MonoBehaviour
{
    public Transform doorHinge;

    public bool requiresKey = false;
    public float interactDistance = 2f;
    public float openAngle = 90f;
    public float openSpeed = 60f;

    private Transform player;
    private bool isOpen = false;
    private bool isUnlocked = false;

    private Quaternion closedRotation;
    private Quaternion openRotation;
    private Quaternion targetRotation;

    void Start()
    {
        GameObject playerObject =
            GameObject.FindGameObjectWithTag("Player");

        if (playerObject != null)
            player = playerObject.transform;

        if (!doorHinge) doorHinge = transform.Find("DoorHindge");
        if (!doorHinge && transform.parent && transform.parent.name == "DoorHindge")
            doorHinge = transform.parent;
        if (!doorHinge) { enabled = false; return; }
        closedRotation = doorHinge.localRotation;

        openRotation = closedRotation *
            Quaternion.Euler(0, openAngle, 0);

        targetRotation = closedRotation;
    }

    void Update()
    {
        if (player == null)
            return;

        float distance = Vector3.Distance(
            player.position, transform.position);

        if (Time.timeScale > 0f &&
            distance <= interactDistance &&
            Gamepad.current != null &&
            Gamepad.current.buttonWest.wasPressedThisFrame)
        {
            if (!requiresKey || isUnlocked || KeyPickup.hasKey)
            {
                isUnlocked = true;
                isOpen = !isOpen;

                targetRotation = isOpen
                    ? openRotation
                    : closedRotation;
            }
            else
            {
                Debug.Log("You need a key!");
            }
        }

        doorHinge.localRotation = Quaternion.RotateTowards(
            doorHinge.localRotation,
            targetRotation,
            openSpeed * Time.deltaTime);
    }
}
