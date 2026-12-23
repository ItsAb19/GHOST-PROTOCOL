using UnityEngine;

public class SurgeryTrigger : MonoBehaviour
{
    [Header("UI Panels")]
    public GameObject instructionPanel;
    public GameObject selectionPanel;
    public GameObject resultPanel;

    [Header("Managers")]
    public GameObject equipmentManager;

    [System.NonSerialized] public bool managed;
    private bool surgeryFinished = false;

    void Start()
    {
        SetSurgeryObjects(false);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (managed || !other.CompareTag("Player"))
            return;

        if (!surgeryFinished)
        {
            SetSurgeryObjects(true);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (managed || !other.CompareTag("Player"))
            return;

        if (surgeryFinished)
        {
            DeleteSurgeryObjects();
        }
        else
        {
            SetSurgeryObjects(false);
        }
    }

    void SetSurgeryObjects(bool active)
    {
        if (instructionPanel != null)
            instructionPanel.SetActive(active);

        if (selectionPanel != null)
            selectionPanel.SetActive(active);

        if (equipmentManager != null)
            equipmentManager.SetActive(active);
    }

    public void FinishSurgery()
    {
        surgeryFinished = true;
    }

    void DeleteSurgeryObjects()
    {
        if (instructionPanel != null)
            Destroy(instructionPanel);

        if (selectionPanel != null)
            Destroy(selectionPanel);

        if (resultPanel != null)
            Destroy(resultPanel);

        if (equipmentManager != null)
            equipmentManager.SetActive(false);
    }
}
