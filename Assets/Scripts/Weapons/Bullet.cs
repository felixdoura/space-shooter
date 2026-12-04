using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class Bullet : MonoBehaviour
{
    public int damage = 1;
    public string hitEffectTag = "HitEffect";

    Rigidbody2D rb;
    PooledObject pooled;
    Team owner;
    bool consumed;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        TryGetComponent(out pooled);
    }

    void OnEnable() => consumed = false;

    public void Init(Vector2 velocity, Team owner)
    {
        this.owner = owner;
        rb.linearVelocity = velocity;
        float angle = Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg - 90f;
        transform.rotation = Quaternion.Euler(0f, 0f, angle);
    }

    void Update()
    {
        Vector3 p = transform.position;
        if (Mathf.Abs(p.x) > ScreenBounds.HalfWidth + 1f || Mathf.Abs(p.y) > ScreenBounds.HalfHeight + 1f)
            Despawn();
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (consumed) return;
        var target = other.GetComponentInParent<IDamageable>();
        if (target == null || target.Team == owner) return;

        consumed = true;
        target.TakeDamage(damage);
        if (ObjectPool.Instance != null) ObjectPool.Instance.Spawn(hitEffectTag, transform.position, Quaternion.identity);
        Despawn();
    }

    void Despawn()
    {
        if (pooled != null) pooled.Despawn();
        else gameObject.SetActive(false);
    }
}
