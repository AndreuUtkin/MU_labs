using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Универсальный «диспетчер» действий для UI-кнопки: что именно делает кнопка,
// выбирается в инспекторе (сменить цвет, случайный цвет, загрузить сцену, выйти,
// переключить панель, запустить проверку тренажёра).
[RequireComponent(typeof(Button))]
public class UIButtonEvent : MonoBehaviour
{
    // Возможные действия кнопки.
    public enum ButtonAction
    {
        None,
        ChangeColor,
        RandomColor,
        LoadScene,
        Quit,
        TogglePanel,
        CheckTrainer
    }

    public ButtonAction action = ButtonAction.None; // Действие этой кнопки.
    public Renderer colorTarget;                    // Цель для смены цвета (для ChangeColor/RandomColor).
    public Color color = Color.green;               // Цвет для ChangeColor.
    public string sceneName;                        // Сцена для загрузки (для LoadScene).
    public GameObject panel;                        // Панель для переключения (для TogglePanel).
    public ToyCleanupTrainer trainer;               // Тренажёр для проверки (для CheckTrainer).

    Button m_Button; // Кэш кнопки.

    void Awake()
    {
        m_Button = GetComponent<Button>();
        m_Button.onClick.AddListener(OnClick);
    }

    void OnDestroy()
    {
        if (m_Button != null)
            m_Button.onClick.RemoveListener(OnClick);
    }

    // Выбор действия по значению поля action.
    void OnClick()
    {
        switch (action)
        {
            case ButtonAction.ChangeColor:
                if (colorTarget != null)
                    colorTarget.material.color = color; // Закрасить цель заданным цветом.
                break;

            case ButtonAction.RandomColor:
                if (colorTarget != null)
                    colorTarget.material.color = Random.ColorHSV(0f, 1f, 0.5f, 1f, 0.6f, 1f); // Случайный насыщенный цвет.
                break;

            case ButtonAction.LoadScene:
                if (!string.IsNullOrEmpty(sceneName))
                    SceneManager.LoadScene(sceneName); // Загрузить указанную сцену.
                break;

            case ButtonAction.Quit:
                QuitApplication();
                break;

            case ButtonAction.TogglePanel:
                if (panel != null)
                    panel.SetActive(!panel.activeSelf); // Показать/скрыть панель.
                break;

            case ButtonAction.CheckTrainer:
                if (trainer != null)
                    trainer.PressCheck(); // Запустить проверку тренажёра.
                break;
        }
    }

    // Выход из приложения: в редакторе останавливаем Play, в билде закрываем приложение.
    static void QuitApplication()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
