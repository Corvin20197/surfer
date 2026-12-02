
using UnityEngine;

public class PoliceController : MonoBehaviour
{
    public enum PoliceState
    {
        CloseChase,
        Retreating,
        Observing,
        Aiming,
        Shooting,
        Cooldown
    }

    [Header("Bullet Target")]
    public float bulletTargetHeight = 1f;
    public float bulletSpawnHeight = 1f;

    [Header("References")]
    public PlayerController player;
    public Transform police;
    public Transform muzzle;
    public LineRenderer laser;
    public GameObject bulletPrefab;

    [Header("Distance")]
    public float startingDistance = 12f;
    public float farDistance = 25f;
    public float minDistance = 5f;
    public float approachPerAttempt = 3f;
    public float retreatSpeed = 3f;

    [Header("State Timing")]
    public float safeTimeBeforeRetreat = 4f;
    public float observationDuration = 10f;
    public float aimingDuration = 1.5f;
    public float cooldownDuration = 3f;

    [Header("Shooting")]
    public int bulletsPerBurst = 7;
    public float bulletInterval = 0.2f;

    [Header("Lane Settings")]
    public float laneDistance = 2.5f;

    private PoliceState currentState;

    private float currentDistance;
    private float stateTimer;
    private float timeSinceInvalidAttempt;

    private float[] laneTimes = new float[3];

    private int targetLane;
    private int shotsFired;
    private float laneCenterX;

    public PoliceState CurrentState => currentState;

    void Start()
    {
        if (police == null)
            police = transform;

        if (player == null)
        {
            Debug.LogError("PoliceController: Player не назначен!");
            enabled = false;
            return;
        }

        laneCenterX = player.transform.position.x -
            (player.CurrentLane - 1) * laneDistance;

        currentDistance = startingDistance;
        timeSinceInvalidAttempt = 0f;

        player.OnInvalidLaneAttempt += HandleInvalidAttempt;

        if (laser != null)
            laser.enabled = false;

        ChangeState(PoliceState.CloseChase);
    }

    void Update()
    {
        if (player == null)
            return;

        stateTimer += Time.deltaTime;
        timeSinceInvalidAttempt += Time.deltaTime;

        UpdatePolicePosition();

        switch (currentState)
        {
            case PoliceState.CloseChase:
                UpdateCloseChase();
                break;

            case PoliceState.Retreating:
                UpdateRetreating();
                break;

            case PoliceState.Observing:
                UpdateObserving();
                break;

            case PoliceState.Aiming:
                UpdateAiming();
                break;

            case PoliceState.Shooting:
                UpdateShooting();
                break;

            case PoliceState.Cooldown:
                UpdateCooldown();
                break;
        }
    }

    // --------------------------------
    // STATE 1: CLOSE CHASE
    // --------------------------------

    private void UpdateCloseChase()
    {
        if (timeSinceInvalidAttempt >= safeTimeBeforeRetreat)
        {
            ChangeState(PoliceState.Retreating);
        }
    }

    // --------------------------------
    // STATE 2: RETREATING
    // --------------------------------

    private void UpdateRetreating()
    {
        currentDistance = Mathf.MoveTowards(
            currentDistance,
            farDistance,
            retreatSpeed * Time.deltaTime
        );

        if (currentDistance >= farDistance)
        {
            ResetLaneStatistics();
            ChangeState(PoliceState.Observing);
        }
    }

    // --------------------------------
    // STATE 3: OBSERVING
    // --------------------------------

    private void UpdateObserving()
    {
        // Запоминаем время на текущей полосе
        laneTimes[player.CurrentLane] += Time.deltaTime;

        if (stateTimer >= observationDuration)
        {
            SelectTargetLane();
            ChangeState(PoliceState.Aiming);
        }
    }

    private void SelectTargetLane()
    {
        targetLane = 0;

        for (int i = 1; i < 3; i++)
        {
            if (laneTimes[i] > laneTimes[targetLane])
            {
                targetLane = i;
            }
        }

        Debug.Log(
            "Полицейский выбрал полосу: " + targetLane +
            " | Статистика: " +
            laneTimes[0].ToString("F1") + " / " +
            laneTimes[1].ToString("F1") + " / " +
            laneTimes[2].ToString("F1")
        );
    }

