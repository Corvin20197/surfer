using UnityEngine;

public class Coin : MonoBehaviour
{
    public float rotationSpeed = 100f;
    public float magnetSpeed = 22f;
    public float magnetRadius = 10f;

    private static Transform playerTransform;
    private bool isMagnetized = false;
    private bool collected = false;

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
        if (collected) return;

        transform.Rotate(Vector3.up * rotationSpeed * Time.deltaTime, Space.World);

        if (playerTransform == null) return;

        if (PlayerController.IsMagnetActive && !isMagnetized)
        {
            float distance = Vector3.Distance(transform.position, playerTransform.position);
            if (distance <= magnetRadius)
            {
                isMagnetized = true;
            }
        }

        if (isMagnetized)
        {
            transform.position = Vector3.MoveTowards(
                transform.position,
                playerTransform.position + Vector3.up * 0.5f,
                magnetSpeed * Time.deltaTime
            );
            return;
        }

        if (transform.position.z < playerTransform.position.z - 20f)
        {
            Destroy(gameObject);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (collected) return;

        if (other.CompareTag("Player") || other.GetComponentInParent<PlayerController>() != null)
        {
            collected = true;

            PlayerAudio playerAudio =
                other.GetComponent<PlayerAudio>() ??
                other.GetComponentInParent<PlayerAudio>() ??
                (playerTransform != null ? playerTransform.GetComponent<PlayerAudio>() : null);

            if (playerAudio != null)
            {
                playerAudio.PlayCoin();
            }

            if (ScoreManager.Instance != null)
            {
                ScoreManager.Instance.AddCoin();
            }

            Destroy(gameObject);
        }
    }
}