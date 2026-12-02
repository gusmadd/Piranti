using System.Collections.Generic;
using UnityEngine;

public class ObstacleSpawner : MonoBehaviour
{
    [Header("Prefab Rintangan")]
    [SerializeField] private GameObject[] obstaclePrefabs;

    [Header("Posisi Spawn")]
    [SerializeField] private float spawnX = 12f;
    [SerializeField] private float despawnX = -14f;
    [SerializeField] private float spawnY = -1.2f;
    [SerializeField] private float obstacleBottomOffset = 1.45f;
    [SerializeField] private float randomYRange = 0f;

    [Header("Difficulty")]
    [SerializeField] private float baseSpawnInterval = 2.5f;
    [SerializeField] private float minSpawnInterval = 0.65f;
    [SerializeField] private float intervalDecreasePerSecond = 0.03f;
    [SerializeField] private float baseObstacleSpeed = 3f;
    [SerializeField] private float maxObstacleSpeed = 9f;
    [SerializeField] private float speedIncreasePerSecond = 0.12f;
    [SerializeField] private float secondsPerLevel = 12f;
    [SerializeField] private ParallaxGround parallaxGround;

    private readonly List<Transform> activeObstacles = new List<Transform>();
    private float elapsedTime;
    private float spawnTimer;
    private bool isRunning = true;

    public int CurrentLevel => Mathf.FloorToInt(elapsedTime / Mathf.Max(1f, secondsPerLevel)) + 1;
    public float ElapsedTime => elapsedTime;

    private void Start()
    {
        spawnTimer = baseSpawnInterval;
    }

    private void Update()
    {
        if (!isRunning || obstaclePrefabs == null || obstaclePrefabs.Length == 0)
        {
            return;
        }

        elapsedTime += Time.deltaTime;

        float interval = Mathf.Max(
            minSpawnInterval,
            baseSpawnInterval - elapsedTime * intervalDecreasePerSecond
        );
        float speed = Mathf.Min(
            maxObstacleSpeed,
            baseObstacleSpeed + elapsedTime * speedIncreasePerSecond
        );

        if (parallaxGround != null)
        {
            parallaxGround.SetSpeed(speed);
        }

        spawnTimer -= Time.deltaTime;
        if (spawnTimer <= 0f)
        {
            SpawnObstacle();
            spawnTimer = interval;
        }

        for (int i = activeObstacles.Count - 1; i >= 0; i--)
        {
            Transform obstacle = activeObstacles[i];

            if (obstacle == null)
            {
                activeObstacles.RemoveAt(i);
                continue;
            }

            obstacle.position += Vector3.left * speed * Time.deltaTime;

            if (obstacle.position.x < despawnX)
            {
                Destroy(obstacle.gameObject);
                activeObstacles.RemoveAt(i);
            }
        }
    }

    private void SpawnObstacle()
    {
        GameObject prefab = obstaclePrefabs[Random.Range(0, obstaclePrefabs.Length)];

        float groundTop = parallaxGround != null ? parallaxGround.GetSurfaceY() : spawnY;
        float y = groundTop + obstacleBottomOffset + Random.Range(-randomYRange, randomYRange);
        Vector3 position = new Vector3(spawnX, y, 0f);

        GameObject instance = Instantiate(prefab, position, Quaternion.identity);
        instance.tag = "Obstacle";

        foreach (Transform child in instance.transform)
        {
            child.gameObject.tag = "Obstacle";
        }

        activeObstacles.Add(instance.transform);
    }

    // Bisa dipanggil nanti dari script Serial Port untuk menghentikan/memulai spawn.
    public void SetRunning(bool running)
    {
        isRunning = running;
    }
}
