using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(Animator))]
public class HeroController : MonoBehaviour
{
    [Header("Movement")]
    public float walkSpeed = 3f;
    public float runSpeed = 6f;
    public float acceleration = 40f;        // як швидко розганяємось
    public float stopDeceleration = 20f;    // як швидко зупиняємось

    [Header("Physics")]
    public float rigidbodyDrag = 3f;
    public RigidbodyInterpolation interpolation = RigidbodyInterpolation.Interpolate;

    [Header("Animator")]
    public string horizontalParam = "Horizontal";
    public string verticalParam = "Vertical";
    public float animDampTime = 0.05f;
    public float animSpeedScale = 0.67f; // множник для відповідності Y у Blend Tree, налаштуйте

    [Header("Blend Tree Mode")]
    public bool useDiscreteVertical = true; // якщо true -> Vertical = 0 / 2 / 4 (точно як у ваших позиціях)
    public float walkThreshold = 0.1f;      // поріг для переходу в ходу
    public float runThreshold = 3.5f;       // поріг для переходу в бігу

    [Header("Options")]
    public bool faceMovementDirection = true;
    public float faceSlerpSpeed = 10f;

    Rigidbody rb;
    Animator animator;
    Vector3 currentVelocity = Vector3.zero;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        animator = GetComponent<Animator>();

        // Синхронізуємо аніматор з фізичним оновленням
        animator.updateMode = AnimatorUpdateMode.Fixed;
        animator.animatePhysics = true; // синхронізує трансформи з фізикою

        // Налаштування Rigidbody для кращої поведінки
        rb.interpolation = interpolation;
        rb.linearDamping = rigidbodyDrag;
        rb.constraints |= RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;

        // Якщо потрібно, можна також заморозити Y-обертання, щоб персонаж не вертівся
        rb.constraints |= RigidbodyConstraints.FreezeRotationY;
    }

    void FixedUpdate()
    {
        // Вхід — старий Input Manager. Замініть, якщо використовуєте New Input System.
        float h = Input.GetAxis("Horizontal");
        float v = Input.GetAxis("Vertical");

        Vector3 input = new Vector3(h, 0f, v);
        float inputMag = Mathf.Clamp01(input.magnitude);

        bool running = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        float targetSpeed = inputMag > 0.01f ? (running ? runSpeed : walkSpeed) : 0f;
        Vector3 desiredVel = inputMag > 0.01f ? input.normalized * targetSpeed : Vector3.zero;

        // Плавне прискорення / гальмування
        if (desiredVel.sqrMagnitude > currentVelocity.sqrMagnitude)
        {
            // розгін
            currentVelocity = Vector3.MoveTowards(currentVelocity, desiredVel, acceleration * Time.fixedDeltaTime);
        }
        else
        {
            // гальмування — швидше зупинка
            currentVelocity = Vector3.MoveTowards(currentVelocity, desiredVel, stopDeceleration * Time.fixedDeltaTime);
        }

        // Призначаємо фізичну швидкість (зберігаємо Y компонент для гравітації)
        Vector3 newVel = new Vector3(currentVelocity.x, rb.linearVelocity.y, currentVelocity.z);
        rb.linearVelocity = newVel;

        // Оновлення параметрів Animator — дуже важливо використовувати Time.fixedDeltaTime тут
        animator.SetFloat(horizontalParam, h, animDampTime, Time.fixedDeltaTime);

        float verticalParamValue;
        float horizontalForAnim = h;

        if (useDiscreteVertical)
        {
            // Дискретна мапа: 0 (idle), 2 (walk), 4 (run) — під вашу Freeform Cartesian позицію Y
            float planarSpeed = new Vector2(currentVelocity.x, currentVelocity.z).magnitude;
            if (planarSpeed < walkThreshold) verticalParamValue = 0f;
            else if (planarSpeed < runThreshold) verticalParamValue = 2f;
            else verticalParamValue = 4f;
        }
        else
        {
            // Безперервна мапа: масштабуємо фактичну швидкість у Y шкалу вашого blend-tree
            float planarSpeed = new Vector2(currentVelocity.x, currentVelocity.z).magnitude;
            verticalParamValue = planarSpeed * animSpeedScale;
        }

        animator.SetFloat(verticalParam, verticalParamValue, animDampTime, Time.fixedDeltaTime);

        // Поворот в напрямку руху (опціонально)
        if (faceMovementDirection && new Vector2(currentVelocity.x, currentVelocity.z).sqrMagnitude > 0.001f)
        {
            Vector3 look = new Vector3(currentVelocity.x, 0f, currentVelocity.z).normalized;
            transform.forward = Vector3.Slerp(transform.forward, look, faceSlerpSpeed * Time.fixedDeltaTime);
        }
    }

    // Виклик для налаштування PhysicsMaterial (опціонально)
    // Підтримуємо старі та нові назви типів через препроцесор (щоб код компілювався в різних версіях Unity).
    [ContextMenu("AddHighFrictionMaterialToCollider")]
    void AddHighFrictionMaterialToCollider()
    {
        Collider col = GetComponent<Collider>();
        if (col == null) return;

#if UNITY_2023_1_OR_NEWER
        // Нова назва типів у новіших версіях Unity
        PhysicsMaterial mat = new PhysicsMaterial("HighFriction");
        mat.dynamicFriction = 1f;
        mat.staticFriction = 1f;
        mat.frictionCombine = PhysicsMaterialCombine.Multiply; // або Maximum
        col.material = mat;
        Debug.Log("High friction PhysicsMaterial assigned to collider.");
#else
        // Стара назва (для сумісності)
        PhysicMaterial mat = new PhysicMaterial("HighFriction");
        mat.dynamicFriction = 1f;
        mat.staticFriction = 1f;
        mat.frictionCombine = PhysicMaterialCombine.Multiply; // або Maximum
        col.material = mat;
        Debug.Log("High friction PhysicMaterial assigned to collider.");
#endif
    }
}