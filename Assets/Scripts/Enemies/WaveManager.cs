using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class WaveManager : MonoBehaviour
{
    public static WaveManager Instance { get; private set; }

    [Header("Waves (looped with rising difficulty)")]
    public List<WaveData> waves = new List<WaveData>();
    public float difficultyPerLoop = 0.3f;

    [Header("Timing")]
    public float delayBeforeFirstWave = 1f;
    public float bannerDuration = 1.6f;
    public float delayBetweenWaves = 1.2f;

    [Header("Spawn Area")]
    public float spawnYOffset = 1f;     // above the top edge of the screen
    public float edgePadding = 1f;

    public int CurrentWave { get; private set; }
    public string CurrentWaveName { get; private set; } = "";
    public float Difficulty { get; private set; } = 1f;
    public int AliveEnemies => alive.Count;
    public Enemy ActiveBoss { get; private set; }

    public UnityEvent<int> OnWaveStart = new UnityEvent<int>();

    readonly HashSet<Enemy> alive = new HashSet<Enemy>();
    Coroutine routine;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    public void RegisterEnemy(Enemy enemy)
    {
        alive.Add(enemy);
        if (enemy.isBoss) ActiveBoss = enemy;
    }

    public void UnregisterEnemy(Enemy enemy)
    {
        alive.Remove(enemy);
        if (ActiveBoss == enemy) ActiveBoss = null;
    }

    public void StartWaves()
    {
        StopWaves();
        alive.Clear();
        CurrentWave = 0;
        Difficulty = 1f;
        routine = StartCoroutine(RunWaves());
    }

#if UNITY_EDITOR
    // Dev shortcut (editor only): F9 jumps straight to the last wave (the boss).
    void Update()
    {
        if (routine == null || waves.Count == 0 || !Input.GetKeyDown(KeyCode.F9)) return;
        StopWaves();
        CurrentWave = waves.Count - 1;
        routine = StartCoroutine(RunWaves());
    }
#endif

    public void StopWaves()
    {
        if (routine != null) StopCoroutine(routine);
        routine = null;
    }

    IEnumerator RunWaves()
    {
        if (waves.Count == 0)
        {
            Debug.LogWarning("[WaveManager] No waves assigned.");
            yield break;
        }

        yield return new WaitForSeconds(delayBeforeFirstWave);

        while (true)
        {
            var wave = waves[CurrentWave % waves.Count];
            int loop = CurrentWave / waves.Count;
            Difficulty = 1f + loop * difficultyPerLoop;
            CurrentWave++;
            CurrentWaveName = wave != null ? wave.waveName : "";

            OnWaveStart.Invoke(CurrentWave);
            if (AudioManager.Instance != null) AudioManager.Instance.Play("Wave");
            yield return new WaitForSeconds(bannerDuration);

            if (wave != null)
            {
                foreach (var group in wave.groups)
                {
                    yield return StartCoroutine(SpawnGroup(group));
                    yield return new WaitForSeconds(wave.timeBetweenGroups / Difficulty);
                }

                if (wave.waitUntilCleared)
                    yield return new WaitUntil(() => alive.Count == 0);
            }

            yield return new WaitForSeconds(delayBetweenWaves);
        }
    }

    IEnumerator SpawnGroup(WaveData.EnemyGroup group)
    {
        if (ObjectPool.Instance == null) yield break;

        // Single-enemy groups (bosses) never multiply with difficulty.
        int count = group.count <= 1 ? 1 : Mathf.RoundToInt(group.count * Mathf.Lerp(1f, Difficulty, 0.5f));
        float y = ScreenBounds.HalfHeight + spawnYOffset;
        float range = ScreenBounds.HalfWidth - edgePadding;
        float columnX = Random.Range(-range, range);

        if (group.pattern == SpawnPattern.Line)
        {
            for (int i = 0; i < count; i++)
            {
                float t = count == 1 ? 0.5f : i / (float)(count - 1);
                ObjectPool.Instance.Spawn(group.poolTag, new Vector3(Mathf.Lerp(-range, range, t), y, 0f), Quaternion.identity);
            }
            yield return new WaitForSeconds(group.spawnInterval);
            yield break;
        }

        for (int i = 0; i < count; i++)
        {
            float x = group.pattern == SpawnPattern.Column ? columnX : Random.Range(-range, range);
            ObjectPool.Instance.Spawn(group.poolTag, new Vector3(x, y, 0f), Quaternion.identity);
            yield return new WaitForSeconds(group.spawnInterval / Difficulty);
        }
    }
}
