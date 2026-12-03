
using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

public class PatientNote : MonoBehaviour
{
    public Transform player;
    public GameObject notePanel;
    public TMP_Text patientInformation;

    public float interactDistance = 2f;

    [TextArea(10, 25)]
    public string noteContent;

    private bool isReading = false;

    void Update()
    {
        if (Gamepad.current == null)
            return;

        float distance = Vector3.Distance(
            player.position, transform.position);

        if (!isReading && !notePanel.activeSelf &&
            Time.timeScale > 0f &&
            distance <= interactDistance)
        {
            if (Gamepad.current.buttonWest.wasPressedThisFrame)
            {
                OpenNote();
            }
        }

        if (isReading &&
            Gamepad.current.buttonEast.wasPressedThisFrame)
        {
            CloseNote();
        }
    }

    void OpenNote()
    {
        isReading = true;

        patientInformation.text = noteContent;
        notePanel.SetActive(true);

        Time.timeScale = 0f;
    }

    void CloseNote()
    {
        isReading = false;

        notePanel.SetActive(false);

        Time.timeScale = 1f;
    }
}
