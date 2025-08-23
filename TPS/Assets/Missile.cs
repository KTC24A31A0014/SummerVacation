using UnityEngine;

public class Missile : MonoBehaviour
{
    [Header("Missile Settings")]
    public float speed = 20f;                 // 前進速度
    public float turnSpeedDeg = 90f;          // 1秒あたりの最大旋回角（度）- 必中のため高めに設定
    public float hitRadius = 1.5f;            // ヒット判定距離
    public float lifetime = 15f;              // 安全用の寿命

    [Header("Homing Settings")]
    public float homingStartDelay = 0.3f;     // 追尾開始遅延
    public float closeRangeDistance = 8f;     // 近距離判定
    public float closeRangeTurnSpeed = 180f;  // 近距離での旋回速度
    public float missTimeout = 2f;            // ターゲット周辺を回る制限時間
    public float searchRange = 30f;           // 新ターゲット探索範囲

    private Enemy target;
    private Vector3 moveDirection;            // 現在の移動方向
    private float lifeTimer;
    private float homingTimer;
    private float missTimer;                  // ミス判定タイマー
    private bool hasReachedCloseRange = false; // 近距離に到達したかのフラグ

    public void Initialize(Enemy targetEnemy, Vector3 initialDir)
    {
        target = targetEnemy;
        moveDirection = initialDir.normalized;

        lifeTimer = lifetime;
        homingTimer = homingStartDelay;
        missTimer = 0f;
        hasReachedCloseRange = false;

        // 必中性のため十分な寿命を設定
        if (target != null)
        {
            float distToTarget = Vector3.Distance(transform.position, target.transform.position);
            float minLifetime = (distToTarget / speed) * 3f; // 理論到達時間の3倍
            lifetime = Mathf.Max(lifetime, minLifetime);
            lifeTimer = lifetime;
        }
    }

    void Update()
    {
        if (target == null || !target.gameObject.activeInHierarchy)
        {
            // ターゲットがない場合、新しいターゲットを探索
            SearchForNewTarget();
            if (target == null)
            {
                // 新しいターゲットが見つからない場合は直進
                Vector3 straightMovement = moveDirection * speed * Time.deltaTime;
                transform.position += straightMovement;
                UpdateVisualRotation();

                lifeTimer -= Time.deltaTime;
                if (lifeTimer <= 0f)
                {
                    Destroy(gameObject);
                }
                return;
            }
        }

        lifeTimer -= Time.deltaTime;
        if (lifeTimer <= 0f)
        {
            Destroy(gameObject);
            return;
        }

        homingTimer -= Time.deltaTime;

        // 目標への方向と距離
        Vector3 toTarget = target.transform.position - transform.position;
        float distToTarget = toTarget.magnitude;
        Vector3 targetDir = toTarget.normalized;

        // 近距離到達判定
        if (distToTarget < closeRangeDistance)
        {
            if (!hasReachedCloseRange)
            {
                hasReachedCloseRange = true;
                missTimer = 0f;
            }
            else
            {
                missTimer += Time.deltaTime;
                // 近距離で一定時間経過した場合、ミスと判定して新ターゲット探索
                if (missTimer > missTimeout)
                {
                    SearchForNewTarget();
                    if (target == null)
                    {
                        // 新ターゲットなし、直進モードに移行
                        Vector3 escapeMovement = moveDirection * speed * Time.deltaTime;
                        transform.position += escapeMovement;
                        UpdateVisualRotation();
                        return;
                    }
                    // 新ターゲット発見、リセット
                    hasReachedCloseRange = false;
                    missTimer = 0f;
                }
            }
        }

        // 追尾開始後の処理
        if (homingTimer <= 0f)
        {
            // 距離に応じた旋回速度の決定
            float currentTurnSpeed;
            if (distToTarget < closeRangeDistance)
            {
                // 近距離では高速旋回で確実にヒット
                currentTurnSpeed = closeRangeTurnSpeed;
            }
            else
            {
                // 遠距離では通常の旋回速度
                currentTurnSpeed = turnSpeedDeg;
            }

            // 現在の移動方向から目標方向への角度差
            float angleToTarget = Vector3.Angle(moveDirection, targetDir);
            float maxTurnAngle = currentTurnSpeed * Time.deltaTime;

            // 目標方向に向かって段階的に方向転換
            if (angleToTarget > maxTurnAngle)
            {
                // 制限された角度で回転
                Vector3 rotationAxis = Vector3.Cross(moveDirection, targetDir);
                if (rotationAxis.sqrMagnitude > 0.000001f)
                {
                    rotationAxis.Normalize();
                    moveDirection = RotateVector(moveDirection, rotationAxis, maxTurnAngle * Mathf.Deg2Rad);
                }
            }
            else
            {
                // 角度差が小さい場合は直接目標方向に向ける
                moveDirection = targetDir;
            }
        }

        // 移動
        Vector3 finalMovement = moveDirection * speed * Time.deltaTime;
        transform.position += finalMovement;

        // 見た目の回転更新
        UpdateVisualRotation();

        // ヒット判定（近距離では範囲を広げる）
        float currentHitRadius = hasReachedCloseRange ? hitRadius * 1.5f : hitRadius;
        if (distToTarget <= currentHitRadius)
        {
            target.TakeDamage();
            Destroy(gameObject);
        }
    }

