using System.Collections.Generic;
using UnityEngine;

public class ObjectPool : MonoBehaviour
{
    public static ObjectPool Instance { get; private set; }

    [System.Serializable]
    public class Pool
    {
        public string tag;
        public GameObject prefab;
        public int size = 10;
    }

    public List<Pool> pools = new List<Pool>();

    readonly Dictionary<string, Queue<GameObject>> available = new Dictionary<string, Queue<GameObject>>();
    readonly Dictionary<string, GameObject> prefabs = new Dictionary<string, GameObject>();

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        foreach (var pool in pools)
        {
            if (pool.prefab == null || string.IsNullOrEmpty(pool.tag)) continue;
            prefabs[pool.tag] = pool.prefab;
            var queue = new Queue<GameObject>();
            available[pool.tag] = queue;
            for (int i = 0; i < pool.size; i++) queue.Enqueue(Create(pool.tag));
        }
    }

    GameObject Create(string tag)
    {
        var obj = Instantiate(prefabs[tag], transform);
        obj.SetActive(false);
        if (!obj.TryGetComponent<PooledObject>(out var pooled)) pooled = obj.AddComponent<PooledObject>();
        pooled.poolTag = tag;
        return obj;
    }

    public GameObject Spawn(string tag, Vector3 position, Quaternion rotation)
    {
        if (string.IsNullOrEmpty(tag)) return null;
        if (!available.TryGetValue(tag, out var queue))
        {
            Debug.LogWarning($"[ObjectPool] No pool with tag '{tag}'.");
            return null;
        }

        var obj = queue.Count > 0 ? queue.Dequeue() : Create(tag);
        obj.transform.SetPositionAndRotation(position, rotation);
        obj.SetActive(true);
        return obj;
    }

    public void Despawn(GameObject obj)
    {
        if (obj == null || !obj.activeSelf) return; // already back in the pool
        if (obj.TryGetComponent<PooledObject>(out var pooled) && available.TryGetValue(pooled.poolTag, out var queue))
        {
            obj.SetActive(false);
            queue.Enqueue(obj);
        }
        else
        {
            Destroy(obj);
        }
    }

    public void DespawnAll()
    {
        foreach (Transform child in transform)
            if (child.gameObject.activeSelf) Despawn(child.gameObject);
    }
}
