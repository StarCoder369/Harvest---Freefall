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

    List<LevelChunk> active = new List<LevelChunk>();
    ChunkType nextType = ChunkType.Floor;
    LevelChunk lastFloor;
    LevelChunk lastGap;
    float lastHoleX;
    bool firstFloor = true;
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

        GameObject obj = PoolManager.Instance.Spawn(
            prefab.gameObject,
            new Vector3(0f, nextTopY - anchorOffset, 0f),
            Quaternion.identity
        );

        LevelChunk chunk = obj.GetComponent<LevelChunk>();

        if (isFloor)
        {
            ScatterHole(chunk);
        }

        active.Add(chunk);
        nextTopY -= Mathf.Max(chunk.Height, 1f);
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
