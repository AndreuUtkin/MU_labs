using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// Вращает объект вокруг локальной оси — открывает/закрывает дверь (ось Y) или крышку
// сундука (ось X), как на петлях.
//
// Важно: ручка подписывается на события здесь, в Awake() (во время выполнения).
// Подписка на события XRGrabInteractable из скрипта сборки сцены в редакторе НЕ
// сохраняется вместе со сценой (слушатели, добавленные в режиме редактирования,
// существуют только в рантайме). Именно поэтому раньше дверь «застревала» закрытой.
public class HingeDoor : MonoBehaviour
{
    [Tooltip("Интерактивный объект захвата на ручке; открытие/закрытие следует за его выбором.")]
    public XRGrabInteractable handle;
    [Tooltip("Локальная ось, вокруг которой поворачивается объект (Y для двери, X для крышки).")]
    public Vector3 axis = Vector3.up;
    [Tooltip("Целевой угол поворота (в градусах) вокруг оси петли в открытом состоянии.")]
    public float openAngle = -75f;
    [Tooltip("Скорость поворота в градусах в секунду.")]
    public float speed = 90f;
    [Tooltip("Закрывать снова при отпускании ручки. Если выключено — дверь остаётся там, где её оставили.")]
    public bool closeOnRelease;

    float m_CurrentAngle; // Текущий угол поворота (двигается к целевому).
    float m_TargetAngle;  // Целевой угол: 0 — закрыто, openAngle — открыто.

    // У ручки есть собственный кинематический Rigidbody (это требование XRGrabInteractable).
    // Rigidbody, вложенный в другой Rigidbody, не наследует трансформацию родителя,
    // поэтому ручка «зависала бы» в воздухе при повороте двери. Мы запоминаем её
    // положение покоя и каждый кадр в LateUpdate заново ставим её на дверь.
    Vector3 m_HandleLocalPos;     // Позиция ручки относительно двери (в локальных координатах двери).
    Quaternion m_HandleLocalRot;  // Поворот ручки относительно двери.
    bool m_HasHandleRest;         // Удалось ли запомнить положение покоя ручки.

    // Открыта ли дверь (целевой угол отличается от нуля).
    public bool IsOpen => !Mathf.Approximately(m_TargetAngle, 0f);

    void Awake()
    {
        // Если ручка назначена в инспекторе — подписываемся на неё сразу.
        if (handle != null)
            Bind(handle);
    }

    // Подписка на конкретную ручку (вызывается также извне для ленивой привязки).
    public void Bind(XRGrabInteractable grab)
    {
        if (grab == null)
            return;
        handle = grab;

        // Сначала снимаем старые подписки (чтобы не задвоить), затем добавляем новые.
        grab.selectEntered.RemoveListener(OnGrabbed);
        grab.selectExited.RemoveListener(OnReleased);
        grab.selectEntered.AddListener(OnGrabbed);
        grab.selectExited.AddListener(OnReleased);

        // Запоминаем, где ручка стоит на двери, пока дверь закрыта (положение покоя).
        var t = grab.transform;
        m_HandleLocalPos = transform.InverseTransformPoint(t.position);
        m_HandleLocalRot = Quaternion.Inverse(transform.rotation) * t.rotation;
        m_HasHandleRest = true;
    }

    // Захват переключает дверь: первое взятие открывает, повторное — закрывает.
    // (Если включён closeOnRelease — наоборот: открывает при захвате и закрывает при отпускании.)
    void OnGrabbed(SelectEnterEventArgs args)
    {
        if (closeOnRelease)
            Open();
        else
            Toggle();
    }

    void OnReleased(SelectExitEventArgs args)
    {
        if (closeOnRelease)
            Close();
    }

    // Публичные методы управления состоянием двери.
    public void Open() => m_TargetAngle = openAngle;
    public void Close() => m_TargetAngle = 0f;
    public void Toggle() => m_TargetAngle = IsOpen ? 0f : openAngle;

    void Update()
    {
        // Плавно (с заданной скоростью) двигаем текущий угол к целевому и поворачиваем объект.
        m_CurrentAngle = Mathf.MoveTowards(m_CurrentAngle, m_TargetAngle, speed * Time.deltaTime);
        transform.localRotation = Quaternion.AngleAxis(m_CurrentAngle, axis);
    }

    // Заново ставим ручку на (уже повёрнутую) дверь, переопределяя её Rigidbody,
    // который сам не следует за Rigidbody-родителем.
    void LateUpdate()
    {
        if (!m_HasHandleRest || handle == null)
            return;

        handle.transform.SetPositionAndRotation(
            transform.TransformPoint(m_HandleLocalPos),   // Позиция ручки в мировых координатах после поворота двери.
            transform.rotation * m_HandleLocalRot);        // И соответствующий поворот.
    }
}
