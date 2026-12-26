using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using GhostProtocol;

public class Room7TestPaper : MonoBehaviour
{
    [Header("Scene references")]
    [SerializeField] private Transform player;
    [SerializeField] private GameObject testPanel;
    [SerializeField] private TMP_Text questionText;
    [SerializeField] private TMP_Text timerText;
    [SerializeField] private Button[] answerButtons = new Button[4];
    [SerializeField] private HorrorTeacher teacher;

    [Header("Test settings")]
    [SerializeField] private float interactDistance = 2f;
    [SerializeField, Min(1f)] private float testSeconds = 60f;
    [SerializeField] private UnityEvent onPassed;

    private const float StickMoveThreshold = 0.55f;
    private const float StickResetThreshold = 0.25f;

    private readonly string[] questions =
    {
        "Which student was marked absent?",
        "How many chairs are in the classroom?",
        "Which item was next to the attendance sheet on the teacher's desk?",
        "What colour was the noise outside your window before you were born?"
    };

    private readonly string[][] choices =
    {
        new[] { "Ellis", "Mara", "Noah", "Ivy" },
        new[] { "10", "12", "11", "13" },
        new[] { "A broken plate", "An intact plate", "A mug", "A damaged can" },
        new[] { "Yellow", "Blue" }
    };

    private readonly int[] correctAnswers = { 1, 2, 0, 1 };

    private int questionIndex;
    private int selectedAnswer;
    private int score;
    private double endTime;
    private bool isOpen;
    private bool isFinished;
    private bool hasPassed;
    private bool stickReady;
    private BaseInputModule pausedInputModule;
    private string pendingDeath;
    private RectTransform paper;
    private Vector2 paperPosition;
    private Vector3 paperScale;
    private Color paperColor;
    private Image paperImage;
    private float questionSize;

    private void Awake()
    {
        testPanel.SetActive(false);
        if (WardProgress.Won(this))
        {
            hasPassed = true;
            if (teacher) teacher.gameObject.SetActive(false);
            return;
        }
        if (teacher)
        {
            teacher.Bind(player);
            paper = testPanel.GetComponent<RectTransform>();
            paperImage = testPanel.GetComponent<Image>();
            paperPosition = paper.anchoredPosition;
            paperScale = paper.localScale;
            paperColor = paperImage.color;
            questionSize = questionText.fontSize;
        }
    }

    private void Update()
    {
        Gamepad gamepad = Gamepad.current;

        if (isOpen)
        {
            if (isFinished)
            {
                if (pendingDeath != null)
                {
                    if (teacher && !teacher.DeathReady && teacher.isActiveAndEnabled)
                        return;

                    questionText.text = pendingDeath;
                    pendingDeath = null;
                    ShowResult();
                    return;
                }

                if (hasPassed && teacher && !teacher.ShowingPass && !testPanel.activeSelf)
                    ShowResult();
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
        if (teacher && teacher.isActiveAndEnabled)
        {
            teacher.OpenPaper();
            Rect canvas = ((RectTransform)paper.parent).rect;
            float height = canvas.height;
            float scale = Mathf.Min(.72f, height * .51f / paper.rect.height, canvas.width / paper.rect.width);
            paper.localScale = paperScale * scale;
            paper.anchoredPosition = Vector2.up * (paper.rect.height * scale - height) * .5f;
            paperImage.color = new Color(.052f, .043f, .036f, .87f);
            questionText.fontSize = questionSize * .84f;
        }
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
        bool correct = selectedAnswer == correctAnswers[questionIndex];
        if (correct)
            score++;

        questionIndex++;
        if (teacher && teacher.isActiveAndEnabled)
            teacher.Answer(correct, questionIndex >= questions.Length - 1);

        if (questionIndex == questions.Length)
            FinishTest(false);
        else
            ShowQuestion();
    }

    private void UpdateTimer()
    {
        double remaining = endTime - Time.unscaledTimeAsDouble;
        if (teacher && teacher.isActiveAndEnabled)
            teacher.Countdown((float)remaining);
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

        bool staged = teacher && teacher.isActiveAndEnabled;
        if (staged)
            teacher.EndPaper(hasPassed);

        if (hasPassed)
        {
            if (staged)
                testPanel.SetActive(false);
            questionText.text = "You passed.\n\nB / Circle to close";
            return;
        }

        string reason = timedOut
            ? "Time ran out."
            : $"Score: {score}/{questions.Length}";

        string result = $"YOU DIED\n{reason}\n\nB / Circle to restart";
        if (staged)
        {
            pendingDeath = result;
            testPanel.SetActive(false);
        }
        else
            questionText.text = result;
    }

    private void ShowResult()
    {
        paper.localScale = paperScale;
        paper.anchoredPosition = paperPosition;
        paperImage.color = paperColor;
        questionText.fontSize = questionSize;
        testPanel.SetActive(true);
    }

    private void CloseTest()
    {
        isOpen = false;
        testPanel.SetActive(false);
        RestoreControls();

        if (hasPassed)
            { WardProgress.Complete(this); onPassed?.Invoke(); }
        else
            { WardProgress.RetryScene(); SceneManager.LoadScene(gameObject.scene.path); }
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
        if (teacher)
            teacher.ReleaseView();
        Time.timeScale = 1f;

        if (pausedInputModule != null)
            pausedInputModule.enabled = true;

        pausedInputModule = null;
    }
}
