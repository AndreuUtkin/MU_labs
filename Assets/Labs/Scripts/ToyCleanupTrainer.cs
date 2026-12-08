using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// VR-тренажёр «собери игрушки» (ЛР6).
// Задача: перенести все игрушки в коробку и нажать кнопку проверки. Результат зависит
// от того, сколько игрушек лежит в коробке в момент нажатия кнопки: игрушка, которая
// всё ещё в руке игрока, не засчитывается.
public class ToyCleanupTrainer : MonoBehaviour
{
    public ToyItem[] toys;          // Все игрушки, участвующие в задании.
    [Tooltip("Триггер-бокс, задающий внутреннюю область коробки для игрушек.")]
    public BoxCollider boxZone;
    public Text statusText;         // Текстовое поле со статусом/результатом.
    public Button resetButton;      // Кнопка «Заново».
    public Button menuButton;       // Кнопка возврата в меню.
    public string menuScene = "Lab4_Menu"; // Имя сцены меню.
    public int pointsPerToy = 25;   // Баллов за каждую игрушку в коробке.

    // Публичное состояние (только для чтения снаружи).
    public int Attempts { get; private set; }   // Число попыток проверки.
    public int LastCount { get; private set; }  // Сколько игрушек было в коробке при последней проверке.
    public int LastScore { get; private set; }  // Баллы за последнюю проверку.
    public bool Finished { get; private set; }  // Завершено ли задание (была ли нажата проверка).
    public int MaxScore => (toys != null ? toys.Length : 0) * pointsPerToy; // Максимально возможный балл.

    float m_NextRefresh; // Время следующего обновления статуса (для троттлинга).

    void Awake()
    {
        // Подписка на кнопки во время выполнения: слушатели, добавленные скриптом сборки
        // сцены в редакторе, вместе со сценой не сохраняются, поэтому всё связываем здесь.
        if (resetButton != null)
            resetButton.onClick.AddListener(ResetTrainer);
        if (menuButton != null)
            menuButton.onClick.AddListener(OpenMenu);
    }

    void Start() => RefreshStatus(); // Обновляем статус при старте.

    void OnDestroy()
    {
        // Отписываемся от кнопок.
        if (resetButton != null)
            resetButton.onClick.RemoveListener(ResetTrainer);
        if (menuButton != null)
            menuButton.onClick.RemoveListener(OpenMenu);
    }

    void Update()
    {
        // Не чаще раза в 0.2 с обновляем статус (используем unscaledTime, не зависящее от Time.timeScale).
        if (Finished || Time.unscaledTime < m_NextRefresh)
            return;
        m_NextRefresh = Time.unscaledTime + 0.2f;
        RefreshStatus();
    }

    // Считает игрушки, лежащие внутри коробки и не находящиеся в руке.
    public int CountToysInBox()
    {
        if (toys == null || boxZone == null)
            return 0;

        var count = 0;
        var half = boxZone.size * 0.5f; // Половина размеров бокса — для проверки попадания в него.
        foreach (var toy in toys)
        {
            // Игрушка в руке не засчитывается.
            if (toy == null || toy.IsHeld)
                continue;

            // Переводим центр игрушки в локальные координаты бокса и проверяем, что он внутри границ.
            var local = boxZone.transform.InverseTransformPoint(toy.Center()) - boxZone.center;
            if (Mathf.Abs(local.x) <= half.x && Mathf.Abs(local.y) <= half.y && Mathf.Abs(local.z) <= half.z)
                count++;
        }
        return count;
    }

    // Вызывается кнопкой «ПРОВЕРИТЬ»: фиксирует результат и завершает задание.
    public void PressCheck()
    {
        if (Finished)
            return; // Повторная проверка не имеет смысла.

        LastCount = CountToysInBox();
        LastScore = Mathf.Clamp(LastCount * pointsPerToy, 0, MaxScore); // Баллы в пределах максимума.
        Attempts++;
        Finished = true;

        RefreshStatus();
    }

    // Кнопка «Заново»: возвращает все игрушки на стартовые позиции и сбрасывает задание.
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

    // Переход в сцену меню.
    void OpenMenu()
    {
        if (!string.IsNullOrEmpty(menuScene))
            SceneManager.LoadScene(menuScene);
    }

    // Преобразует число собранных игрушек в словесную оценку.
    public static string GradeFor(int count, int total)
    {
        if (total <= 0)
            return "-";
        var missing = total - count; // Сколько игрушек не собрано.
        if (missing <= 0)
            return "Отлично";
        if (missing == 1)
            return "Хорошо";
        if (missing == 2)
            return "Удовлетворительно";
        return "Требуется повторение";
    }

    // Формирует текст статуса/результата для отображения на панели.
    public string BuildStatusText()
    {
        var total = toys != null ? toys.Length : 0;
        var sb = new StringBuilder();

        if (!Finished)
        {
            // Ещё идёт задание: инструкция и текущий прогресс.
            sb.AppendLine("Соберите все игрушки в коробку");
            sb.AppendLine("и нажмите кнопку «ПРОВЕРИТЬ»");
            sb.AppendLine();
            sb.AppendLine($"В коробке сейчас: {CountToysInBox()} / {total}");
            sb.AppendLine($"Попыток: {Attempts}");
        }
        else
        {
            // Задание завершено: показываем результат, баллы и оценку.
            sb.AppendLine($"Результат: {LastCount} из {total} игрушек");
            sb.AppendLine($"Баллы: {LastScore} из {MaxScore}");
            sb.AppendLine($"Оценка: {GradeFor(LastCount, total)}");
            sb.AppendLine();
            sb.AppendLine($"Попыток: {Attempts}");
            sb.AppendLine("Нажмите «ЗАНОВО», чтобы повторить");
        }

        return sb.ToString();
    }

    // Обновляет текстовое поле статуса, если оно назначено.
    public void RefreshStatus()
    {
        if (statusText != null)
            statusText.text = BuildStatusText();
    }
}
