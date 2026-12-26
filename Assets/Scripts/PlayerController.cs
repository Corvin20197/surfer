using System.Collections;
using UnityEngine;

public class PlayerController : MonoBehaviour
{
    private CharacterController controller;
    private PlayerAudio playerAudio;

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
    public float laneDistance = 2.5f;
    private int targetLane = 1;

    public float jumpForce = 6f;
    public float gravity = 20f;
    public float laneChangeSpeed = 15f;

    [Header("Slide Settings")]
    private bool isSliding = false;
    public float slideDuration = 0.5f;
    private float normalHeight;
    public float slideHeight = 0.5f;

    private Vector3 normalScale;
    public float slideScaleY = 0.4f;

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
        gameEnded = false;

        controller = GetComponent<CharacterController>();
        if (controller == null)
        {
            controller = gameObject.AddComponent<CharacterController>();
        }

        playerAudio = GetComponent<PlayerAudio>() ?? GetComponentInChildren<PlayerAudio>();

        normalHeight = controller.height;
        normalCenter = controller.center;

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
        // Быстрый звук прыжка по пробелу (как ты проверил)
        if (Input.GetKeyDown(KeyCode.Space) && !isSliding)
        {
            playerAudio?.PlayJump();
        }

        // 1. Смена полосы
        if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A))
        {
            if (targetLane > 0)
            {
                targetLane--;
                playerAudio?.PlayLaneSwitch();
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
                playerAudio?.PlayLaneSwitch();
            }
            else
            {
                HandleInvalidLaneAttempt();
            }
        }

        float targetX = 0f;
        if (targetLane == 0) targetX = -laneDistance;
        else if (targetLane == 1) targetX = 0f;
        else if (targetLane == 2) targetX = laneDistance;

        float currentX = transform.position.x;
        float newX = Mathf.Lerp(currentX, targetX, Time.deltaTime * laneChangeSpeed);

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

            if ((Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W)) && !isSliding)
            {
                moveDirection.y = jumpForce;
                if (animator != null)
                {
                    animator.ResetTrigger(SlideHash);
                    animator.SetTrigger(JumpHash);
                }
            }

            if ((Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow)) && !isSliding)
            {
                StartCoroutine(SlideRoutine());
            }
        }
        else
        {
            moveDirection.y -= gravity * Time.deltaTime;
        }

        float xMoveDelta = newX - currentX;
        Vector3 finalMove = new Vector3(xMoveDelta / Time.deltaTime, moveDirection.y, moveZ);
        controller.Move(finalMove * Time.deltaTime);
    }

    public void ActivateMagnet(float duration)
    {
        playerAudio?.PlayPowerUp();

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
        playerAudio?.PlayPowerUp();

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
            Shader transparentShader = Shader.Find("Universal Render Pipeline/Unlit")
                ?? Shader.Find("Universal Render Pipeline/Lit")
                ?? Shader.Find("Unlit/Transparent")
                ?? Shader.Find("Standard");

            Material mat = new Material(transparentShader);
            Color shieldColor = new Color(0.2f, 0.85f, 1f, 0.25f);

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", shieldColor);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", shieldColor);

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

    private IEnumerator SlideRoutine()
    {
        isSliding = true;
        playerAudio?.PlaySlide();

        controller.height = slideHeight;
        controller.center = new Vector3(
            normalCenter.x,
            normalCenter.y - (normalHeight - slideHeight) / 2f,
            normalCenter.z
        );

        if (animator != null)
        {
            animator.ResetTrigger(JumpHash);
            animator.SetTrigger(SlideHash);
        }

        yield return new WaitForSeconds(slideDuration);

        controller.height = normalHeight;
        controller.center = normalCenter;

        isSliding = false;
    }

    private void OnControllerColliderHit(ControllerColliderHit hit)
    {
        if (gameEnded) return;

        if (hit.gameObject.CompareTag("Road") || hit.gameObject.CompareTag("Coin"))
            return;

        if (hit.normal.y > 0.5f)
            return;

        if (HasShield)
        {
            HasShield = false;
            RemoveShieldVisual();
            playerAudio?.PlayHit();

            if (shieldRoutine != null)
            {
                StopCoroutine(shieldRoutine);
                shieldRoutine = null;
            }
            return;
        }

        gameEnded = true;
        playerAudio?.PlayGameOver();

        if (GameManager.Instance != null)
        {
            GameManager.Instance.GameOver();
        }
    }

    private void HandleInvalidLaneAttempt()
    {
        if (gameEnded)
            return;

        if (Time.time - lastInvalidAttemptTime > invalidAttemptWindow)
        {
            invalidAttemptCount = 0;
        }

        invalidAttemptCount++;
        lastInvalidAttemptTime = Time.time;

        OnInvalidLaneAttempt?.Invoke();
        Debug.Log("Попытка выйти за границу: " + invalidAttemptCount);

        if (invalidAttemptCount >= 2)
        {
            gameEnded = true;
            playerAudio?.PlayGameOver();

            if (GameManager.Instance != null)
            {
                GameManager.Instance.GameOver();
            }
        }
    }
}