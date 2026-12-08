using UnityEngine;

// Столкновения игрока со сценой (стены, мебель).
//
// XR Device Simulator (и обычное перемещение головы в масштабе комнаты) двигает камеру
// напрямую, в обход коллизий locomotion-контроллера (CharacterController). Поэтому
// каждый кадр мы «протягиваем» капсулу вокруг головы из её прошлой корректной позиции
// в новую. Если на пути есть геометрия — сдвигаем весь риг назад, чтобы голова
// остановилась у поверхности и скользила вдоль неё. Работает с любым типом коллайдеров
// (включая невыпуклые MeshCollider) и не даёт «протуннелировать» сквозь тонкие стены.
public class PlayerCollision : MonoBehaviour
{
    [Tooltip("Горизонтальный зазор от стен (также не даёт ближней плоскости камеры войти в стену).")]
    public float radius = 0.25f;
    [Tooltip("Коллайдеры ниже этой высоты над полом (ковры, пороги) не считаются препятствием.")]
    public float minBlockHeight = 0.5f;
    [Tooltip("Перемещения больше этого значения за кадр считаются телепортом и не проверяются свипом.")]
    public float teleportThreshold = 1.5f;

    const float Skin = 0.01f; // Небольшой «зазор», чтобы не залипать впритык к поверхности.
    const int MaxSlides = 3;  // Сколько раз разрешено скользить по поверхностям за один кадр.

    Camera m_Camera;        // Камера (голова) игрока.
    Vector3 m_LastHead;     // Прошлая корректная позиция головы (на плоскости пола).
    bool m_HasLast;         // Запомнили ли мы прошлую позицию (первый кадр — нет).

    void Awake() => m_Camera = GetComponentInChildren<Camera>();

    void LateUpdate()
    {
        // Если камеры ещё нет — пробуем найти её.
        if (m_Camera == null)
        {
            m_Camera = GetComponentInChildren<Camera>();
            if (m_Camera == null)
                return;
        }

        var head = HeadOnFloorPlane(); // Текущая позиция головы, спроецированная на уровень пола.

        // Первый кадр: запоминаем позицию и на всякий случай выталкиваем риг из геометрии.
        if (!m_HasLast)
        {
            m_LastHead = head;
            m_HasLast = true;
            PushOutOfGeometry();
            return;
        }

        // Смещение головы за кадр (только по горизонтали).
        var delta = head - m_LastHead;
        delta.y = 0f;
        var dist = delta.magnitude;

        if (dist < 1e-5f)
        {
            m_LastHead = head; // Практически не двигались — просто обновляем «прошлую» позицию.
            return;
        }

        if (dist > teleportThreshold)
        {
            // Телепорт / респавн: принимаем новую позицию как есть, но следим,
            // чтобы не оказаться внутри геометрии.
            m_LastHead = head;
            PushOutOfGeometry();
            return;
        }

        // Проверяем перемещение свипом капсулы и получаем разрешённую (безопасную) позицию.
        var allowed = Sweep(m_LastHead, delta);

        // Разница между допустимой и фактической позицией — насколько надо сдвинуть риг назад.
        var correction = allowed - head;
        correction.y = 0f;
        if (correction.sqrMagnitude > 1e-8f)
        {
            transform.position += correction;
            head = allowed;
        }
        m_LastHead = head;
        PushOutOfGeometry();
    }

    // Страховка на случай появления/телепорта внутри стены или мебели:
    // выталкивает риг наружу через ближайшую горизонтальную грань коллайдера.
    void PushOutOfGeometry()
    {
        var floorY = transform.position.y;
        // Нижняя и верхняя точки капсулы проверки.
        var p1 = new Vector3(m_LastHead.x, floorY + minBlockHeight + radius, m_LastHead.z);
        var p2 = new Vector3(m_LastHead.x, Mathf.Max(m_Camera.transform.position.y, p1.y), m_LastHead.z);

        var hits = Physics.OverlapCapsule(p1, p2, radius * 0.5f, ~0, QueryTriggerInteraction.Ignore);
        foreach (var col in hits)
        {
            // Пропускаем пустые/триггерные коллайдеры и коллайдеры самого игрока.
            if (col == null || col.isTrigger || col.transform.IsChildOf(transform))
                continue;

            // Свободно летающие предметы (игрушки, кубы) не выталкивают игрока; статичная сцена и кинематические двери — да.
            var rb = col.attachedRigidbody;
            if (rb != null && !rb.isKinematic)
                continue;

            var b = col.bounds;
            // Если голова по высоте вне коллайдера — он не мешает.
            if (m_LastHead.y < b.min.y || m_LastHead.y > b.max.y)
                continue;

            // Выбираем ближайшую горизонтальную грань, через которую вытолкнуть игрока.
            var dxMin = m_LastHead.x - b.min.x;
            var dxMax = b.max.x - m_LastHead.x;
            var dzMin = m_LastHead.z - b.min.z;
            var dzMax = b.max.z - m_LastHead.z;
            var best = Mathf.Min(Mathf.Min(dxMin, dxMax), Mathf.Min(dzMin, dzMax));

            var push = Vector3.zero;
            if (best == dxMin) push = Vector3.left * (dxMin + radius + Skin);
            else if (best == dxMax) push = Vector3.right * (dxMax + radius + Skin);
            else if (best == dzMin) push = Vector3.back * (dzMin + radius + Skin);
            else push = Vector3.forward * (dzMax + radius + Skin);

            // Сдвигаем риг и «прошлую» голову, синхронизируем физику и выходим (одного выталкивания достаточно).
            transform.position += push;
            m_LastHead += push;
            Physics.SyncTransforms();
            break;
        }
    }

