
using System.Collections.Generic;
using UnityEngine;

public class CityGenerator : MonoBehaviour
{
    [Header("References")]
    public Transform player;
    public Transform leftBuildings;
    public Transform rightBuildings;

    [Header("Building Prefabs")]
    public GameObject[] buildingPrefabs;

    [Header("Building Placement")]
    public float sideOffset = 10f;
    public float buildingY = 0f;
    public float minSpacing = 8f;
    public float maxSpacing = 14f;
    [Range(0f, 1f)]
    public float spawnChance = 0.9f;

    [Header("Generation")]
    public float spawnAhead = 120f;
    public float firstSpawnDistance = 15f;

    [Header("Intersections")]
    public float intersectionInterval = 75f;
    public float intersectionLength = 25f;

    [Header("Optimization")]
    public float cleanupBehind = 40f;

    private float nextSpawnZ;
    private float nextIntersectionZ;

    private readonly List<GameObject> spawnedBuildings =
        new List<GameObject>();

    private void Start()
    {
        if (player == null)
        {
            Debug.LogError("CityGenerator: Player is not assigned!");
            enabled = false;
            return;
        }

        nextSpawnZ = player.position.z + firstSpawnDistance;
        nextIntersectionZ = player.position.z + intersectionInterval;
    }

    private void Update()
    {
        GenerateBuildings();
        RemoveOldBuildings();
    }

    private void GenerateBuildings()
    {
        float targetZ = player.position.z + spawnAhead;

        while (nextSpawnZ < targetZ)
        {
            if (!IsIntersection(nextSpawnZ))
            {
                SpawnBuilding(-1, leftBuildings, nextSpawnZ);
                SpawnBuilding(1, rightBuildings, nextSpawnZ);
            }

            nextSpawnZ += Random.Range(minSpacing, maxSpacing);
        }
    }

    private bool IsIntersection(float z)
    {
        while (z > nextIntersectionZ + intersectionLength)
        {
            nextIntersectionZ += intersectionInterval;
        }

        return z >= nextIntersectionZ &&
               z <= nextIntersectionZ + intersectionLength;
    }

    private void SpawnBuilding(
        int side,
        Transform parent,
        float z)
    {
        if (buildingPrefabs == null ||
            buildingPrefabs.Length == 0 ||
            parent == null)
            return;

        if (Random.value > spawnChance)
            return;

        GameObject prefab = buildingPrefabs[
            Random.Range(0, buildingPrefabs.Length)
        ];

        if (prefab == null)
            return;

        Vector3 position = new Vector3(
            side * sideOffset,
            buildingY,
            z
        );

        GameObject building = Instantiate(
            prefab,
            position,
            prefab.transform.rotation,
            parent
        );

        spawnedBuildings.Add(building);
    }

    private void RemoveOldBuildings()
    {
        float limitZ = player.position.z - cleanupBehind;

        for (int i = spawnedBuildings.Count - 1; i >= 0; i--)
        {
            GameObject building = spawnedBuildings[i];

            if (building == null)
            {
                spawnedBuildings.RemoveAt(i);
                continue;
            }

            if (building.transform.position.z < limitZ)
            {
                Destroy(building);
                spawnedBuildings.RemoveAt(i);
            }
        }
    }
}