    private Vector3 RotateVector(Vector3 vector, Vector3 axis, float angleRadians)
    {
        // ロドリゲスの回転公式
        float cosAngle = Mathf.Cos(angleRadians);
        float sinAngle = Mathf.Sin(angleRadians);

        return vector * cosAngle +
               Vector3.Cross(axis, vector) * sinAngle +
               axis * Vector3.Dot(axis, vector) * (1f - cosAngle);
    }

    private void UpdateVisualRotation()
    {
        // 移動方向に向けて見た目を滑らかに回転
        Vector3 currentForward = transform.forward;

        if (moveDirection.sqrMagnitude > 0.001f)
        {
            float angle = Vector3.Angle(currentForward, moveDirection);
            if (angle > 0.1f)
            {
                Vector3 rotationAxis = Vector3.Cross(currentForward, moveDirection);
                if (rotationAxis.sqrMagnitude > 0.001f)
                {
                    rotationAxis.Normalize();
                    float visualRotationSpeed = 540f; // 見た目の回転速度（度/秒）
                    float rotationAngle = Mathf.Min(angle, visualRotationSpeed * Time.deltaTime);
                    transform.rotation = Quaternion.AngleAxis(rotationAngle, rotationAxis) * transform.rotation;
                }
            }
        }
    }

    private void SearchForNewTarget()
    {
        // GameManagerから全ての敵を取得して新しいターゲットを探す
        GameManager gameManager = FindObjectOfType<GameManager>();
        if (gameManager == null) return;

        Enemy[] allEnemies = gameManager.GetAllEnemies();
        if (allEnemies == null) return;

        Enemy bestTarget = null;
        float bestScore = float.MinValue;

        foreach (Enemy enemy in allEnemies)
        {
            if (enemy == null || !enemy.gameObject.activeInHierarchy) continue;
            if (enemy == target) continue; // 現在のターゲットは除外

            Vector3 toEnemy = enemy.transform.position - transform.position;
            float distance = toEnemy.magnitude;

            // 範囲内チェック
            if (distance > searchRange) continue;

            // 前方向への優先度を計算（前方にある敵を優先）
            float forwardDot = Vector3.Dot(moveDirection, toEnemy.normalized);

            // スコア計算（前方向 + 近距離ボーナス）
            float score = forwardDot * 2f - (distance / searchRange);

            if (score > bestScore)
            {
                bestScore = score;
                bestTarget = enemy;
            }
        }

        if (bestTarget != null)
        {
            target = bestTarget;
            Debug.Log($"Missile switched to new target at distance {Vector3.Distance(transform.position, target.transform.position):F1}");
        }
        else
        {
            target = null;
            Debug.Log("Missile: No new target found, going straight");
        }
    }
}