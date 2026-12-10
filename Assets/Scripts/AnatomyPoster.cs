using UnityEngine;
using UnityEngine.InputSystem;

public class AnatomyPoster : MonoBehaviour
{
    [SerializeField] private Transform player;
    [SerializeField] private GameObject posterPanel;
    [SerializeField] private float interactDistance = 2f;

    private bool isViewing;

    private void Update()
    {
        Gamepad gamepad = Gamepad.current;
        Keyboard keyboard = Keyboard.current;

        if (isViewing)
        {
            if (gamepad?.buttonEast.wasPressedThisFrame == true ||
                keyboard?.escapeKey.wasPressedThisFrame == true)
            {
                posterPanel.SetActive(false);
                isViewing = false;
                Time.timeScale = 1f;
            }

            return;
        }

        if (Time.timeScale <= 0f ||
            Vector3.Distance(player.position, transform.position) > interactDistance)
        {
            return;
        }

        if (gamepad?.buttonWest.wasPressedThisFrame == true ||
            keyboard?.eKey.wasPressedThisFrame == true)
        {
            posterPanel.SetActive(true);
            isViewing = true;
            Time.timeScale = 0f;
        }
    }
}