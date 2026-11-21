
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

    List<LevelChunk> active = new List<LevelChunk>();
    List<LevelChunk> candidates = new List<LevelChunk>();
    ChunkType nextType = ChunkType.Floor;
    HoleSide lastHole = HoleSide.Left;
    LevelChunk lastGap;
    float nextTopY;

    void Start()
    {
        nextTopY = startY;
        Refill();
    }

    void Update()
    {
        Refill();
        Cleanup();
    }

    void Refill()
    {
        while (nextTopY > player.position.y - spawnAhead)
        {
            SpawnNext();
        }
    }

    void Cleanup()
    {
        while (active.Count > 0 &&
               active[0].bottomAnchor.position.y > player.position.y + despawnBehind)
        {
            PoolManager.Instance.Despawn(active[0].gameObject);
            active.RemoveAt(0);
        }
    }

    void SpawnNext()
    {
        LevelChunk prefab;

        if (nextType == ChunkType.Floor)
        {
            prefab = PickFloor();
            lastHole = prefab.holeSide;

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
            prefab = PickGap();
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

        GameObject obj = PoolManager.Instance.Spawn(
            prefab.gameObject,
            new Vector3(0f, nextTopY, 0f),
            Quaternion.identity
        );

        LevelChunk chunk = obj.GetComponent<LevelChunk>();

        float shift = nextTopY - chunk.topAnchor.position.y;
        chunk.transform.position += Vector3.up * shift;

        active.Add(chunk);
        nextTopY -= Mathf.Max(chunk.Height, 1f);
    }

    LevelChunk PickFloor()
    {
        candidates.Clear();

        for (int i = 0; i < floorChunks.Length; i++)
        {
            if (floorChunks[i].holeSide != lastHole)
            {
                candidates.Add(floorChunks[i]);
            }
        }

        if (candidates.Count == 0)
        {
            return floorChunks[Random.Range(0, floorChunks.Length)];
        }

        return candidates[Random.Range(0, candidates.Count)];
    }

    LevelChunk PickGap()
    {
        if (gapChunks.Length == 1)
        {
            return gapChunks[0];
        }

        LevelChunk pick = gapChunks[Random.Range(0, gapChunks.Length)];

        while (pick == lastGap)
        {
            pick = gapChunks[Random.Range(0, gapChunks.Length)];
        }

        return pick;
    }
}
