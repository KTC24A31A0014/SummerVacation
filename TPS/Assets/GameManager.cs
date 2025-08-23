using UnityEngine;

public class GameManager : MonoBehaviour
{
    [Header("Prefabs")]
    public GameObject playerPrefab;
    public GameObject enemyPrefab;

    [Header("Enemy Settings")]
    public int enemyCount = 24;
    public float spawnDistance = 30f;
    public float spawnAngle = 60f; // プレイヤー前方の角度範囲

    private PlayerController player;
    private Enemy[] enemies;

    void Start()
    {
        // プレイヤー生成
        if (playerPrefab != null)
        {
            GameObject playerObj = Instantiate(playerPrefab, Vector3.zero, Quaternion.identity);
            player = playerObj.GetComponent<PlayerController>();
        }

        // 敵生成
        SpawnEnemies();
    }

    void SpawnEnemies()
    {
        enemies = new Enemy[enemyCount];

        for (int i = 0; i < enemyCount; i++)
        {
            // プレイヤー前方の扇形範囲内でランダムな位置を計算
            float randomAngle = Random.Range(-spawnAngle * 0.5f, spawnAngle * 0.5f);
            float randomDistance = Random.Range(10f, spawnDistance);

            Vector3 direction = Quaternion.Euler(0, randomAngle, 0) * Vector3.forward;
            Vector3 spawnPosition = direction * randomDistance;
            spawnPosition.y = Random.Range(2f, 8f); // 高さもランダム

            GameObject enemyObj = Instantiate(enemyPrefab, spawnPosition, Quaternion.identity);
            enemies[i] = enemyObj.GetComponent<Enemy>();
            enemies[i].Initialize(i);
        }
    }

    public Enemy[] GetAllEnemies()
    {
        return enemies;
    }
}