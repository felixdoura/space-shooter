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

    [Header("Touch (phones and tablets)")]
    [Tooltip("1 = the ship moves exactly as far as the finger.")]
    public float touchSensitivity = 1.25f;

    [Header("Effects")]
    public string hitEffectTag = "ExplosionEnemy";
    public string deathEffectTag = "ExplosionBig";

    public UnityEvent<int> OnLivesChanged = new UnityEvent<int>();

    public int CurrentLives { get; private set; }
    public Team Team => Team.Player;
    public WeaponController Weapon { get; private set; }

    // True on phones/tablets, or as soon as any touch is seen. PC with mouse and keyboard never enters it.
    public static bool TouchMode { get; private set; }

    Rigidbody2D rb;
    SpriteRenderer spriteRenderer;
    bool isInvincible;
    Vector2 moveInput;
    float bank; // -1..1

    int touchId = -1;
    Vector2 lastTouchPosition;
    Vector2 touchMoveWorld;   // finger movement since the last physics step, in world units
    float touchBank;

    void Awake()
    {
        Instance = this;
        rb = GetComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        Weapon = GetComponent<WeaponController>();
        CurrentLives = maxLives;
        if (Application.isMobilePlatform) TouchMode = true;
    }

    void Update()
    {
        if (Input.touchCount > 0) TouchMode = true;

        if (!GameManager.Playing)
        {
            moveInput = Vector2.zero;
            touchMoveWorld = Vector2.zero;
            touchId = -1;
            return;
        }

        moveInput = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
        bool touching = ReadTouch();

        bool firing = Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.J) || Input.GetMouseButton(0) || touching;
        if (firing && Weapon != null) Weapon.TryFire();

        UpdateBanking();
    }

    // Relative drag: the ship copies the finger's movement from wherever it touches,
    // so the finger never covers the ship. Firing is automatic while a finger is down.
    bool ReadTouch()
    {
        touchBank = 0f;
        if (Input.touchCount == 0)
        {
            touchId = -1;
            return false;
        }

        Touch touch = default;
        bool found = false;
        for (int i = 0; i < Input.touchCount; i++)
        {
            var t = Input.GetTouch(i);
            if (t.fingerId == touchId) { touch = t; found = true; break; }
        }
        if (!found)
        {
            touch = Input.GetTouch(0);
            touchId = touch.fingerId;
            lastTouchPosition = touch.position;
        }

        if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
        {
            touchId = -1;
            return false;
        }

        Vector2 deltaPixels = touch.position - lastTouchPosition;
        lastTouchPosition = touch.position;
        float worldPerPixel = 2f * ScreenBounds.HalfHeight / Mathf.Max(1, Screen.height);
        Vector2 deltaWorld = deltaPixels * worldPerPixel * touchSensitivity;
        touchMoveWorld += deltaWorld;
        touchBank = Mathf.Clamp(deltaWorld.x / Mathf.Max(0.001f, Time.deltaTime) / moveSpeed, -1f, 1f);
        return true;
    }

    void UpdateBanking()
    {
        float target = Mathf.Abs(moveInput.x) > 0.01f ? moveInput.x : touchBank;
        bank = Mathf.MoveTowards(bank, target, Time.deltaTime * bankSmooth * 0.5f);
        if (spriteRenderer == null || bankFrames == null || bankFrames.Length < 5) return;
        int index = Mathf.Clamp(Mathf.RoundToInt((bank + 1f) * 2f), 0, 4);
        if (bankFrames[index] != null) spriteRenderer.sprite = bankFrames[index];
    }

    void FixedUpdate()
    {
        if (!GameManager.Playing) return;

        Vector2 next = rb.position + moveInput.normalized * moveSpeed * Time.fixedDeltaTime + touchMoveWorld;
        touchMoveWorld = Vector2.zero;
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
