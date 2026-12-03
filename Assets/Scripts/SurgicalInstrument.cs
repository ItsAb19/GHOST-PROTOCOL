using UnityEngine;
using UnityEngine.InputSystem;

public class SurgicalInstrument : MonoBehaviour
{
    public Camera playerCamera;

    public PatientSurgeryManager surgeryManager;

    public string instrumentName;

    public bool isCorrectInstrument = false;

    public float interactDistance = 3f;

    private void Update()
    {
        if (Gamepad.current == null)
            return;

        if (playerCamera == null || surgeryManager == null)
            return;

        Ray ray = new Ray(
            playerCamera.transform.position,
            playerCamera.transform.forward
        );

        RaycastHit hit;

        bool lookingAtInstrument =
            Physics.Raycast(ray, out hit, interactDistance) &&
            hit.collider.GetComponentInParent<SurgicalInstrument>() == GetComponent<SurgicalInstrument>();

        if (surgeryManager.interactionPanel != null)
        {
            if (lookingAtInstrument)
            {
                surgeryManager.interactionPanel.SetActive(true);

                // The interaction text is updated by the manager's UI reference.
                surgeryManager.SetInteractionText(
                    instrumentName + " - Press X to select"
                );
            }

            if (!lookingAtInstrument)
            {
                surgeryManager.HideInteractionIfNotLooking();
            }
        }

        if (lookingAtInstrument &&
            Gamepad.current.buttonWest.wasPressedThisFrame)
        {
            surgeryManager.TryInstrument(isCorrectInstrument);
        }
    }
}

