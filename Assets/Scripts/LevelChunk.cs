
using System.Collections.Generic;
using UnityEngine;

public enum ChunkType
{
    Floor,
    Gap
}

public class LevelChunk : MonoBehaviour, IPoolable
{
    public ChunkType type;

    public Transform topAnchor;
    public Transform bottomAnchor;

    public Transform leftSlab;
    public Transform rightSlab;

    public Transform[] groundProps;
    public float propMargin = 1.5f;

    public Transform[] enemiesToPlace;

    [Header("Enemy Spawn Area")]
    public Vector2 enemySpawnAreaCenter;
    public Vector2 enemySpawnAreaSize = new Vector2(8f, 3f);

    public float enemyMargin = 1.5f;

    [Range(0f, 1f)]
    public float enemySpawnChance = 0.5f;

    List<GameObject> placedEnemies;

    public float Height
    {
        get
        {
            return topAnchor.position.y - bottomAnchor.position.y;
        }
    }

    public void OnSpawned()
    {
        Damageable[] targets = GetComponentsInChildren<Damageable>(true);

        for (int i = 0; i < targets.Length; i++)
        {
            targets[i].Revive();
        }
    }

    public void SetHole(float holeCenterX, float holeWidth, float halfWidth)
    {
        float holeLeft = holeCenterX - holeWidth * 0.5f;
        float holeRight = holeCenterX + holeWidth * 0.5f;

        FitSlab(leftSlab, -halfWidth, holeLeft);
        FitSlab(rightSlab, holeRight, halfWidth);
    }

    void FitSlab(Transform slab, float from, float to)
    {
        float width = to - from;

        if (width < 0.05f)
        {
            slab.gameObject.SetActive(false);
            return;
        }

        slab.gameObject.SetActive(true);

        Vector3 pos = slab.localPosition;
        pos.x = (from + to) * 0.5f;
        slab.localPosition = pos;

        Vector3 scale = slab.localScale;
        scale.x = width;
        slab.localScale = scale;
    }

    public void PlaceProps(float holeCenterX, float holeWidth, float halfWidth)
    {
        float holeLeft = holeCenterX - holeWidth * 0.5f;
        float holeRight = holeCenterX + holeWidth * 0.5f;

        float leftWidth = holeLeft + halfWidth;
        float rightWidth = halfWidth - holeRight;

        for (int i = 0; i < groundProps.Length; i++)
        {
            bool useLeft;

            if (leftWidth < propMargin * 2f)
            {
                useLeft = false;
            }
            else if (rightWidth < propMargin * 2f)
            {
                useLeft = true;
            }
            else
            {
                useLeft = Random.Range(0f, leftWidth + rightWidth) < leftWidth;
            }

            float from = useLeft ? -halfWidth : holeRight;
            float to = useLeft ? holeLeft : halfWidth;
            float x = (from + to) * 0.5f;

            if (to - from > propMargin * 2f)
            {
                x = Random.Range(from + propMargin, to - propMargin);
            }

            Vector3 pos = groundProps[i].localPosition;
            pos.x = x;
            groundProps[i].localPosition = pos;
        }
    }

    public void PlaceEnemies()
    {
        List<GameObject> placed = new List<GameObject>();

        float minX = enemySpawnAreaCenter.x - enemySpawnAreaSize.x * 0.5f + enemyMargin;
        float maxX = enemySpawnAreaCenter.x + enemySpawnAreaSize.x * 0.5f - enemyMargin;
        float minY = enemySpawnAreaCenter.y - enemySpawnAreaSize.y * 0.5f + enemyMargin;
        float maxY = enemySpawnAreaCenter.y + enemySpawnAreaSize.y * 0.5f - enemyMargin;

        if (minX >= maxX || minY >= maxY)
        {
            placedEnemies = placed;
            return;
        }

        for (int i = 0; i < enemiesToPlace.Length; i++)
        {
            if (Random.value > enemySpawnChance)
            {
                continue;
            }

            Transform enemyPrefab = enemiesToPlace[i];

            if (enemyPrefab == null)
            {
                continue;
            }

            float x = Random.Range(minX, maxX);
            float y = Random.Range(minY, maxY);

            Vector3 spawnPos = new Vector3(x, y, 0f);

            GameObject enemy = Instantiate(enemyPrefab.gameObject, transform);

            enemy.transform.SetLocalPositionAndRotation(spawnPos, enemyPrefab.localRotation);
            placed.Add(enemy);
        }

        placedEnemies = placed;
    }

    public void ResetEnemies()
    {
        foreach (GameObject enemy in placedEnemies)
        {
            placedEnemies.Remove(enemy);
            Destroy(enemy);
        }
    }

    void OnDrawGizmos()
    {
        Gizmos.color = Color.yellow;

        Matrix4x4 previousMatrix = Gizmos.matrix;
        Gizmos.matrix = transform.localToWorldMatrix;

        Gizmos.DrawWireCube(enemySpawnAreaCenter, enemySpawnAreaSize);

        Gizmos.matrix = previousMatrix;
    }
}
