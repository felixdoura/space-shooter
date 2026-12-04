using UnityEngine;

public class WeaponController : MonoBehaviour
{
    public enum FireMode { Single, Double, Triple, Spread }

    [Header("Settings")]
    public FireMode fireMode = FireMode.Single;
    public float fireRate = 0.14f;      // seconds between shots
    public float bulletSpeed = 16f;
    public float spreadAngle = 10f;
    public string bulletPoolTag = "PlayerBullet";

    [Header("Spawn Points (0 = center, 1 = left, 2 = right)")]
    public Transform[] firePoints;

    float nextFireTime;

    public FireMode Mode => fireMode;

    public void TryFire()
    {
        if (Time.time < nextFireTime) return;
        nextFireTime = Time.time + fireRate;

        switch (fireMode)
        {
            case FireMode.Single:
                Fire(Point(0), 0f);
                break;
            case FireMode.Double:
                Fire(Point(1), 0f);
                Fire(Point(2), 0f);
                break;
            case FireMode.Triple:
                Fire(Point(0), 0f);
                Fire(Point(0), spreadAngle);
                Fire(Point(0), -spreadAngle);
                break;
            case FireMode.Spread:
                Fire(Point(1), 0f);
                Fire(Point(2), 0f);
                Fire(Point(0), spreadAngle);
                Fire(Point(0), -spreadAngle);
                Fire(Point(0), spreadAngle * 2f);
                Fire(Point(0), -spreadAngle * 2f);
                break;
        }

        if (AudioManager.Instance != null) AudioManager.Instance.Play("Shoot", 0.6f);
    }

    Vector3 Point(int index)
    {
        if (firePoints != null && index < firePoints.Length && firePoints[index] != null)
            return firePoints[index].position;
        return transform.position + Vector3.up * 0.6f;
    }

    void Fire(Vector3 position, float angle)
    {
        if (ObjectPool.Instance == null) return;
        var obj = ObjectPool.Instance.Spawn(bulletPoolTag, position, Quaternion.identity);
        if (obj == null || !obj.TryGetComponent<Bullet>(out var bullet)) return;
        Vector2 dir = Quaternion.Euler(0f, 0f, angle) * Vector3.up;
        bullet.Init(dir * bulletSpeed, Team.Player);
    }

    public void Upgrade()
    {
        if (fireMode < FireMode.Spread) fireMode++;
    }

    public void Downgrade()
    {
        if (fireMode > FireMode.Single) fireMode--;
    }
}
