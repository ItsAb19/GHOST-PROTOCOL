using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class Room7TestPaper : MonoBehaviour
{
    [Header("Scene references")]
    [SerializeField] private Transform player;
    [SerializeField] private GameObject testPanel;
    [SerializeField] private TMP_Text questionText;
    [SerializeField] private TMP_Text timerText;
    [SerializeField] private Button[] answerButtons = new Button[4];

    [Header("Test settings")]
    [SerializeField] private float interactDistance = 2f;
    [SerializeField, Min(1f)] private float testSeconds = 60f;
    [SerializeField, Min(2)] private int chairCount = 2;
    [SerializeField] private UnityEvent onPassed;

    private const float StickMoveThreshold = 0.55f;
    private const float StickResetThreshold = 0.25f;

    private readonly string[] questions =
    {
        "Which student was marked absent?",
        "How many chairs are in the classroom?",
        "What fruit was left to rot on the teacher's desk?",
        "What colour was the noise outside your window before you were born?"
    };

    private string[][] choices;
    private int[] correctAnswers;
    private int questionIndex;
    private int selectedAnswer;
    private int score;
    private double endTime;
    private bool isOpen;
    private bool isFinished;
    private bool hasPassed;
    private bool stickReady;
    private BaseInputModule pausedInputModule;

    private void Awake()
    {
        testPanel.SetActive(false);
    }

    private void Update()
    {
        Gamepad gamepad = Gamepad.current;

        if (isOpen)
        {
            if (isFinished)
            {
                if (gamepad?.buttonEast.wasPressedThisFrame == true)
                    CloseTest();

                return;
            }

            UpdateTimer();

            if (!isFinished && gamepad != null)
                HandleAnswerInput(gamepad);

            return;
        }

        if (gamepad == null || hasPassed || Time.timeScale <= 0f)
            return;

        if (Vector3.Distance(player.position, transform.position) <= interactDistance &&
            gamepad.buttonWest.wasPressedThisFrame)
        {
            OpenTest();
        }
    }

    private void OpenTest()
    {
        choices = new[]
        {
            new[] { "Ellis", "Mara", "Noah", "Ivy" },
            new[]
            {
                (chairCount - 1).ToString(),
                (chairCount + 1).ToString(),
                chairCount.ToString(),
                (chairCount + 2).ToString()
            },
            new[] { "Apple", "Pear", "Peach", "Plum" },
            new[] { "Yellow", "Blue" }
        };

        correctAnswers = new[] { 1, 2, 0, Random.Range(0, 2) };

        questionIndex = 0;
        score = 0;
        isOpen = true;
        isFinished = false;
        stickReady = false;
        endTime = Time.unscaledTimeAsDouble + testSeconds;

        pausedInputModule = EventSystem.current?.currentInputModule;

        if (pausedInputModule != null)
            pausedInputModule.enabled = false;

        Time.timeScale = 0f;
        testPanel.SetActive(true);

        ShowQuestion();
        UpdateTimer();
    }

    private void ShowQuestion()
    {
        questionText.text = $"{questionIndex + 1}. {questions[questionIndex]}";
        string[] currentChoices = choices[questionIndex];

        for (int i = 0; i < answerButtons.Length; i++)
        {
            Button button = answerButtons[i];
            bool hasChoice = i < currentChoices.Length;
            button.gameObject.SetActive(hasChoice);

            if (hasChoice)
                button.GetComponentInChildren<TMP_Text>().text = currentChoices[i];
        }

        SelectAnswer(0);
    }

    private void SelectAnswer(int index)
    {
        selectedAnswer = index;
        EventSystem.current?.SetSelectedGameObject(answerButtons[index].gameObject);
    }

    private void HandleAnswerInput(Gamepad gamepad)
    {
        Vector2 stick = gamepad.leftStick.ReadValue();

        if (stick.sqrMagnitude <= StickResetThreshold * StickResetThreshold)
        {
            stickReady = true;
        }
        else if (stickReady &&
                 stick.sqrMagnitude >= StickMoveThreshold * StickMoveThreshold)
        {
            stickReady = false;
            MoveSelection(stick);
        }

        if (gamepad.buttonSouth.wasPressedThisFrame)
            ChooseAnswer();
    }

    private void MoveSelection(Vector2 direction)
    {
        int nextAnswer = selectedAnswer;

        if (Mathf.Abs(direction.x) >= Mathf.Abs(direction.y))
        {
            bool isLeftColumn = selectedAnswer % 2 == 0;

            if (direction.x > 0f && isLeftColumn)
                nextAnswer++;
            else if (direction.x < 0f && !isLeftColumn)
                nextAnswer--;
        }
        else
        {
            nextAnswer += direction.y > 0f ? -2 : 2;
        }

        if (nextAnswer >= 0 && nextAnswer < choices[questionIndex].Length)
            SelectAnswer(nextAnswer);
    }

    private void ChooseAnswer()
    {
        if (selectedAnswer == correctAnswers[questionIndex])
            score++;

        questionIndex++;

        if (questionIndex == questions.Length)
            FinishTest(false);
        else
            ShowQuestion();
    }

    private void UpdateTimer()
    {
        double remaining = endTime - Time.unscaledTimeAsDouble;
        int seconds = Mathf.CeilToInt(Mathf.Max(0f, (float)remaining));
        timerText.text = $"{seconds / 60:00}:{seconds % 60:00}";

        if (remaining <= 0)
            FinishTest(true);
    }

    private void FinishTest(bool timedOut)
    {
        isFinished = true;
        hasPassed = !timedOut && score == questions.Length;

        EventSystem.current?.SetSelectedGameObject(null);

        foreach (Button button in answerButtons)
            button.gameObject.SetActive(false);

        if (hasPassed)
        {
            questionText.text = "You passed.\n\nB / Circle to close";
            return;
        }

        string reason = timedOut
            ? "Time ran out."
            : $"Score: {score}/{questions.Length}";

        questionText.text = $"YOU DIED\n{reason}\n\nB / Circle to restart";
    }

    private void CloseTest()
    {
        isOpen = false;
        testPanel.SetActive(false);
        RestoreControls();

        if (hasPassed)
            onPassed?.Invoke();
        else
            SceneManager.LoadScene(gameObject.scene.path);
    }

    private void OnDisable()
    {
        if (isOpen)
        {
            isOpen = false;
            RestoreControls();
        }
    }

    private void RestoreControls()
    {
        Time.timeScale = 1f;

        if (pausedInputModule != null)
            pausedInputModule.enabled = true;

        pausedInputModule = null;
    }
}