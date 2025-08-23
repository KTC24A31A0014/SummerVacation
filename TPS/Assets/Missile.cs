using UnityEngine;

public class Missile : MonoBehaviour
{
    [Header("Missile Settings")]
    public float speed = 20f;                 // 前進速度
    public float turnSpeedDeg = 360f;         // 1秒あたりの最大旋回角（度）
    public float hitRadius = 1.5f;            // ヒット判定距離
    public float lifetime = 12f;              // 安全用の寿命

    [Header("Arc Settings")]
    public float arcHeight = 3f;              // 弧の最大高さ
    public float arcFadeDistance = 30f;       // 接近で弧を弱める距離(見た目安定用)

    private Enemy target;
    private Vector3 dir;                      // 現在の進行方向(正規化)
    private float lifeTimer;

    // 放物線補助
    private Vector3 startPos;
    private float initialDistance = 1f;
    private float prevArcY = 0f;

    public void Initialize(Enemy targetEnemy, Vector3 initialDir)
    {
        target = targetEnemy;
        dir = initialDir.normalized;
        startPos = transform.position;
        lifeTimer = lifetime;

        if (target != null)
        {
            initialDistance = Vector3.Distance(startPos, target.transform.position);
            // 距離に応じて最低寿命を延長（必中性の担保）
            float tHit = initialDistance / Mathf.Max(1f, speed);
            lifetime = Mathf.Max(lifetime, tHit * 3f);
            lifeTimer = lifetime;
        }
    }

    void Update()
    {
        if (target == null || !target.gameObject.activeInHierarchy)
        {
            Destroy(gameObject);
            return;
        }

        lifeTimer -= Time.deltaTime;
        if (lifeTimer <= 0f)
        {
            Destroy(gameObject);
            return;
        }

        // 目標方向
        Vector3 toTarget = target.transform.position - transform.position;
        float dist = toTarget.magnitude;
        if (dist < 0.0001f) dist = 0.0001f;
        Vector3 toDir = toTarget / dist;

        // 角度制限付きで進行方向を回す（ロドリゲスの回転）
        dir = RotateTowardsLimited(dir, toDir, turnSpeedDeg * Mathf.Deg2Rad * Time.deltaTime);

        // ベース移動
        Vector3 nextPos = transform.position + dir * speed * Time.deltaTime;

        // 放物線：進捗 0→1 で山→接近で弧を弱めて着弾させる
        float progress = Mathf.Clamp01(1f - (dist / Mathf.Max(1f, initialDistance)));
        float arcNow = Mathf.Sin(progress * Mathf.PI) * arcHeight;

        // 接近時は弧を自然に弱める
        float fade = Mathf.Clamp01(dist / Mathf.Max(1f, arcFadeDistance));
        arcNow *= fade;

        float deltaArc = arcNow - prevArcY;
        nextPos.y += deltaArc;
        prevArcY = arcNow;

        transform.position = nextPos;

        // 見た目の向き（禁止APIを使わず、軸角で回す）
        Vector3 fwd = transform.forward.normalized;
        float ang = Mathf.Acos(Mathf.Clamp(Vector3.Dot(fwd, dir), -1f, 1f));
        if (ang > 1e-3f)
        {
            Vector3 axis = Vector3.Cross(fwd, dir);
            if (axis.sqrMagnitude > 1e-6f)
            {
                axis.Normalize();
                transform.rotation = Quaternion.AngleAxis(ang * Mathf.Rad2Deg, axis) * transform.rotation;
            }
        }

        // ヒット判定（距離のみ）
        if (dist <= hitRadius)
        {
            target.TakeDamage();
            Destroy(gameObject);
        }
    }

    // current を target 方向へ、maxRad まで回す（一定角速度に近い挙動）
    private Vector3 RotateTowardsLimited(Vector3 current, Vector3 targetDir, float maxRad)
    {
        float dot = Mathf.Clamp(Vector3.Dot(current, targetDir), -1f, 1f);
        float angle = Mathf.Acos(dot);
        if (angle <= maxRad) return targetDir;

        // 回転軸
        Vector3 axis = Vector3.Cross(current, targetDir);
        float axisLen = axis.magnitude;
        if (axisLen < 1e-6f)
        {
            // 同一直線 or 真逆
            // 真逆のときは任意の直交軸で少し回す
            axis = Mathf.Abs(current.y) < 0.99f ? Vector3.Cross(current, Vector3.up) : Vector3.Cross(current, Vector3.right);
            axis.Normalize();
        }
        else axis /= axisLen;

        // ロドリゲスの回転公式で current を maxRad だけ回す
        float c = Mathf.Cos(maxRad);
        float s = Mathf.Sin(maxRad);
        Vector3 rotated =
            current * c +
            Vector3.Cross(axis, current) * s +
            axis * Vector3.Dot(axis, current) * (1f - c);

        return rotated.normalized;
    }
}