    // Позиция головы по высоте пола рига (чтобы капсула была стабильной, даже если
    // камера покачивается вверх-вниз при ходьбе).
    Vector3 HeadOnFloorPlane()
    {
        var c = m_Camera.transform.position;
        return new Vector3(c.x, transform.position.y, c.z);
    }

    // «Свип» капсулы из start на смещение delta с учётом скольжения по поверхностям.
    Vector3 Sweep(Vector3 start, Vector3 delta)
    {
        var pos = start;
        var remaining = delta;

        // Пытаемся двигаться; при столкновении сдвигаемся до точки контакта и
        // скользим по поверхности с остатком движения (не более MaxSlides раз).
        for (var i = 0; i < MaxSlides && remaining.sqrMagnitude > 1e-8f; i++)
        {
            var dir = remaining.normalized;
            var len = remaining.magnitude;

            // Если на пути нет препятствия — проходим весь остаток и завершаем.
            if (!CastBlocked(pos, dir, len, out var hit))
            {
                pos += remaining;
                break;
            }

            // Насколько можем пройти до контакта (с учётом зазора).
            var travel = Mathf.Max(0f, hit.distance - Skin);
            pos += dir * travel;

            // Остаток движения убираем по нормали поверхности — получается скольжение вдоль стены.
            var leftover = dir * (len - travel);
            var n = hit.normal;
            n.y = 0f; // Скользим только по горизонтали (вертикаль игнорируем).
            if (n.sqrMagnitude < 1e-6f)
                break;
            n.Normalize();
            remaining = leftover - n * Vector3.Dot(leftover, n);
        }

        return pos;
    }

    // Проверяет, упирается ли капсула в препятствие при движении из origin по dir на length.
    bool CastBlocked(Vector3 origin, Vector3 dir, float length, out RaycastHit best)
    {
        var floorY = transform.position.y;
        var camY = Mathf.Max(m_Camera.transform.position.y, floorY + minBlockHeight + radius * 2f);
        // Нижняя и верхняя точки капсулы для каста.
        var p1 = new Vector3(origin.x, floorY + minBlockHeight + radius, origin.z);
        var p2 = new Vector3(origin.x, camY, origin.z);

        var hits = Physics.CapsuleCastAll(p1, p2, radius, dir, length + Skin, ~0, QueryTriggerInteraction.Ignore);

        best = default;
        var found = false;
        var bestDist = float.MaxValue;

        foreach (var h in hits)
        {
            var col = h.collider;
            // Пропускаем пустые/триггерные коллайдеры и коллайдеры игрока.
            if (col == null || col.isTrigger || col.transform.IsChildOf(transform))
                continue;

            // Свободно летающие предметы не мешают игроку; статичная сцена и кинематические двери — мешают.
            var rb = col.attachedRigidbody;
            if (rb != null && !rb.isKinematic)
                continue;

            // Начали внутри этого коллайдера — по нему нет смысла считать свип.
            if (h.distance <= 0f && h.point == Vector3.zero)
                continue;

            // Игнорируем контакты, похожие на пол/потолок (нормаль почти вертикальна).
            if (Mathf.Abs(h.normal.y) > 0.7f)
                continue;

            // Оставляем самое близкое столкновение.
            if (h.distance < bestDist)
            {
                bestDist = h.distance;
                best = h;
                found = true;
            }
        }

        return found;
    }
}
