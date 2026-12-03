using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

public class EquipmentSelection : MonoBehaviour
{
    public PatientSurgeryManager surgeryManager;
    public TMP_Text equipmentText;
    public GameObject selectionPanel;

    public string[] equipmentNames =
    {
        "Syringe",
        "Large Surgical Scissors",
        "Small Surgical Scissors",
        "Medium Surgical Scissors",
        "Surgical Forceps"
    };

    public bool[] correctEquipment =
    {
        false,
        false,
        false,
        false,
        true
    };

    private int selectedIndex = 0;

    private int EquipmentCount
    {
        get
        {
            return Mathf.Min(
                equipmentNames.Length,
                correctEquipment.Length
            );
        }
    }

    void Start()
    {
        if (equipmentNames.Length != correctEquipment.Length)
        {
            Debug.LogError("Equipment Names and Correct Equipment must have the same number of entries!");
            enabled = false;
            return;
        }

        if (EquipmentCount == 0)
        {
            Debug.LogError("No equipment has been added!");
            enabled = false;
            return;
        }

        selectionPanel.SetActive(true);
        UpdateEquipmentDisplay();
    }

    void Update()
    {
        bool moveLeft = false;
        bool moveRight = false;
        bool select = false;

        if (Keyboard.current != null)
        {
            moveLeft = Keyboard.current.leftArrowKey.wasPressedThisFrame;
            moveRight = Keyboard.current.rightArrowKey.wasPressedThisFrame;
            select = Keyboard.current.enterKey.wasPressedThisFrame;
        }

        if (Gamepad.current != null)
        {
            moveLeft |= Gamepad.current.dpad.left.wasPressedThisFrame;
            moveRight |= Gamepad.current.dpad.right.wasPressedThisFrame;
            select |= Gamepad.current.buttonWest.wasPressedThisFrame;
        }

        if (moveLeft)
        {
            selectedIndex--;

            if (selectedIndex < 0)
                selectedIndex = EquipmentCount - 1;

            UpdateEquipmentDisplay();
        }

        if (moveRight)
        {
            selectedIndex++;

            if (selectedIndex >= EquipmentCount)
                selectedIndex = 0;

            UpdateEquipmentDisplay();
        }

        if (select)
        {
            selectedIndex = Mathf.Clamp(selectedIndex, 0, EquipmentCount - 1);

            surgeryManager.TryInstrument(
                correctEquipment[selectedIndex]
            );
        }
    }

    void UpdateEquipmentDisplay()
    {
        equipmentText.text = "Equipment: " + equipmentNames[selectedIndex];
    }
}
