using UnityEngine;
using System.Collections.Generic;

public class PlayerController : MonoBehaviour
{
    [Header("Movement Settings")]
    public float moveSpeed = 5f;
    public float rotationSpeed = 100f;

    [Header("Lock-on Settings")]
    public float lockOnRange = 50f;
    public float lockOnAngle = 45f; // 前方の角度範囲
    public int maxLockOnTargets = 8;

    [Header("Missile Settings")]
    public GameObject missilePrefab;
    public Transform[] missileSpawnPoints; // 8個のスポーン地点

    private bool isLockingOn = false;
    private Enemy[] lockedTargets;
    private int lockedTargetCount = 0;

    private GameManager gameManager;

    void Start()
    {
        gameManager = FindObjectOfType<GameManager>();
        lockedTargets = new Enemy[maxLockOnTargets];

        // ミサイル発射地点を自動生成（円形配置）
        if (missileSpawnPoints == null || missileSpawnPoints.Length == 0)
        {
            CreateMissileSpawnPoints();
        }
    }

    void CreateMissileSpawnPoints()
    {
        missileSpawnPoints = new Transform[8];
        for (int i = 0; i < 8; i++)
        {
            GameObject spawnPoint = new GameObject($"MissileSpawn_{i}");
            spawnPoint.transform.SetParent(transform);

            // Z軸上に一列に並べる（前方3ユニット地点）
            float xOffset = ((float)i - 3.5f) * 0.5f; // 8発を横一列に配置
            Vector3 localPos = new Vector3(xOffset, 1f, 3f); // Y=1, Z=3で統一
            spawnPoint.transform.localPosition = localPos;

            missileSpawnPoints[i] = spawnPoint.transform;
        }
    }

    void Update()
    {
        HandleMovement();
        HandleRotation();
        HandleLockOn();
    }

    void HandleMovement()
    {
        float vertical = 0f;
        if (Input.GetKey(KeyCode.W)) vertical = 1f;
        if (Input.GetKey(KeyCode.S)) vertical = -1f;

        Vector3 movement = transform.forward * vertical * moveSpeed * Time.deltaTime;
        transform.position += movement;
    }

    void HandleRotation()
    {
        float horizontal = 0f;
        float verticalRot = 0f;

        if (Input.GetKey(KeyCode.LeftArrow)) horizontal = -1f;
        if (Input.GetKey(KeyCode.RightArrow)) horizontal = 1f;
        if (Input.GetKey(KeyCode.UpArrow)) verticalRot = -1f;
        if (Input.GetKey(KeyCode.DownArrow)) verticalRot = 1f;

        // 水平回転（Y軸）
        transform.Rotate(0, horizontal * rotationSpeed * Time.deltaTime, 0);

        // 垂直回転（X軸）
        transform.Rotate(verticalRot * rotationSpeed * Time.deltaTime, 0, 0);
    }

    void HandleLockOn()
    {
        if (Input.GetKey(KeyCode.Z))
        {
            if (!isLockingOn)
            {
                isLockingOn = true;
            }
            UpdateLockOnTargets();
        }
        else if (isLockingOn)
        {
            // Zキーを離したときにミサイル発射
            FireMissiles();
            ClearLockOnTargets();
            isLockingOn = false;
        }
    }

    void UpdateLockOnTargets()
    {
        // 既存のロックオン状態をクリア
        ClearLockOnTargets();

        Enemy[] allEnemies = gameManager.GetAllEnemies();
        if (allEnemies == null) return;

        List<Enemy> validTargets = new List<Enemy>();

        foreach (Enemy enemy in allEnemies)
        {
            if (enemy == null || !enemy.gameObject.activeInHierarchy) continue;

            Vector3 directionToEnemy = enemy.transform.position - transform.position;
            float distance = directionToEnemy.magnitude;

            // 範囲チェック
            if (distance > lockOnRange) continue;

            // 角度チェック
            float angle = Vector3.Angle(transform.forward, directionToEnemy);
            if (angle > lockOnAngle) continue;

            validTargets.Add(enemy);
        }

        // 距離でソート（近い順）
        validTargets.Sort((a, b) =>
        {
            float distA = Vector3.Distance(transform.position, a.transform.position);
            float distB = Vector3.Distance(transform.position, b.transform.position);
            return distA.CompareTo(distB);
        });

        // 最大8体まで選択
        lockedTargetCount = Mathf.Min(validTargets.Count, maxLockOnTargets);
        for (int i = 0; i < lockedTargetCount; i++)
        {
            lockedTargets[i] = validTargets[i];
            lockedTargets[i].SetLockedOn(true);
        }
    }

    void ClearLockOnTargets()
    {
        for (int i = 0; i < lockedTargetCount; i++)
        {
            if (lockedTargets[i] != null)
            {
                lockedTargets[i].SetLockedOn(false);
                lockedTargets[i] = null;
            }
        }
        lockedTargetCount = 0;
    }

    void FireMissiles()
    {
        if (lockedTargetCount == 0) return;

        int count = 8;
        float spawnRadius = 1.2f;         // 発射位置のリング半径（重ならないよう大きめ）
        float directionSpread = 15f;      // 発射方向の拡散角度（度）

        for (int i = 0; i < count; i++)
        {
            Enemy target = lockedTargets[i % lockedTargetCount];

            // プレイヤーのZ軸（forward）を回転軸に 360°を均等割り（横並びリング）
            float angle = (360f / count) * i;
            Quaternion ringRot = Quaternion.AngleAxis(angle, transform.forward);

            // リング方向（基準は up をZ軸回りに回す）
            Vector3 ringDirection = (ringRot * transform.up).normalized;

            // 発射位置：プレイヤー位置＋前方オフセット＋リング配置
            Vector3 spawnPos = transform.position
                             + transform.forward * 1.5f      // 前方に離す
                             + ringDirection * spawnRadius;   // リング状に配置

            // 初期発射方向：前方ベース＋リング方向に少し拡散
            Vector3 spreadDirection = ringDirection * Mathf.Sin(directionSpread * Mathf.Deg2Rad);
            Vector3 forwardDirection = transform.forward * Mathf.Cos(directionSpread * Mathf.Deg2Rad);
            Vector3 initialDir = (forwardDirection + spreadDirection).normalized;

            GameObject go = Instantiate(missilePrefab, spawnPos, Quaternion.identity);
            Missile m = go.GetComponent<Missile>();
            m.Initialize(target, initialDir);
        }

        Debug.Log($"Fired {count} missiles (horizontal ring around Z-axis) to {lockedTargetCount} target(s).");
    }



}
