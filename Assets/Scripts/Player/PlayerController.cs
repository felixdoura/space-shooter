using System.Collections;
using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController : MonoBehaviour, IDamageable
{
    public static PlayerController Instance { get; private set; }

    [Header("Movement")]
    public float moveSpeed = 8f;
    public float edgePadding = 0.8f;

    [Header("Banking sprites (hard left, left, center, right, hard right)")]
    public Sprite[] bankFrames;
    public float bankSmooth = 10f;

    [Header("Health")]
    public int maxLives = 3;
    public int lifeCap = 5;
    public float invincibilityDuration = 2f;
    public float blinkInterval = 0.1f;

    [Header("Effects")]
    public string hitEffectTag = "ExplosionEnemy";
    public string deathEffectTag = "ExplosionBig";

    public UnityEvent<int> OnLivesChanged = new UnityEvent<int>();

    public int CurrentLives { get; private set; }
    public Team Team => Team.Player;
    public WeaponController Weapon { get; private set; }

    Rigidbody2D rb;
    SpriteRenderer spriteRenderer;
    bool isInvincible;
    Vector2 moveInput;
    float bank; // -1..1

    void Awake()
    {
        Instance = this;
        rb = GetComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        Weapon = GetComponent<WeaponController>();
        CurrentLives = maxLives;
    }

    void Update()
    {
        if (!GameManager.Playing)
        {
            moveInput = Vector2.zero;
            return;
        }

        moveInput = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));

        bool firing = Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.J) || Input.GetMouseButton(0);
        if (firing && Weapon != null) Weapon.TryFire();

        UpdateBanking();
    }

    void UpdateBanking()
    {
        bank = Mathf.MoveTowards(bank, moveInput.x, Time.deltaTime * bankSmooth * 0.5f);
        if (spriteRenderer == null || bankFrames == null || bankFrames.Length < 5) return;
        int index = Mathf.Clamp(Mathf.RoundToInt((bank + 1f) * 2f), 0, 4);
        if (bankFrames[index] != null) spriteRenderer.sprite = bankFrames[index];
    }

    void FixedUpdate()
    {
        if (!GameManager.Playing) return;

        Vector2 next = rb.position + moveInput.normalized * moveSpeed * Time.fixedDeltaTime;
        float hw = ScreenBounds.HalfWidth - edgePadding;
        float hh = ScreenBounds.HalfHeight - edgePadding;
        next.x = Mathf.Clamp(next.x, -hw, hw);
        next.y = Mathf.Clamp(next.y, -hh, hh * 0.4f); // keep the player in the lower part of the screen
        rb.MovePosition(next);
    }

    public void TakeDamage(int amount)
    {
        if (isInvincible || CurrentLives <= 0 || !GameManager.Playing) return;

        CurrentLives = Mathf.Max(0, CurrentLives - 1);
        OnLivesChanged.Invoke(CurrentLives);

        if (ScoreManager.Instance != null) ScoreManager.Instance.ResetMultiplier();
        if (CameraShake.Instance != null) CameraShake.Instance.Shake(0.3f, 0.35f);
        if (Weapon != null) Weapon.Downgrade();

        if (CurrentLives <= 0)
        {
            if (ObjectPool.Instance != null) ObjectPool.Instance.Spawn(deathEffectTag, transform.position, Quaternion.identity);
            if (AudioManager.Instance != null) AudioManager.Instance.Play("BigExplode");
            if (CameraShake.Instance != null) CameraShake.Instance.Shake(0.6f, 0.6f);
            gameObject.SetActive(false);
            if (GameManager.Instance != null) GameManager.Instance.TriggerGameOver();
        }
        else
        {
            if (ObjectPool.Instance != null) ObjectPool.Instance.Spawn(hitEffectTag, transform.position, Quaternion.identity);
            if (AudioManager.Instance != null) AudioManager.Instance.Play("PlayerHit");
            StartCoroutine(InvincibilityRoutine());
        }
    }

    public void AddLife()
    {
        CurrentLives = Mathf.Min(CurrentLives + 1, lifeCap);
        OnLivesChanged.Invoke(CurrentLives);
    }

    IEnumerator InvincibilityRoutine()
    {
        isInvincible = true;
        float elapsed = 0f;
        while (elapsed < invincibilityDuration)
        {
            if (spriteRenderer != null) spriteRenderer.enabled = !spriteRenderer.enabled;
            yield return new WaitForSeconds(blinkInterval);
            elapsed += blinkInterval;
        }
        if (spriteRenderer != null) spriteRenderer.enabled = true;
        isInvincible = false;
    }
}
