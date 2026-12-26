using UnityEngine;
using TMPro;
using System.Collections;

public class PatientSurgeryManager : MonoBehaviour
{
    [Header("Instruction UI")]
    public GameObject instructionPanel;
    public TMP_Text instructionText;

    [Header("Interaction UI")]
    public GameObject interactionPanel;
    public TMP_Text interactionText;

    [Header("Success UI")]
    public GameObject resultPanel;
    public TMP_Text resultText;

    [Header("Equipment Selection UI")]
    public GameObject equipmentSelectionPanel;

    [Header("Game Over UI")]
    public GameObject gameOverPanel;
    public TMP_Text gameOverText;

    [Header("Monster")]
    public GameObject monsterModel;

    [Header("Trigger")]
    public SurgeryTrigger surgeryTrigger;

    [Header("Operating room • sound and puzzles")]
    public TheatreSettings roomOne = new TheatreSettings();
    private MorticianRoom theatre;
    private bool surgeryCompleted = false;

    void Start()
    {
        if (interactionPanel != null)
            interactionPanel.SetActive(false);

        if (resultPanel != null)
            resultPanel.SetActive(false);

        if (gameOverPanel != null)
            gameOverPanel.SetActive(false);

        theatre = MorticianRoom.Install(this);
        if (WardProgress.Won(this))
        {
            surgeryCompleted = true;
            if (theatre) theatre.RestoreVictory();
            if (monsterModel) monsterModel.SetActive(false);
            if (surgeryTrigger) surgeryTrigger.FinishSurgery();
        }
    }

    public void SetInteractionText(string message)
    {
        if (interactionText != null)
            interactionText.text = message;
    }

    public void HideInteractionIfNotLooking()
    {
        if (interactionPanel != null)
            interactionPanel.SetActive(false);
    }

    public void TryInstrument(bool correct)
    {
        if (surgeryCompleted)
            return;

        if (!correct && theatre) { theatre.Wrong(); return; }
        surgeryCompleted = true;

        if (surgeryTrigger != null)
            surgeryTrigger.FinishSurgery();

        if (instructionPanel != null)
            instructionPanel.SetActive(false);

        if (interactionPanel != null)
            interactionPanel.SetActive(false);

        if (correct)
        {
            WardProgress.Complete(this);
            if (resultPanel != null)
                resultPanel.SetActive(true);

            if (resultText != null)
            {
                resultText.text =
                    "WELL DONE!\n\n" +
                    "You selected the correct instrument.\n\n" +
                    "The patient has been saved!";
            }

            if (monsterModel != null)
                monsterModel.SetActive(false);

            StartCoroutine(HideSuccessMessage());
        }
        else
        {
            if (gameOverPanel != null)
                gameOverPanel.SetActive(true);

            if (gameOverText != null)
            {
                gameOverText.text =
                    "GAME OVER!\n\n" +
                    "You selected the wrong instrument.\n\n" +
                    "The patient did not survive.";
            }

            Time.timeScale = 0f;
        }
    }

    IEnumerator HideSuccessMessage()
    {
        yield return new WaitForSecondsRealtime(5f);

        if (resultPanel != null)
            resultPanel.SetActive(false);
    }
}
