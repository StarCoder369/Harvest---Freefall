using System.Collections.Generic;
using UnityEngine;

public class LevelGenerator : MonoBehaviour
{
    public Transform player;
    public LevelChunk[] floorChunks;
    public LevelChunk[] gapChunks;
    public float startY = 0f;
    public float spawnAhead = 45f;
    public float despawnBehind = 25f;

    [Range(0, 1)]
    public float gapChanceAfterFloor = 1f;

    [Range(0, 1)]
    public float floorChanceAfterGap = 1f;

    public float shaftHalfWidth = 12f;
    public float minHoleWidth = 5f;
    public float maxHoleWidth = 9f;
    public float minHoleShift = 8f;
    public float firstHoleX = 8f;

    public LayerMask groundLayer;
    public bool spawnEnemies = true;

    [Range(0f, 2f)]
    public float enemyDensity = 1f;
    public float densityPerSection = 0.15f;

    public int safeChunks = 2;
    public EnemySpawnTable[] prewarmTables;

    [Header("Checkpoints")]
    public Checkpoint checkpointPrefab;
    public int floorsPerCheckpoint = 15;
    public int section = 1;

    List<LevelChunk> active = new List<LevelChunk>();
    ChunkType nextType = ChunkType.Floor;
    LevelChunk lastFloor;
    LevelChunk lastGap;
    float lastHoleX;
    bool firstFloor = true;
    int spawnedCount;
    float nextTopY;

    bool stopped;
    int floorsInSection;
    float sectionStartY;
    float estSectionDepth;
    Checkpoint currentCheckpoint;

    public Checkpoint CurrentCheckpoint
    {
        get
        {
            return currentCheckpoint;
        }
    }

    public float EstimatedSectionDepth
    {
        get
        {
            return estSectionDepth;
        }
    }

    void Start()
    {
        for (int i = 0; i < prewarmTables.Length; i++)
        {
            prewarmTables[i].Prewarm();
        }

        if (checkpointPrefab != null)
        {
            PoolManager.Instance.Prewarm(checkpointPrefab.gameObject, 1);
        }

        nextTopY = startY;
        sectionStartY = startY;
        estSectionDepth = Estimate();
        EnemySpawnTable.CurrentSection = section;
        Refill();
    }

    void Update()
    {
        Refill();
        Cleanup();
    }

    float Estimate()
    {
        float perFloor = AvgHeight(floorChunks) + AvgHeight(gapChunks) * gapChanceAfterFloor;
        return Mathf.Max(10f, perFloor * floorsPerCheckpoint);
    }

    float AvgHeight(LevelChunk[] list)
    {
        if (list == null || list.Length == 0)
        {
            return 0f;
        }

        float sum = 0f;

        for (int i = 0; i < list.Length; i++)
        {
            sum += Mathf.Abs(list[i].topAnchor.position.y - list[i].bottomAnchor.position.y);
        }

        return sum / list.Length;
    }

    public float MetersToCheckpoint(float playerY)
    {
        float end = (stopped && currentCheckpoint != null) ? currentCheckpoint.FloorY : sectionStartY - estSectionDepth;
        return Mathf.Max(0f, playerY - end);
    }

    void Refill()
    {
        while (!stopped && nextTopY > player.position.y - spawnAhead)
        {
            SpawnNext();
        }
    }

    void Cleanup()
    {
        while (active.Count > 0 && active[0].bottomAnchor.position.y > player.position.y + despawnBehind)
        {
            PoolManager.Instance.Despawn(active[0].gameObject);
            active.RemoveAt(0);
        }
    }

    void SpawnCheckpoint()
    {
        float anchorOffset = checkpointPrefab.topAnchor.position.y - checkpointPrefab.transform.position.y;
        GameObject obj = PoolManager.Instance.Spawn(checkpointPrefab.gameObject, new Vector3(0f, nextTopY - anchorOffset, 0f), Quaternion.identity);
        Checkpoint cp = obj.GetComponent<Checkpoint>();

        active.Add(cp);
        currentCheckpoint = cp;
        nextTopY -= Mathf.Max(cp.Height, 1f);
        stopped = true;
        estSectionDepth = Mathf.Max(10f, sectionStartY - cp.FloorY);
    }

