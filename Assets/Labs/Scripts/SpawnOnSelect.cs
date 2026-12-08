using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// При нажатии (select) на объект создаёт набор (spawn) новых кубиков в точке появления.
// Каждый кубик получает случайный или фиксированный цвет, физику и возможность
// захвата. Есть лимит количества — при превышении удаляется самый старый кубик.
// Опционально кубики можно автоматически удалять через заданное время.
[RequireComponent(typeof(XRSimpleInteractable))]
public class SpawnOnSelect : MonoBehaviour
{
    public Transform spawnPoint;     // Точка, где появляются кубики (по умолчанию — сам объект).
    public float spawnSize = 0.15f;  // Размер создаваемого кубика.
    public int maxObjects = 10;      // Максимум одновременно существующих кубиков.
    public float spawnOffsetY = 0.2f; // Смещение появления вверх, чтобы кубик не застревал в кнопке.
    public bool randomColor = true;  // Случайный цвет (true) или фиксированный (false).
    public Color fixedColor = Color.yellow; // Фиксированный цвет, если randomColor выключен.
    public float despawnTime = 0f;   // Время жизни кубика в секундах (0 — не удалять автоматически).

    readonly List<GameObject> m_Spawned = new List<GameObject>(); // Созданные объекты.
    readonly List<float> m_SpawnTimes = new List<float>();        // Время появления каждого объекта (параллельно списку).

    void Awake()
    {
        // Если точка появления не задана — используем собственный трансформ.
        if (spawnPoint == null)
            spawnPoint = transform;

        // Подписываемся на «нажатие» (выбор).
        var interactable = GetComponent<XRSimpleInteractable>();
        interactable.selectEntered.AddListener(OnSelected);
    }

    void OnSelected(SelectEnterEventArgs args)
    {
        // Если достигнут лимит — удаляем самый старый кубик.
        if (m_Spawned.Count >= maxObjects)
            RemoveOldest();

        // Создаём стандартный куб в точке появления (со смещением вверх).
        var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = "Spawned_Cube";
        cube.transform.position = spawnPoint.position + Vector3.up * spawnOffsetY;
        cube.transform.localScale = Vector3.one * spawnSize;

        // Задаём цвет: случайный яркий/насыщенный или фиксированный.
        var renderer = cube.GetComponent<Renderer>();
        renderer.material.color = randomColor
            ? Random.ColorHSV(0f, 1f, 0.5f, 1f, 0.7f, 1f)
            : fixedColor;

        // Добавляем физику и возможность захвата, чтобы кубик можно было брать руками.
        cube.AddComponent<Rigidbody>();
        cube.AddComponent<XRGrabInteractable>();

        // Запоминаем кубик и время его появления.
        m_Spawned.Add(cube);
        m_SpawnTimes.Add(Time.time);
    }

    void Update()
    {
        // Автоудаление по времени (если задано despawnTime > 0).
        if (despawnTime <= 0f)
            return;

        // Идём с конца, чтобы безопасно удалять элементы из списка по индексу.
        for (var i = m_Spawned.Count - 1; i >= 0; i--)
        {
            // Объект мог быть уничтожен извне — просто чистим запись.
            if (m_Spawned[i] == null)
            {
                m_Spawned.RemoveAt(i);
                m_SpawnTimes.RemoveAt(i);
                continue;
            }

            // Время жизни истекло — уничтожаем и убираем из списков.
            if (Time.time - m_SpawnTimes[i] >= despawnTime)
            {
                Destroy(m_Spawned[i]);
                m_Spawned.RemoveAt(i);
                m_SpawnTimes.RemoveAt(i);
            }
        }
    }

    // Удаляет самый старый (первый в списке) кубик, предварительно вычистив «пустые» записи.
    void RemoveOldest()
    {
        while (m_Spawned.Count > 0 && m_Spawned[0] == null)
        {
            m_Spawned.RemoveAt(0);
            m_SpawnTimes.RemoveAt(0);
        }

        if (m_Spawned.Count == 0)
            return;

        Destroy(m_Spawned[0]);
        m_Spawned.RemoveAt(0);
        m_SpawnTimes.RemoveAt(0);
    }
}
