using System.Collections.Generic;
using UnityEngine;

public class LevelGen : MonoBehaviour
{
    [Header("Prefabs")]
    public GameObject roadPrefab;
    public GameObject normalObstaclePrefab; // Обычный куб (уворот)
    public GameObject highObstaclePrefab;   // Забор (прыжок)
    public GameObject slideObstaclePrefab;  // Препятствие для подката
    public GameObject magnetPrefab;         // Опционально: префаб магнита
    public GameObject shieldPrefab;         // Опционально: префаб щита

    [Header("Generation Settings")]
    private float zSpawn = 0f;
    private int chunkIndex = 0;
    public int chunksBetweenIntersections = 3;
    private float chunkLength = 30f;
    public int numberOfChunks = 5;
    public Transform playerTransform;
    public GameObject intersectionPrefab;

    [Header("PowerUp Settings")]
    [Range(0f, 1f)] public float powerUpSpawnChance = 0.25f;
    public float powerUpHeight = 1.1f;

    [Header("Obstacle Size Settings")]
    public Vector3 normalObstacleSize = new Vector3(1.5f, 1.2f, 1.5f);
    public Vector3 highObstacleSize = new Vector3(2.5f, 0.8f, 0.5f);
    public Vector3 slideObstacleSize = new Vector3(2.5f, 0.5f, 0.5f);

    private List<GameObject> activeChunks = new List<GameObject>();
    private float[] lanes = { -2.5f, 0f, 2.5f };

    void Start()
    {
        for (int i = 0; i < numberOfChunks; i++)
        {
            SpawnRoad();
        }
    }

    void Update()
    {
        if (playerTransform.position.z - 35f > zSpawn - (numberOfChunks * chunkLength))
        {
            SpawnRoad();
            DeleteRoad();
        }
    }

    
    private void SpawnRoad()
    {
        Vector3 spawnPosition = new Vector3(0, 0, zSpawn);

        // Каждый четвёртый чанк заменяем перекрёстком
        bool isIntersection =
            chunkIndex % (chunksBetweenIntersections + 1) == 0;

        GameObject selectedPrefab = roadPrefab;

        if (isIntersection && intersectionPrefab != null)
        {
            selectedPrefab = intersectionPrefab;
        }

        GameObject road = Instantiate(
            selectedPrefab,
            spawnPosition,
            transform.rotation
            );

        activeChunks.Add(road);

        // На перекрёстке не создаём препятствия и бонусы
        if (!isIntersection && zSpawn > 10f)
        {
            float[] zOffsets = { 10f, 22f };

            foreach (float zOffset in zOffsets)
            {
                if (Random.value < 0.55f)
                {
                    SpawnPattern(zOffset);
                }
                else
                {
                    SpawnCoinLine(zOffset);
                }
            }

            if (zSpawn > 30f && Random.value < powerUpSpawnChance)
            {
                SpawnPowerUp(16f);
            }
        }

        zSpawn += chunkLength;
        chunkIndex++;
    }


    private void SpawnPowerUp(float zOffset)
    {
        float laneX = lanes[Random.Range(0, lanes.Length)];
        float worldZ = (zSpawn - chunkLength) + zOffset;
        Vector3 spawnPos = new Vector3(laneX, powerUpHeight, worldZ);

        bool spawnMagnet = Random.value < 0.5f;
        GameObject chosenPrefab = spawnMagnet ? magnetPrefab : shieldPrefab;
        GameObject powerUpObj;

        if (chosenPrefab != null)
        {
            powerUpObj = Instantiate(chosenPrefab, spawnPos, Quaternion.identity);
        }
        else
        {
            PrimitiveType shape = spawnMagnet ? PrimitiveType.Cube : PrimitiveType.Sphere;
            powerUpObj = GameObject.CreatePrimitive(shape);
            powerUpObj.transform.position = spawnPos;
            powerUpObj.transform.localScale = Vector3.one * 0.85f;

            Collider col = powerUpObj.GetComponent<Collider>();
            if (col != null) col.isTrigger = true;

            Renderer rend = powerUpObj.GetComponent<Renderer>();
            if (rend != null)
            {
                rend.material.color = spawnMagnet ? Color.magenta : Color.cyan;
            }
        }

        PowerUp powerUpComp = powerUpObj.GetComponent<PowerUp>();
        if (powerUpComp == null)
        {
            powerUpComp = powerUpObj.AddComponent<PowerUp>();
        }
        powerUpComp.type = spawnMagnet ? PowerUp.PowerUpType.Magnet : PowerUp.PowerUpType.Shield;

        GameObject currentRoad = activeChunks[activeChunks.Count - 1];
        powerUpObj.transform.SetParent(currentRoad.transform);
    }