    void SpawnNext()
    {
        if (checkpointPrefab != null && floorsInSection >= floorsPerCheckpoint && nextType == ChunkType.Floor)
        {
            SpawnCheckpoint();
            return;
        }

        LevelChunk prefab;
        bool isFloor = nextType == ChunkType.Floor;

        if (isFloor)
        {
            prefab = Pick(floorChunks, lastFloor);
            lastFloor = prefab;

            if (Random.Range(0f, 1f) < gapChanceAfterFloor)
            {
                nextType = ChunkType.Gap;
            }
            else
            {
                nextType = ChunkType.Floor;
            }
        }
        else
        {
            prefab = Pick(gapChunks, lastGap);
            lastGap = prefab;

            if (Random.Range(0f, 1f) < floorChanceAfterGap)
            {
                nextType = ChunkType.Floor;
            }
            else
            {
                nextType = ChunkType.Gap;
            }
        }

        float anchorOffset = prefab.topAnchor.position.y - prefab.transform.position.y;

        GameObject obj = PoolManager.Instance.Spawn(prefab.gameObject, new Vector3(0f, nextTopY - anchorOffset, 0f), Quaternion.identity);

        LevelChunk chunk = obj.GetComponent<LevelChunk>();

        if (isFloor)
        {
            ScatterHole(chunk);
            floorsInSection++;
        }

        spawnedCount++;

        if (spawnEnemies && spawnedCount > safeChunks)
        {
            float density = Mathf.Min(2.5f, enemyDensity + (section - 1) * densityPerSection);
            chunk.PlaceEnemies(density, groundLayer);
        }

        active.Add(chunk);
        nextTopY -= Mathf.Max(chunk.Height, 1f);
    }

    public void ShiftWorld(Vector3 shift)
    {
        for (int i = 0; i < active.Count; i++)
        {
            active[i].transform.position += shift;
        }

        nextTopY += shift.y;
        sectionStartY += shift.y;
        Physics2D.SyncTransforms();
    }

    public void ResumeAfterCheckpoint()
    {
        section++;
        EnemySpawnTable.CurrentSection = section;
        nextTopY = currentCheckpoint.bottomAnchor.position.y;
        sectionStartY = nextTopY;
        floorsInSection = 0;
        spawnedCount = 0;
        nextType = ChunkType.Floor;
        firstFloor = true;
        stopped = false;
    }

    public BossArena BeginBoss(BossArena prefab)
    {
        stopped = true;

        Vector3 offset = prefab.topAnchor.position - prefab.transform.position;
        Vector3 pos = currentCheckpoint.bottomAnchor.position - offset;
        return Instantiate(prefab, pos, Quaternion.identity);
    }

    void ScatterHole(LevelChunk chunk)
    {
        float width = Random.Range(minHoleWidth, maxHoleWidth);
        float minX = -shaftHalfWidth + width * 0.5f;
        float maxX = shaftHalfWidth - width * 0.5f;
        float x;

        if (firstFloor)
        {
            x = Mathf.Clamp(firstHoleX, minX, maxX);
            firstFloor = false;
        }
        else
        {
            x = Random.Range(minX, maxX);
            int tries = 0;

            while (Mathf.Abs(x - lastHoleX) < minHoleShift && tries < 10)
            {
                x = Random.Range(minX, maxX);
                tries++;
            }

            if (Mathf.Abs(x - lastHoleX) < minHoleShift)
            {
                x = lastHoleX > 0f ? minX : maxX;
            }
        }

        lastHoleX = x;
        chunk.SetHole(x, width, shaftHalfWidth);
        chunk.PlaceProps(x, width, shaftHalfWidth);
    }

    LevelChunk Pick(LevelChunk[] list, LevelChunk last)
    {
        if (list.Length == 1)
        {
            return list[0];
        }

        LevelChunk pick = list[Random.Range(0, list.Length)];

        while (pick == last)
        {
            pick = list[Random.Range(0, list.Length)];
        }

        return pick;
    }
}
