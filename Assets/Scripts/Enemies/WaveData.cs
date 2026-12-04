using System.Collections.Generic;
using UnityEngine;

public enum SpawnPattern { Random, Line, Column }

// One wave of the game, editable from the Inspector without touching code.
[CreateAssetMenu(fileName = "WaveData", menuName = "SpaceShooter/Wave Data")]
public class WaveData : ScriptableObject
{
    [System.Serializable]
    public class EnemyGroup
    {
        public string poolTag = "EnemyBasic";
        public int count = 5;
        public float spawnInterval = 0.6f;   // seconds between spawns inside the group
        public SpawnPattern pattern = SpawnPattern.Random;
    }

    public string waveName = "Wave";
    public List<EnemyGroup> groups = new List<EnemyGroup>();
    public float timeBetweenGroups = 1.5f;
    public bool waitUntilCleared = true;     // next wave starts only after every enemy is gone
}
