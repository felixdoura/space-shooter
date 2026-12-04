using UnityEngine;

public enum EnemyMovement { Straight, Sine, Zigzag, Hover }

[RequireComponent(typeof(Rigidbody2D))]
public class Enemy : MonoBehaviour, IDamageable
{
    [Header("Stats")]
    public int maxHealth = 1;
    public int scoreValue = 100;
    public bool isBoss;

    [Header("Movement")]
    public EnemyMovement movement = EnemyMovement.Straight;
    public float speed = 3f;
    public float amplitude = 2f;      // Sine / Zigzag / Hover side movement
    public float frequency = 2f;
    public float hoverY = 2.8f;       // Hover: where it stops descending
    public float spinSpeed = 0f;      // degrees per second applied to the sprite

    [Header("Shooting")]
    public bool canShoot;
    public float shootInterval = 2f;
    public float firstShotDelay = 0.8f;
    public int bulletsPerShot = 1;
    public float spreadAngle = 15f;
    public float bulletSpeed = 5f;
    public bool aimAtPlayer;
    public string bulletPoolTag = "EnemyBullet";

    [Header("Visuals")]
    public Sprite[] randomSprites;    // optional: pick one on spawn (asteroids)
    public string explosionPoolTag = "ExplosionEnemy";
    public float deathShake = 0.12f;

    [Header("Drops")]
    [Range(0f, 1f)] public float dropChance = 0.08f;

    public Team Team => Team.Enemy;
    public int CurrentHealth => health;
    public int MaxHealthScaled { get; private set; }

