using UnityEngine;

public enum SpawnPlacement
{
    Ground,
    Air,
    Any
}

[System.Serializable]
public class SpawnEntry
{
    public string label = "Enemy";
    public GameObject prefab;
    public SpawnPlacement placement = SpawnPlacement.Ground;
    public float weight = 1f;
    public int maxPerZone;
    public int prewarm = 3;
    public int minSection = 1;    // enemy only spawns from this section onward
}

[CreateAssetMenu(menuName = "Scriptable Objects/Spawn Table")]
public class EnemySpawnTable : ScriptableObject
{
    public static int CurrentSection = 1;    // set by LevelGenerator

    public SpawnEntry[] entries;

    public int Roll(SpawnPlacement zonePlacement, int[] spawned)
    {
        float total = 0f;

        for (int i = 0; i < entries.Length; i++)
        {
            if (IsEligible(i, zonePlacement, spawned))
            {
                total += entries[i].weight;
            }
        }

        if (total <= 0f)
        {
            return -1;
        }

        float roll = Random.Range(0f, total);
        int last = -1;

        for (int i = 0; i < entries.Length; i++)
        {
            if (!IsEligible(i, zonePlacement, spawned))
            {
                continue;
            }

            last = i;
            roll -= entries[i].weight;

            if (roll <= 0f)
            {
                return i;
            }
        }

        return last;
    }

    bool IsEligible(int index, SpawnPlacement zonePlacement, int[] spawned)
    {
        SpawnEntry entry = entries[index];

        if (entry.prefab == null || entry.weight <= 0f)
        {
            return false;
        }

        if (entry.minSection > CurrentSection)
        {
            return false;
        }

        if (entry.maxPerZone > 0 && spawned[index] >= entry.maxPerZone)
        {
            return false;
        }

        if (zonePlacement == SpawnPlacement.Any || entry.placement == SpawnPlacement.Any)
        {
            return true;
        }

        return entry.placement == zonePlacement;
    }

    public void Prewarm()
    {
        for (int i = 0; i < entries.Length; i++)
        {
            if (entries[i].prefab != null && entries[i].prewarm > 0)
            {
                PoolManager.Instance.Prewarm(entries[i].prefab, entries[i].prewarm);
            }
        }
    }
}
