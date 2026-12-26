using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using TMPro;
using System.Collections;

public class SafeKeypad : MonoBehaviour
{
    public Transform player;
    public GameObject keypadPanel;
    public GameObject firstButton;
    public GameObject doorKey;
    public Transform safeDoor;
    public TMP_Text codeDisplay;

    public string correctCode = "7392";
    public float interactDistance = 3f;
    public float openAngle = -90f;
    public float openSpeed = 50f;

    private string enteredCode = "";
    private bool keypadOpen = false;
    private bool unlocked = false;
    private Quaternion targetRotation;

    private Coroutine vibrationRoutine;
    private Gamepad vibratingPad;

    void Start()
    {
        keypadPanel.SetActive(false);
        doorKey.SetActive(false);

        targetRotation = safeDoor.localRotation;
        if (WardProgress.Won(this))
        {
            unlocked = true;
            targetRotation *= Quaternion.Euler(0, openAngle, 0);
            safeDoor.localRotation = targetRotation;
        }
    }

    void Update()
    {
        float distance = Vector3.Distance(
            player.position, transform.position);

        if (Gamepad.current != null)
        {
            if (!unlocked && !keypadOpen &&
                Time.timeScale > 0f &&
                distance <= interactDistance &&
                Gamepad.current.buttonWest.wasPressedThisFrame)
            {
                OpenKeypad();
            }

            if (keypadOpen &&
                Gamepad.current.buttonEast.wasPressedThisFrame)
            {
                CloseKeypad();
            }
        }

        if (unlocked)
        {
            safeDoor.localRotation =
                Quaternion.RotateTowards(
                    safeDoor.localRotation,
                    targetRotation,
                    openSpeed * Time.deltaTime);

            if (Quaternion.Angle(
                safeDoor.localRotation, targetRotation) < 1f)
            {
                if (doorKey != null && !KeyPickup.hasKey)
                    doorKey.SetActive(true);
            }
        }
    }

    public void OpenKeypad()
    {
        keypadOpen = true;
        keypadPanel.SetActive(true);

        enteredCode = "";
        codeDisplay.text = "_ _ _ _";

        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(firstButton);

        Time.timeScale = 0f;
    }

    public void CloseKeypad()
    {
        keypadOpen = false;
        keypadPanel.SetActive(false);

        Time.timeScale = 1f;
    }

    public void AddNumber(string number)
    {
        Vibrate(0.35f, 0.45f, 0.15f, 1);

        if (enteredCode.Length < 4)
        {
            enteredCode += number;
            codeDisplay.text = enteredCode;
        }
    }

    public void ClearCode()
    {
        Vibrate(0.35f, 0.45f, 0.15f, 1);

        enteredCode = "";
        codeDisplay.text = "_ _ _ _";
    }

    public void SubmitCode()
    {
        if (enteredCode == correctCode)
        {
            unlocked = true;
            WardProgress.Complete(this);

            targetRotation = safeDoor.localRotation *
                Quaternion.Euler(0, openAngle, 0);

            CloseKeypad();

            // Successful code: three pulses
            Vibrate(0.5f, 0.6f, 0.2f, 3);

            Debug.Log("Safe unlocked!");
        }
        else
        {
            // Incorrect code: strong vibration
            Vibrate(1f, 0.85f, 0.7f, 1);

            enteredCode = "";
            codeDisplay.text = "ACCESS DENIED";
        }
    }

    void Vibrate(float low, float high,
                 float duration, int pulses)
    {
        StopVibration();

        vibratingPad = Gamepad.current;

        if (vibratingPad == null)
            return;

        vibrationRoutine = StartCoroutine(
            Vibration(low, high, duration, pulses));
    }

    IEnumerator Vibration(float low, float high,
                          float duration, int pulses)
    {
        for (int i = 0; i < pulses; i++)
        {
            vibratingPad.ResetHaptics();

            yield return new WaitForSecondsRealtime(0.05f);

            vibratingPad.SetMotorSpeeds(low, high);

            yield return new WaitForSecondsRealtime(duration);

            vibratingPad.ResetHaptics();

            if (i < pulses - 1)
            {
                yield return new WaitForSecondsRealtime(0.15f);
            }
        }

        vibrationRoutine = null;
    }

    void StopVibration()
    {
        if (vibrationRoutine != null)
        {
            StopCoroutine(vibrationRoutine);
            vibrationRoutine = null;
        }

        if (vibratingPad != null)
        {
            vibratingPad.ResetHaptics();
        }
    }

    void OnDisable()
    {
        StopVibration();
    }
}