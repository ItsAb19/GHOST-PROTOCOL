
using UnityEngine;
using UnityEngine.InputSystem;

public class KeyPickup : MonoBehaviour
{
    public static bool hasKey = false;
    public Transform player;
    public float pickupDistance = 3f;

    [RuntimeInitializeOnLoadMethod(
    RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetKey()
    {
        hasKey = false;
    }
    void Update()
    {
        float distance = Vector3.Distance(
            player.position, transform.position);

        if (distance <= pickupDistance)
        {
            if (Gamepad.current != null &&
                Gamepad.current.buttonWest.wasPressedThisFrame)
            {
                hasKey = true;
                Debug.Log("Key collected!");
                Destroy(gameObject);
            }
        }
    }
}
