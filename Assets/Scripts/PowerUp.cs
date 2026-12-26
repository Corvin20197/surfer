using UnityEngine;

public class PowerUp : MonoBehaviour
{
    public enum PowerUpType { Magnet, Shield }
    public PowerUpType type;

    public float duration = 7f;
    public float rotationSpeed = 120f;

    private static Transform playerTransform;

    void Start()
    {
        if (playerTransform == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                playerTransform = player.transform;
            }
        }
    }

    void Update()
    {
        transform.Rotate(Vector3.up * rotationSpeed * Time.deltaTime, Space.World);

        if (playerTransform != null && transform.position.z < playerTransform.position.z - 20f)
        {
            Destroy(gameObject);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        PlayerController player = other.GetComponent<PlayerController>();
        if (player == null)
        {
            player = other.GetComponentInParent<PlayerController>();
        }

        if (other.CompareTag("Player") || player != null)
        {
            if (player != null)
            {
                if (type == PowerUpType.Magnet)
                {
                    player.ActivateMagnet(duration);
                }
                else if (type == PowerUpType.Shield)
                {
                    player.ActivateShield(duration);
                }
            }

            Destroy(gameObject);
        }
    }
}