using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// Тренажёр «нажми кнопки по порядку». Игрок должен нажимать кнопки в заданной
// последовательности: при правильном нажатии зажигается соответствующий индикатор,
// при ошибке прогресс сбрасывается. Когда все кнопки нажаты по порядку — включается
// индикатор завершения и показывается сообщение об успехе.
public class TrainerSequence : MonoBehaviour
{
    public XRSimpleInteractable[] buttonsInOrder; // Кнопки в правильном порядке нажатия.
    public IndicatorLight[] stepIndicators;       // Индикаторы шагов (по одному на шаг).
    public IndicatorLight completionIndicator;    // Индикатор завершения.
    public GameObject completionMessage;          // Сообщение, показываемое при успехе.

    int m_Step; // Текущий ожидаемый шаг последовательности (сколько уже нажато правильно).

    void Awake()
    {
        // Подписываем каждый кнопке свой индекс (важно: index — локальная копия для замыкания).
        for (var i = 0; i < buttonsInOrder.Length; i++)
        {
            var index = i;
            buttonsInOrder[i].selectEntered.AddListener(_ => OnButtonPressed(index));
        }

        // Скрываем сообщение успеха и приводим индикаторы в исходное состояние.
        if (completionMessage != null)
            completionMessage.SetActive(false);
        RefreshIndicators();
    }

    // Обработка нажатия кнопки с индексом index.
    void OnButtonPressed(int index)
    {
        if (index == m_Step)
        {
            // Нажата правильная кнопка — двигаемся к следующему шагу.
            m_Step++;
            RefreshIndicators();
            if (m_Step >= buttonsInOrder.Length)
                OnCompleted(); // Все шаги пройдены.
        }
        else if (index != m_Step - 1)
        {
            // Нажата не та кнопка (и не та же самая повторно) — сбрасываем прогресс с начала.
            m_Step = 0;
            RefreshIndicators();
        }
    }

    // Обновляет индикаторы шагов и индикатор завершения по текущему прогрессу.
    void RefreshIndicators()
    {
        if (stepIndicators != null)
        {
            for (var i = 0; i < stepIndicators.Length; i++)
            {
                if (stepIndicators[i] != null)
                    stepIndicators[i].SetOn(i < m_Step); // Шаги до текущего — горят.
            }
        }

        if (completionIndicator != null)
            completionIndicator.SetOn(m_Step >= buttonsInOrder.Length); // Все пройдены — горит.
    }

    // Успешное завершение последовательности.
    void OnCompleted()
    {
        if (completionMessage != null)
            completionMessage.SetActive(true);
    }
}
