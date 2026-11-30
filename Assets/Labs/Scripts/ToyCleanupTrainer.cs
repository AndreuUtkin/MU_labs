using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// VR trainer "tidy up the toys" (ЛР6).
// Task: carry all toys into the box and press the check button. The score depends on
// how many toys are inside the box at the moment the button is pressed: a toy that is
// still in the player's hand does not count.
public class ToyCleanupTrainer : MonoBehaviour
{
    public ToyItem[] toys;
    [Tooltip("Trigger box that defines the inside of the toy box.")]
    public BoxCollider boxZone;
    public Text statusText;
    public Button resetButton;
    public Button menuButton;
    public string menuScene = "Lab4_Menu";
    public int pointsPerToy = 25;

    public int Attempts { get; private set; }
    public int LastCount { get; private set; }
    public int LastScore { get; private set; }
    public bool Finished { get; private set; }
    public int MaxScore => (toys != null ? toys.Length : 0) * pointsPerToy;

    float m_NextRefresh;

    void Awake()
    {
        // Runtime subscriptions: listeners added from the editor build script are not
        // saved with the scene, so everything is wired here.
        if (resetButton != null)
            resetButton.onClick.AddListener(ResetTrainer);
        if (menuButton != null)
            menuButton.onClick.AddListener(OpenMenu);
    }

    void Start() => RefreshStatus();

    void OnDestroy()
    {
        if (resetButton != null)
            resetButton.onClick.RemoveListener(ResetTrainer);
        if (menuButton != null)
            menuButton.onClick.RemoveListener(OpenMenu);
    }

    void Update()
    {
        if (Finished || Time.unscaledTime < m_NextRefresh)
            return;
        m_NextRefresh = Time.unscaledTime + 0.2f;
        RefreshStatus();
    }

    // Number of toys that lie inside the box and are not being held.
    public int CountToysInBox()
    {
        if (toys == null || boxZone == null)
            return 0;

        var count = 0;
        var half = boxZone.size * 0.5f;
        foreach (var toy in toys)
        {
            if (toy == null || toy.IsHeld)
                continue;

            var local = boxZone.transform.InverseTransformPoint(toy.Center()) - boxZone.center;
            if (Mathf.Abs(local.x) <= half.x && Mathf.Abs(local.y) <= half.y && Mathf.Abs(local.z) <= half.z)
                count++;
        }
        return count;
    }

    public void PressCheck()
    {
        if (Finished)
            return;

        LastCount = CountToysInBox();
        LastScore = Mathf.Clamp(LastCount * pointsPerToy, 0, MaxScore);
        Attempts++;
        Finished = true;

        RefreshStatus();
    }

    public void ResetTrainer()
    {
        if (toys != null)
        {
            foreach (var toy in toys)
            {
                if (toy != null)
                    toy.ResetToStart();
            }
        }

        Finished = false;
        RefreshStatus();
    }

    void OpenMenu()
    {
        if (!string.IsNullOrEmpty(menuScene))
            SceneManager.LoadScene(menuScene);
    }

    public static string GradeFor(int count, int total)
    {
        if (total <= 0)
            return "-";
        var missing = total - count;
        if (missing <= 0)
            return "Отлично";
        if (missing == 1)
            return "Хорошо";
        if (missing == 2)
            return "Удовлетворительно";
        return "Требуется повторение";
    }

    public string BuildStatusText()
    {
        var total = toys != null ? toys.Length : 0;
        var sb = new StringBuilder();

        if (!Finished)
        {
            sb.AppendLine("Соберите все игрушки в коробку");
            sb.AppendLine("и нажмите кнопку «ПРОВЕРИТЬ»");
            sb.AppendLine();
            sb.AppendLine($"В коробке сейчас: {CountToysInBox()} / {total}");
            sb.AppendLine($"Попыток: {Attempts}");
        }
        else
        {
            sb.AppendLine($"Результат: {LastCount} из {total} игрушек");
            sb.AppendLine($"Баллы: {LastScore} из {MaxScore}");
            sb.AppendLine($"Оценка: {GradeFor(LastCount, total)}");
            sb.AppendLine();
            sb.AppendLine($"Попыток: {Attempts}");
            sb.AppendLine("Нажмите «ЗАНОВО», чтобы повторить");
        }

        return sb.ToString();
    }

    public void RefreshStatus()
    {
        if (statusText != null)
            statusText.text = BuildStatusText();
    }
}
