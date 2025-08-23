using UnityEngine;

public class Enemy : MonoBehaviour
{
    [Header("Float Settings")]
    public float floatSpeed = 1f;
    public float floatHeight = 2f;
    public float horizontalFloatRange = 3f; // 左右の浮遊範囲
    public float depthFloatRange = 2f; // 前後の浮遊範囲

    [Header("Damage Settings")]
    public float damageReactionDuration = 2f;
    public float shakeIntensity = 0.5f;

    private int enemyID;
    private bool isLockedOn = false;
    private bool isDamaged = false;
    private float damageTimer = 0f;

    private Vector3 originalPosition;
    private Vector3 shakeOffset;
    private float floatTimeY; // Y軸（上下）の浮遊時間
    private float floatTimeX; // X軸（左右）の浮遊時間
    private float floatTimeZ; // Z軸（前後）の浮遊時間

    private Renderer enemyRenderer;
    private Color originalColor;
    private Color lockedOnColor = Color.red;
    private Color damagedColor = Color.yellow;

    void Start()
    {
        originalPosition = transform.position;

        // それぞれ異なるランダムな開始位置と速度
        floatTimeY = Random.Range(0f, Mathf.PI * 2f);
        floatTimeX = Random.Range(0f, Mathf.PI * 2f);
        floatTimeZ = Random.Range(0f, Mathf.PI * 2f);

        enemyRenderer = GetComponent<Renderer>();
        if (enemyRenderer != null)
        {
            originalColor = enemyRenderer.material.color;
        }
    }

    public void Initialize(int id)
    {
        enemyID = id;

        // 各敵で少し異なる浮遊パターンを作る
        floatSpeed *= Random.Range(0.8f, 1.2f);
    }

    void Update()
    {
        HandleFloating();
        HandleDamageReaction();
        UpdateColor();
    }

    void HandleFloating()
    {
        // 3次元での浮遊動作（それぞれ異なる周期）
        floatTimeY += Time.deltaTime * floatSpeed;
        floatTimeX += Time.deltaTime * floatSpeed * 0.7f; // 少し遅い周期
        floatTimeZ += Time.deltaTime * floatSpeed * 0.5f; // さらに遅い周期

        // 各軸での浮遊計算
        Vector3 floatMovement = new Vector3(
            Mathf.Sin(floatTimeX) * horizontalFloatRange, // 左右
            Mathf.Sin(floatTimeY) * floatHeight,          // 上下
            Mathf.Cos(floatTimeZ) * depthFloatRange       // 前後
        );

        Vector3 targetPosition = originalPosition + floatMovement + shakeOffset;
        transform.position = targetPosition;

        // ゆっくりとした回転も追加
        transform.Rotate(0, floatSpeed * 10f * Time.deltaTime, 0);
    }

    void HandleDamageReaction()
    {
        if (isDamaged)
        {
            damageTimer -= Time.deltaTime;

            // シェイク効果
            shakeOffset = new Vector3(
                Random.Range(-shakeIntensity, shakeIntensity),
                Random.Range(-shakeIntensity, shakeIntensity),
                Random.Range(-shakeIntensity, shakeIntensity)
            );

            if (damageTimer <= 0f)
            {
                isDamaged = false;
                shakeOffset = Vector3.zero;
            }
        }
        else
        {
            shakeOffset = Vector3.zero;
        }
    }

    void UpdateColor()
    {
        if (enemyRenderer == null) return;

        Color targetColor = originalColor;

        if (isDamaged)
        {
            targetColor = damagedColor;
        }
        else if (isLockedOn)
        {
            targetColor = lockedOnColor;
        }

        enemyRenderer.material.color = targetColor;
    }

    public void SetLockedOn(bool locked)
    {
        isLockedOn = locked;
    }

    public void TakeDamage()
    {
        isDamaged = true;
        damageTimer = damageReactionDuration;
    }

    // ミサイルとの当たり判定用（距離ベース）
    public bool CheckHit(Vector3 position, float radius = 1f)
    {
        float distance = Vector3.Distance(transform.position, position);
        return distance <= radius;
    }
}