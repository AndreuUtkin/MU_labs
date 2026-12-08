using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// Демонстрация работы с GetComponent и физикой (ЛР5): при захвате объекта меняем его
// массу и придаём импульс (толчок), а на мировой текстовой метке рядом с объектом
// показываем текущую массу. После отпускания масса плавно возвращается к исходной.
[RequireComponent(typeof(XRGrabInteractable))]
public class PhysicsForceOnGrab : MonoBehaviour
{
    public float massOnGrab = 5f;          // Масса, которая ставится объекту при захвате.
    public float pushForce = 3f;           // Величина прикладываемой силы.
    public ForceMode pushForceMode = ForceMode.Impulse; // Режим силы (импульс — мгновенный толчок).
    public Vector3 pushDirection = Vector3.up; // Направление толчка.
    public bool restoreMass = true;        // Возвращать ли массу к исходной после отпускания.
    public float massRestoreSpeed = 4f;    // Скорость плавного возврата массы.

    [Tooltip("Мировая метка, показывающая текущую массу (необязательно).")]
    public Text massLabel;
    public string labelFormat = "Масса: {0:0.0} кг"; // Формат текста метки.

    XRGrabInteractable m_Grab; // Компонент захвата.
    Rigidbody m_Body;          // Физическое тело объекта.
    float m_OriginalMass;      // Исходная (родная) масса.
    bool m_Grabbed;            // Захвачен ли объект сейчас.
    float m_RestoreTimer;      // Прогресс плавного возврата массы (0..1).
    float m_ShownMass = -1f;   // Масса, которая сейчас отображена на метке (кэш для оптимизации).

    // Текущая масса объекта (для внешнего чтения).
    public float CurrentMass => m_Body != null ? m_Body.mass : 0f;

    void Awake()
    {
        m_Grab = GetComponent<XRGrabInteractable>();

        // Получаем Rigidbody или добавляем его, если его нет.
        m_Body = GetComponent<Rigidbody>();
        if (m_Body == null)
            m_Body = gameObject.AddComponent<Rigidbody>();
        m_OriginalMass = m_Body.mass;

        // Подписываемся на захват/отпускание.
        m_Grab.selectEntered.AddListener(OnGrabbed);
        m_Grab.selectExited.AddListener(OnReleased);
    }

    void Start()
    {
        RefreshLabel(); // При старте сразу показываем массу.
    }

    void OnDestroy()
    {
        // Отписываемся от событий.
        if (m_Grab == null)
            return;
        m_Grab.selectEntered.RemoveListener(OnGrabbed);
        m_Grab.selectExited.RemoveListener(OnReleased);
    }

    // При захвате: меняем массу, прикладываем силу-толчок и обновляем метку.
    void OnGrabbed(SelectEnterEventArgs args)
    {
        m_Grabbed = true;
        m_RestoreTimer = 0f;
        m_Body.mass = massOnGrab;
        m_Body.AddForce(pushDirection.normalized * pushForce, pushForceMode);
        RefreshLabel();
    }

    // При отпускании: если возврат массы выключен — сразу восстанавливаем исходную массу.
    void OnReleased(SelectExitEventArgs args)
    {
        m_Grabbed = false;
        if (!restoreMass)
        {
            m_Body.mass = m_OriginalMass;
            RefreshLabel();
        }
    }

    void Update()
    {
        // Если объект не в руке и включён возврат массы — плавно интерполируем массу обратно к исходной.
        if (!m_Grabbed && restoreMass && !Mathf.Approximately(m_Body.mass, m_OriginalMass))
        {
            m_RestoreTimer += Time.deltaTime * massRestoreSpeed;
            m_Body.mass = Mathf.Lerp(massOnGrab, m_OriginalMass, Mathf.Clamp01(m_RestoreTimer));
        }

        RefreshLabel();
    }

    // Обновляет текст метки, но только если масса заметно изменилась (чтобы не создавать
    // новую строку каждый кадр — это лишние аллокации и нагрузка на GC).
    void RefreshLabel()
    {
        if (massLabel == null || m_Body == null)
            return;
        if (Mathf.Abs(m_ShownMass - m_Body.mass) < 0.005f)
            return;
        m_ShownMass = m_Body.mass;
        massLabel.text = string.Format(labelFormat, m_Body.mass);
    }

    // Отладочная отрисовка в редакторе: сфера вокруг объекта и стрелка направления толчка.
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, 0.1f);
        Vector3 dir = pushDirection.normalized * pushForce;
        Gizmos.DrawLine(transform.position, transform.position + dir);
    }
}