    Rigidbody2D rb;
    SpriteRenderer spriteRenderer;
    PooledObject pooled;
    Color baseColor = Color.white;
    int health;
    float age;
    float shootTimer;
    float flashTimer;
    float difficulty = 1f;
    bool dead;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (spriteRenderer != null) baseColor = spriteRenderer.color;
        TryGetComponent(out pooled);
    }

    void OnEnable()
    {
        difficulty = WaveManager.Instance != null ? WaveManager.Instance.Difficulty : 1f;
        MaxHealthScaled = Mathf.Max(1, Mathf.RoundToInt(maxHealth * (isBoss ? difficulty : Mathf.Lerp(1f, difficulty, 0.5f))));
        health = MaxHealthScaled;
        age = Random.value * 6f;
        shootTimer = firstShotDelay + Random.Range(0f, shootInterval * 0.5f);
        flashTimer = 0f;
        dead = false;

        if (spriteRenderer != null)
        {
            spriteRenderer.color = baseColor;
            if (randomSprites != null && randomSprites.Length > 0)
                spriteRenderer.sprite = randomSprites[Random.Range(0, randomSprites.Length)];
            spriteRenderer.transform.localRotation = Quaternion.identity;
        }

        if (WaveManager.Instance != null) WaveManager.Instance.RegisterEnemy(this);
    }

    void OnDisable()
    {
        if (WaveManager.Instance != null) WaveManager.Instance.UnregisterEnemy(this);
    }

    void Update()
    {
        // Enemies keep flying after game over so the screen doesn't freeze; pause is handled by timeScale.
        if (GameManager.Instance == null || GameManager.Instance.CurrentState == GameState.Menu)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        age += Time.deltaTime;
        rb.linearVelocity = ComputeVelocity();

        if (spinSpeed != 0f && spriteRenderer != null)
            spriteRenderer.transform.Rotate(0f, 0f, spinSpeed * Time.deltaTime);

        if (transform.position.y < -ScreenBounds.HalfHeight - 1.5f)
        {
            Despawn();
            return;
        }

        if (canShoot && GameManager.Playing && transform.position.y < ScreenBounds.HalfHeight - 0.3f)
        {
            shootTimer -= Time.deltaTime;
            if (shootTimer <= 0f)
            {
                Shoot();
                shootTimer = shootInterval / Mathf.Lerp(1f, difficulty, 0.5f);
            }
        }

        if (flashTimer > 0f)
        {
            flashTimer -= Time.deltaTime;
            if (spriteRenderer != null)
                spriteRenderer.color = flashTimer > 0f ? new Color(1f, 0.45f, 0.45f, 1f) : baseColor;
        }
    }

    Vector2 ComputeVelocity()
    {
        float down = speed * Mathf.Lerp(1f, difficulty, 0.6f);
        switch (movement)
        {
            case EnemyMovement.Sine:
                return new Vector2(Mathf.Cos(age * frequency) * amplitude * frequency * 0.5f, -down);
            case EnemyMovement.Zigzag:
                return new Vector2(Mathf.Sin(age * frequency) >= 0f ? amplitude : -amplitude, -down);
            case EnemyMovement.Hover:
                if (transform.position.y > hoverY) return new Vector2(0f, -down);
                float targetX = Mathf.Sin(age * frequency * 0.5f) * Mathf.Min(amplitude, ScreenBounds.HalfWidth - 1.5f);
                return new Vector2((targetX - transform.position.x) * 2f, (hoverY - transform.position.y) * 2f);
            default:
                return new Vector2(0f, -down);
        }
    }

    void Shoot()
    {
        if (ObjectPool.Instance == null) return;

        Vector2 baseDir = Vector2.down;
        if (aimAtPlayer && PlayerController.Instance != null && PlayerController.Instance.gameObject.activeInHierarchy)
            baseDir = ((Vector2)(PlayerController.Instance.transform.position - transform.position)).normalized;

        int count = Mathf.Max(1, bulletsPerShot);
        for (int i = 0; i < count; i++)
        {
            float offset = (i - (count - 1) * 0.5f) * spreadAngle;
            Vector2 dir = Quaternion.Euler(0f, 0f, offset) * baseDir;
            var obj = ObjectPool.Instance.Spawn(bulletPoolTag, transform.position + (Vector3)(dir * 0.5f), Quaternion.identity);
            if (obj != null && obj.TryGetComponent<Bullet>(out var bullet))
                bullet.Init(dir * bulletSpeed, Team.Enemy);
        }

        if (AudioManager.Instance != null) AudioManager.Instance.Play("EnemyShoot", isBoss ? 0.8f : 0.5f);
    }

    public void TakeDamage(int amount)
    {
        if (dead || !gameObject.activeInHierarchy) return;
        health -= amount;
        flashTimer = 0.07f;
        if (AudioManager.Instance != null) AudioManager.Instance.Play("Hit", 0.5f);
        if (health <= 0) Die();
    }

    void Die()
    {
        if (dead) return;
        dead = true;

        if (ScoreManager.Instance != null) ScoreManager.Instance.AddKill(scoreValue);
        if (ObjectPool.Instance != null)
        {
            ObjectPool.Instance.Spawn(explosionPoolTag, transform.position, Quaternion.identity);
            if (isBoss || Random.value < dropChance)
            {
                string drop = Random.value < 0.5f ? "PowerUpWeapon" : "PowerUpHealth";
                ObjectPool.Instance.Spawn(drop, transform.position, Quaternion.identity);
            }
        }
        if (AudioManager.Instance != null) AudioManager.Instance.Play(isBoss ? "BigExplode" : "Explode", 0.7f);
        if (CameraShake.Instance != null && deathShake > 0f) CameraShake.Instance.Shake(isBoss ? 0.7f : 0.15f, deathShake);

        Despawn();
    }

    void Despawn()
    {
        rb.linearVelocity = Vector2.zero;
        if (pooled != null) pooled.Despawn();
        else gameObject.SetActive(false);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (dead) return;
        var player = other.GetComponentInParent<PlayerController>();
        if (player == null) return;

        player.TakeDamage(1);
        if (isBoss) TakeDamage(5);
        else Die();
    }
}