    private void SpawnPattern(float zOffset)
    {
        int patternType = Random.Range(0, 13);

        switch (patternType)
        {
            case 0:
                SpawnObstacle(normalObstaclePrefab, normalObstacleSize, lanes[0], zOffset, 0f);
                SpawnObstacle(normalObstaclePrefab, normalObstacleSize, lanes[2], zOffset, 0f);
                SpawnObstacle(highObstaclePrefab, highObstacleSize, lanes[1], zOffset, 0f);
                break;
            case 1:
                SpawnObstacle(normalObstaclePrefab, normalObstacleSize, lanes[0], zOffset, 0f);
                SpawnObstacle(normalObstaclePrefab, normalObstacleSize, lanes[1], zOffset, 0f);
                SpawnObstacle(highObstaclePrefab, highObstacleSize, lanes[2], zOffset, 0f);
                break;
            case 2:
                SpawnObstacle(normalObstaclePrefab, normalObstacleSize, lanes[1], zOffset, 0f);
                SpawnObstacle(normalObstaclePrefab, normalObstacleSize, lanes[2], zOffset, 0f);
                SpawnObstacle(highObstaclePrefab, highObstacleSize, lanes[0], zOffset, 0f);
                break;
            case 3:
                SpawnObstacle(normalObstaclePrefab, normalObstacleSize, lanes[1], zOffset, 0f);
                SpawnObstacle(highObstaclePrefab, highObstacleSize, lanes[0], zOffset, 0f);
                SpawnObstacle(highObstaclePrefab, highObstacleSize, lanes[2], zOffset, 0f);
                break;
            case 4:
                SpawnObstacle(normalObstaclePrefab, normalObstacleSize, lanes[0], zOffset, 0f);
                SpawnObstacle(normalObstaclePrefab, normalObstacleSize, lanes[2], zOffset, 0f);
                SpawnObstacle(slideObstaclePrefab, slideObstacleSize, lanes[1], zOffset, 1.8f);
                break;
            case 5:
                SpawnObstacle(normalObstaclePrefab, normalObstacleSize, lanes[1], zOffset, 0f);
                SpawnObstacle(highObstaclePrefab, highObstacleSize, lanes[0], zOffset, 0f);
                SpawnObstacle(slideObstaclePrefab, slideObstacleSize, lanes[2], zOffset, 1.8f);
                break;
            case 6:
                SpawnObstacle(normalObstaclePrefab, normalObstacleSize, lanes[1], zOffset, 0f);
                SpawnObstacle(slideObstaclePrefab, slideObstacleSize, lanes[0], zOffset, 1.8f);
                SpawnObstacle(highObstaclePrefab, highObstacleSize, lanes[2], zOffset, 0f);
                break;
            case 7:
                int freeLane = Random.Range(0, lanes.Length);
                for (int i = 0; i < lanes.Length; i++)
                {
                    if (i != freeLane)
                    {
                        SpawnObstacle(normalObstaclePrefab, normalObstacleSize, lanes[i], zOffset, 0f);
                    }
                }
                break;
            case 8:
                SpawnObstacle(highObstaclePrefab, highObstacleSize, lanes[0], zOffset, 0f);
                SpawnObstacle(slideObstaclePrefab, slideObstacleSize, lanes[1], zOffset, 1.8f);
                break;
            case 9:
                SpawnObstacle(slideObstaclePrefab, slideObstacleSize, lanes[1], zOffset, 1.8f);
                SpawnObstacle(highObstaclePrefab, highObstacleSize, lanes[2], zOffset, 0f);
                break;
            case 10:
                SpawnObstacle(highObstaclePrefab, highObstacleSize, lanes[0], zOffset, 0f);
                SpawnObstacle(slideObstaclePrefab, slideObstacleSize, lanes[1], zOffset, 1.8f);
                SpawnObstacle(highObstaclePrefab, highObstacleSize, lanes[2], zOffset, 0f);
                break;
            case 11:
                SpawnObstacle(slideObstaclePrefab, slideObstacleSize, lanes[0], zOffset, 1.8f);
                SpawnObstacle(highObstaclePrefab, highObstacleSize, lanes[1], zOffset, 0f);
                SpawnObstacle(slideObstaclePrefab, slideObstacleSize, lanes[2], zOffset, 1.8f);
                break;
            case 12:
            default:
                int single = Random.Range(0, lanes.Length);
                if (Random.value < 0.5f)
                {
                    SpawnObstacle(highObstaclePrefab, highObstacleSize, lanes[single], zOffset, 0f);
                }
                else
                {
                    SpawnObstacle(slideObstaclePrefab, slideObstacleSize, lanes[single], zOffset, 1.8f);
                }
                break;
        }
    }

    private void SpawnObstacle(GameObject prefab, Vector3 size, float laneX, float zOffset, float customY)
    {
        if (prefab == null) return;

        float worldZ = (zSpawn - chunkLength) + zOffset;
        float posY = (customY > 0f) ? customY : (size.y / 2f);
        Vector3 obstaclePos = new Vector3(laneX, posY, worldZ);

        GameObject obstacle = Instantiate(prefab, obstaclePos, Quaternion.identity);
        obstacle.transform.localScale = size;

        GameObject currentRoad = activeChunks[activeChunks.Count - 1];
        obstacle.transform.SetParent(currentRoad.transform);
    }

    private void SpawnCoinLine(float zOffset)
    {
        int randomLaneIndex = Random.Range(0, lanes.Length);
        float laneX = lanes[randomLaneIndex];

        int coinCount = 6;
        float coinSpacing = 1.8f;

        for (int i = 0; i < coinCount; i++)
        {
            float worldZ = (zSpawn - chunkLength) + zOffset + (i * coinSpacing);
            Vector3 coinPos = new Vector3(laneX, 0.75f, worldZ);

            GameObject coin = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            coin.transform.position = coinPos;
            coin.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            coin.transform.localScale = new Vector3(0.8f, 0.1f, 0.8f);

            Collider col = coin.GetComponent<Collider>();
            if (col != null) col.isTrigger = true;

            if (coin.GetComponent<Coin>() == null)
            {
                coin.AddComponent<Coin>();
            }

            Renderer rend = coin.GetComponent<Renderer>();
            if (rend != null)
            {
                rend.material.color = Color.yellow;
            }
        }
    }

    private void DeleteRoad()
    {
        Destroy(activeChunks[0]);
        activeChunks.RemoveAt(0);
    }
}