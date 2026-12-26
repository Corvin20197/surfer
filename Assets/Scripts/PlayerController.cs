using System.Collections;
using UnityEngine;

public class PlayerController : MonoBehaviour
{
    private CharacterController controller;

    private Animator animator;
    private Vector3 normalCenter;

    private static readonly int JumpHash = Animator.StringToHash("Jump");
    private static readonly int SlideHash = Animator.StringToHash("Slide");

    private Vector3 moveDirection;

    [Header("Invalid Lane Settings")]
    public float invalidAttemptWindow = 2f;

    private int invalidAttemptCount = 0;
    private float lastInvalidAttemptTime = -100f;
    private bool gameEnded = false;

    [Header("Police Integration")]
    public System.Action OnInvalidLaneAttempt;
    public int CurrentLane => targetLane;

    [Header("Movement Settings")]
    public float laneDistance = 2.5f; // Расстояние между линиями (-2.5, 0, 2.5)
    private int targetLane = 1; // 0 - левая, 1 - центр, 2 - правая

    public float jumpForce = 6f;     // Сила прыжка
    public float gravity = 20f;      // Гравитация
    public float laneChangeSpeed = 15f; // Скорость смены полосы

    [Header("Slide Settings")]
    private bool isSliding = false;
    public float slideDuration = 0.5f; // Длительность подката
    private float normalHeight;
    public float slideHeight = 0.5f;   // Высота коллайдера при подкате

    private Vector3 normalScale;
    public float slideScaleY = 0.4f;   // Сплющивание персонажа визуально

    [Header("PowerUps")]
    public static bool IsMagnetActive { get; private set; }
    public bool HasShield { get; private set; }
    public float shieldDiameter = 1.15f;
    public float shieldCenterY = 0.6f;

    private Coroutine magnetRoutine;
    private Coroutine shieldRoutine;
    private GameObject shieldVisual;

    void Start()
    {
        IsMagnetActive = false;
        HasShield = false;

        controller = GetComponent<CharacterController>();
        if (controller == null)
        {
            controller = gameObject.AddComponent<CharacterController>();
        }

        normalHeight = controller.height;
        normalCenter = controller.center;

        // Ищем Animator на модели или её дочерних объектах
        animator = GetComponentInChildren<Animator>();
        normalScale = transform.localScale;
    }

    void OnDestroy()
    {
        IsMagnetActive = false;
        RemoveShieldVisual();
    }

