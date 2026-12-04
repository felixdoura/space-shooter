using System.Collections;
using UnityEngine;

// Returns the object to its pool after a delay (explosions, hit effects).
public class AutoDespawn : MonoBehaviour
{
    public float lifetime = 0.6f;

    PooledObject pooled;

    void Awake() => TryGetComponent(out pooled);

    void OnEnable() => StartCoroutine(DespawnAfter());

    IEnumerator DespawnAfter()
    {
        yield return new WaitForSeconds(lifetime);
        if (pooled == null) TryGetComponent(out pooled);
        if (pooled != null) pooled.Despawn();
        else gameObject.SetActive(false);
    }
}