    // --------------------------------
    // STATE 4: AIMING
    // --------------------------------

    private void UpdateAiming()
    {
        UpdateLaser();

        if (stateTimer >= aimingDuration)
        {
            if (laser != null)
                laser.enabled = false;

            shotsFired = 0;
            ChangeState(PoliceState.Shooting);
        }
    }

    private void UpdateLaser()
    {
        if (laser == null || muzzle == null)
            return;

        laser.enabled = true;
        laser.positionCount = 2;
        laser.useWorldSpace = true;

        float targetX = GetTargetLaneX();

        Vector3 targetPosition = new Vector3(
            targetX,
            player.transform.position.y + 0.1f,
            player.transform.position.z + 2f
        );

        laser.SetPosition(0, muzzle.position);
        laser.SetPosition(1, targetPosition);
    }

    // --------------------------------
    // STATE 5: SHOOTING
    // --------------------------------

    private void UpdateShooting()
    {
        if (stateTimer >= bulletInterval && shotsFired < bulletsPerBurst)
        {
            stateTimer = 0f;

            ShootBullet();
            shotsFired++;

            Debug.Log(
                "Выстрел " + shotsFired +
                " из " + bulletsPerBurst
            );
        }

        if (shotsFired >= bulletsPerBurst)
        {
            ChangeState(PoliceState.Cooldown);
        }
    }

    private void ShootBullet()
    {
        if (bulletPrefab == null || muzzle == null)
        {
            Debug.LogError("Bullet Prefab или Muzzle не назначен!");
            return;
        }

        // Фиксируем полосу на всю очередь
        float targetX = GetTargetLaneX();

        // Берём высоту центра коллайдера игрока
        CharacterController playerCollider =
            player.GetComponent<CharacterController>();

        float targetY = playerCollider != null
            ? playerCollider.bounds.center.y
            : player.transform.position.y + bulletTargetHeight;

        Vector3 spawnPosition = new Vector3(
            muzzle.position.x,
            targetY,
            muzzle.position.z
        );

        GameObject bullet = Instantiate(
            bulletPrefab,
            spawnPosition,
            Quaternion.identity
        );

        PoliceBullet bulletScript =
            bullet.GetComponent<PoliceBullet>();

        if (bulletScript != null)
        {
            bulletScript.Initialize(targetX, targetY);
        }

        Debug.Log("Очередь направлена на полосу " + targetLane);
    }

    // --------------------------------
    // STATE 6: COOLDOWN
    // --------------------------------

    private void UpdateCooldown()
    {
        if (stateTimer >= cooldownDuration)
        {
            ResetLaneStatistics();
            ChangeState(PoliceState.Observing);
        }
    }

    // --------------------------------
    // POLICE MOVEMENT
    // --------------------------------

    private void UpdatePolicePosition()
    {
        Vector3 targetPosition =
            player.transform.position -
            Vector3.forward * currentDistance;

        police.position = Vector3.Lerp(
            police.position,
            targetPosition,
            Time.deltaTime * 5f
        );
    }

    private float GetTargetLaneX()
    {
        return laneCenterX + (targetLane - 1) * laneDistance;
    }

    // --------------------------------
    // INVALID LANE ATTEMPT
    // --------------------------------

    private void HandleInvalidAttempt()
    {
        currentDistance = Mathf.Clamp(
            currentDistance - approachPerAttempt,
            minDistance,
            farDistance
        );

        timeSinceInvalidAttempt = 0f;

        if (laser != null)
            laser.enabled = false;

        ChangeState(PoliceState.CloseChase);

        Debug.Log("Полицейский приближается!");
    }

    // --------------------------------
    // HELPERS
    // --------------------------------

    private void ChangeState(PoliceState newState)
    {
        currentState = newState;
        stateTimer = 0f;

        Debug.Log("Police FSM: " + newState);
    }

    private void ResetLaneStatistics()
    {
        for (int i = 0; i < laneTimes.Length; i++)
        {
            laneTimes[i] = 0f;
        }
    }

    private void OnDestroy()
    {
        if (player != null)
            player.OnInvalidLaneAttempt -= HandleInvalidAttempt;
    }
}
