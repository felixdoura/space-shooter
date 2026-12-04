using UnityEngine;

public enum PowerUpType { Weapon, Health }

[RequireComponent(typeof(Rigidbody2D))]
public class PowerUp : MonoBehaviour
{
    public PowerUpType type = PowerUpType.Weapon;
    public float fallSpeed = 1.6f;
    public float wobble = 0.8f;
    public int bonusPoints = 250;

    Rigidbody2D rb;
    PooledObject pooled;
    float age;
    bool collected;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        TryGetComponent(out pooled);
    }

    void OnEnable()
    {
        age = 0f;
        collected = false;
    }

    void Update()
    {
        if (GameManager.Instance == null || GameManager.Instance.CurrentState == GameState.Menu)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        age += Time.deltaTime;
        rb.linearVelocity = new Vector2(Mathf.Sin(age * 3f) * wobble, -fallSpeed);

        if (transform.position.y < -ScreenBounds.HalfHeight - 1f) Despawn();
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (collected) return;
        var player = other.GetComponentInParent<PlayerController>();
        if (player == null) return;

        collected = true;
        if (type == PowerUpType.Weapon && player.Weapon != null) player.Weapon.Upgrade();
        else if (type == PowerUpType.Health) player.AddLife();

        if (ScoreManager.Instance != null) ScoreManager.Instance.AddBonus(bonusPoints);
        if (AudioManager.Instance != null) AudioManager.Instance.Play("PowerUp");
        Despawn();
    }

    void Despawn()
    {
        if (pooled != null) pooled.Despawn();
        else gameObject.SetActive(false);
    }
}