    void Update()
    {
        // 1. Управление сменой полосы
        if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A))
        {
            if (targetLane > 0)
            {
                targetLane--;
            }
            else
            {
                HandleInvalidLaneAttempt();
            }
        }

        if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D))
        {
            if (targetLane < 2)
            {
                targetLane++;
            }
            else
            {
                HandleInvalidLaneAttempt();
            }
        }

        // Вычисляем целевую позицию по X для нужной линии
        float targetX = 0f;
        if (targetLane == 0) targetX = -laneDistance;
        else if (targetLane == 1) targetX = 0f;
        else if (targetLane == 2) targetX = laneDistance;

        // Плавно интерполируем текущую позицию X к целевой
        float currentX = transform.position.x;
        float newX = Mathf.Lerp(currentX, targetX, Time.deltaTime * laneChangeSpeed);

        // 2. Получаем текущую динамическую скорость бега из ScoreManager
        float currentForwardSpeed = 10f;
        if (ScoreManager.Instance != null)
        {
            currentForwardSpeed = ScoreManager.Instance.GetCurrentSpeed();
        }
        float moveZ = currentForwardSpeed;

        // 3. Прыжок, Подкат и гравитация
        if (controller.isGrounded)
        {
            moveDirection.y = -0.5f;

            // Прыжок (W, Стрелка вверх или Пробел)
            if ((Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W)) && !isSliding)
            {
                moveDirection.y = jumpForce;
                if (animator != null)
                {
                    animator.ResetTrigger(SlideHash);
                    animator.SetTrigger(JumpHash);
                }
            }

            // Подкат (S или Стрелка вниз)
            if ((Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow)) && !isSliding)
            {
                StartCoroutine(SlideRoutine());
            }
        }
        else
        {
            moveDirection.y -= gravity * Time.deltaTime;
        }

        // Вычисляем смещение по X за этот кадр
        float xMoveDelta = newX - currentX;

        // Собираем итоговый вектор движения
        Vector3 finalMove = new Vector3(xMoveDelta / Time.deltaTime, moveDirection.y, moveZ);

        controller.Move(finalMove * Time.deltaTime);
    }

    public void ActivateMagnet(float duration)
    {
        if (magnetRoutine != null)
        {
            StopCoroutine(magnetRoutine);
        }
        magnetRoutine = StartCoroutine(MagnetRoutine(duration));
    }

    private IEnumerator MagnetRoutine(float duration)
    {
        IsMagnetActive = true;
        yield return new WaitForSeconds(duration);
        IsMagnetActive = false;
        magnetRoutine = null;
    }

    public void ActivateShield(float duration)
    {
        if (shieldRoutine != null)
        {
            StopCoroutine(shieldRoutine);
        }
        shieldRoutine = StartCoroutine(ShieldRoutine(duration));
    }

    private IEnumerator ShieldRoutine(float duration)
    {
        HasShield = true;
        CreateShieldVisual();

        yield return new WaitForSeconds(duration);

        RemoveShieldVisual();
        HasShield = false;
        shieldRoutine = null;
    }

    private void CreateShieldVisual()
    {
        if (shieldVisual != null) return;

        shieldVisual = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        shieldVisual.name = "ShieldVisual";
        shieldVisual.transform.SetParent(transform, false);
        shieldVisual.transform.localPosition = new Vector3(0f, shieldCenterY, 0f);
        shieldVisual.transform.localRotation = Quaternion.identity;

        // Компенсируем масштаб игрока, чтобы сфера оставалась ровной
        Vector3 parentScale = transform.lossyScale;
        shieldVisual.transform.localScale = new Vector3(
            parentScale.x != 0f ? shieldDiameter / parentScale.x : shieldDiameter,
            parentScale.y != 0f ? shieldDiameter / parentScale.y : shieldDiameter,
            parentScale.z != 0f ? shieldDiameter / parentScale.z : shieldDiameter
        );

        Collider col = shieldVisual.GetComponent<Collider>();
        if (col != null)
        {
            Destroy(col);
        }

        Renderer rend = shieldVisual.GetComponent<Renderer>();
        if (rend != null)
        {
            Shader transparentShader = Shader.Find("Universal Render Pipeline/Unlit");
            if (transparentShader == null)
            {
                transparentShader = Shader.Find("Universal Render Pipeline/Lit");
            }
            if (transparentShader == null)
            {
                transparentShader = Shader.Find("Unlit/Transparent");
            }
            if (transparentShader == null)
            {
                transparentShader = Shader.Find("Standard");
            }

            Material mat = new Material(transparentShader);
            Color shieldColor = new Color(0.2f, 0.85f, 1f, 0.25f);

            if (mat.HasProperty("_BaseColor"))
            {
                mat.SetColor("_BaseColor", shieldColor);
            }
            if (mat.HasProperty("_Color"))
            {
                mat.SetColor("_Color", shieldColor);
            }

            if (mat.HasProperty("_Surface"))
            {
                mat.SetFloat("_Surface", 1f);
                mat.SetFloat("_Blend", 0f);
                mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_ZWrite", 0);
                mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            }
            else if (mat.HasProperty("_Mode"))
            {
                mat.SetFloat("_Mode", 3);
                mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_ZWrite", 0);
                mat.DisableKeyword("_ALPHATEST_ON");
                mat.EnableKeyword("_ALPHABLEND_ON");
                mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                mat.renderQueue = 3000;
            }

            rend.material = mat;
        }
    }

    private void RemoveShieldVisual()
    {
        if (shieldVisual != null)
        {
            Destroy(shieldVisual);
            shieldVisual = null;
        }
    }

    // Корутина для логики подката
    private IEnumerator SlideRoutine()
    {
        isSliding = true;

        // Уменьшаем коллайдер, сохраняя его нижнюю точку
        controller.height = slideHeight;
        controller.center = new Vector3(
            normalCenter.x,
            normalCenter.y - (normalHeight - slideHeight) / 2f,
            normalCenter.z
        );

        // Запускаем визуальную анимацию подката
        if (animator != null)
        {
            animator.ResetTrigger(JumpHash);
            animator.SetTrigger(SlideHash);
        }

        yield return new WaitForSeconds(slideDuration);

        // Восстанавливаем коллайдер
        controller.height = normalHeight;
        controller.center = normalCenter;

        isSliding = false;
    }

    // 4. Детект столкновения с препятствиями с защитой от ложных срабатываний при спавне/земле
    private void OnControllerColliderHit(ControllerColliderHit hit)
    {
        // Игнорируем дорогу и монетки
        if (hit.gameObject.CompareTag("Road") || hit.gameObject.CompareTag("Coin"))
            return;

        // Игнорируем касания земли снизу (приземление или старт игры)
        if (hit.normal.y > 0.5f)
            return;

        // Если активен щит — гасим столкновение и убираем щит
        if (HasShield)
        {
            HasShield = false;
            RemoveShieldVisual();

            if (shieldRoutine != null)
            {
                StopCoroutine(shieldRoutine);
                shieldRoutine = null;
            }
            return;
        }

        // Если врезались в препятствие спереди или сбоку — проигрыш
        if (GameManager.Instance != null)
        {
            GameManager.Instance.GameOver();
        }
    }

    private void HandleInvalidLaneAttempt()
    {
        if (gameEnded)
            return;

        // Если интервал истёк — начинаем отсчёт заново
        if (Time.time - lastInvalidAttemptTime > invalidAttemptWindow)
        {
            invalidAttemptCount = 0;
        }

        invalidAttemptCount++;
        lastInvalidAttemptTime = Time.time;

        // Сообщаем полицейскому о попытке
        OnInvalidLaneAttempt?.Invoke();

        Debug.Log("Попытка выйти за границу: " + invalidAttemptCount);

        // Вторая попытка — проигрыш
        if (invalidAttemptCount >= 2)
        {
            gameEnded = true;

            if (GameManager.Instance != null)
            {
                GameManager.Instance.GameOver();
            }
        }
    }
}