
using UnityEngine;

public class PoliceBullet : MonoBehaviour
{
    [Header("Bullet Settings")]
    public float speed = 35f;
    public float lifetime = 6f;
    public float hitRadius = 0.35f;

    private float targetX;
    private float targetY;
    private bool initialized;

    public void Initialize(float laneX, float heightY)
    {
        targetX = laneX;
        targetY = heightY;
        initialized = true;

        transform.position = new Vector3(
            targetX,
            targetY,
            transform.position.z
        );

        Debug.Log("Bullet launched: X=" + targetX + " Y=" + targetY);
    }

    void Update()
    {
        if (!initialized)
            return;

        float distance = speed * Time.deltaTime;

        // Проверяем попадание на пути пули
        RaycastHit[] hits = Physics.SphereCastAll(
            transform.position,
            hitRadius,
            Vector3.forward,
            distance,
            Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore
        );

        foreach (RaycastHit hit in hits)
        {
            PlayerController player =
                hit.collider.GetComponentInParent<PlayerController>();

            if (player != null)
            {
                Debug.Log("BULLET HIT PLAYER!");

                if (GameManager.Instance != null)
                {
                    GameManager.Instance.GameOver();
                }

                Destroy(gameObject);
                return;
            }
        }

        // Строго по одной полосе и на одной высоте
        transform.position = new Vector3(
            targetX,
            targetY,
            transform.position.z + distance
        );

        lifetime -= Time.deltaTime;

        if (lifetime <= 0f)
        {
            Destroy(gameObject);
        }
    }
}
