using UnityEngine;

// Added automatically by ObjectPool to every pooled instance so it knows where to return.
public class PooledObject : MonoBehaviour
{
    public string poolTag;

    public void Despawn()
    {
        if (ObjectPool.Instance != null) ObjectPool.Instance.Despawn(gameObject);
        else Destroy(gameObject);
    }
}
