using System.Collections.Generic;
using UnityEngine;

public class EnemySpawnZone : MonoBehaviour
{
    public EnemySpawnTable table;
    public SpawnPlacement placement = SpawnPlacement.Ground;
    public Vector2 size = new(10f, 4f);
    public Vector2Int countRange = new(1, 3);

    [Range(0f, 1f)]
    public float chance = 1f;

    public float margin = 1f;
    public float spacing = 2f;
    public float airClearance = 0.8f;
    public float groundSkin = 0.02f;
    public int placeTries = 8;

    List<Vector2> used = new();

    public void Spawn(float density, LayerMask groundLayer)
    {
        if (table == null || table.entries.Length == 0)
        {
            return;
        }

        if (Random.value > chance * density)
        {
            return;
        }

        int count = Mathf.RoundToInt(Random.Range(countRange.x, countRange.y + 1) * density);
        int[] spawned = new int[table.entries.Length];
        used.Clear();

        for (int i = 0; i < count; i++)
        {
            int index = table.Roll(placement, spawned);

            if (index < 0)
            {
                break;
            }

            SpawnEntry entry = table.entries[index];
            SpawnPlacement mode = placement;

            if (mode == SpawnPlacement.Any)
            {
                mode = entry.placement == SpawnPlacement.Any ? SpawnPlacement.Ground : entry.placement;
            }

            Vector2 point;
            bool found;

            if (mode == SpawnPlacement.Ground)
            {
                found = FindGround(groundLayer, out point);
            }
            else
            {
                found = FindAir(groundLayer, out point);
            }

            if (!found)
            {
                continue;
            }

            used.Add(point);
            Place(entry.prefab, point, mode == SpawnPlacement.Ground);
            spawned[index]++;
        }
    }

    bool FindGround(LayerMask groundLayer, out Vector2 point)
    {
        Vector2 center = transform.position;
        float minX = center.x - size.x * 0.5f + margin;
        float maxX = center.x + size.x * 0.5f - margin;
        float top = center.y + size.y * 0.5f;

        point = Vector2.zero;

        if (minX >= maxX)
        {
            return false;
        }

        for (int i = 0; i < placeTries; i++)
        {
            float x = Random.Range(minX, maxX);
            RaycastHit2D hit = Physics2D.Raycast(new Vector2(x, top), Vector2.down, size.y, groundLayer);

            if (hit.collider == null || hit.fraction <= 0f || hit.normal.y < 0.7f)
            {
                continue;
            }

            if (TooClose(hit.point))
            {
                continue;
            }

            point = hit.point;
            return true;
        }

        return false;
    }

    bool FindAir(LayerMask groundLayer, out Vector2 point)
    {
        Vector2 center = transform.position;
        float minX = center.x - size.x * 0.5f + margin;
        float maxX = center.x + size.x * 0.5f - margin;
        float minY = center.y - size.y * 0.5f + margin;
        float maxY = center.y + size.y * 0.5f - margin;

        point = Vector2.zero;

        if (minX >= maxX || minY >= maxY)
        {
            return false;
        }

        for (int i = 0; i < placeTries; i++)
        {
            Vector2 candidate = new Vector2(Random.Range(minX, maxX), Random.Range(minY, maxY));

            if (Physics2D.OverlapCircle(candidate, airClearance, groundLayer) != null)
            {
                continue;
            }

            if (TooClose(candidate))
            {
                continue;
            }

            point = candidate;
            return true;
        }

        return false;
    }

    bool TooClose(Vector2 point)
    {
        for (int i = 0; i < used.Count; i++)
        {
            if (Vector2.Distance(used[i], point) < spacing)
            {
                return true;
            }
        }

        return false;
    }

    void Place(GameObject prefab, Vector2 point, bool onGround)
    {
        GameObject enemy = PoolManager.Instance.Spawn(prefab, point, prefab.transform.rotation);

        if (!onGround)
        {
            return;
        }

        Physics2D.SyncTransforms();

        Collider2D col = enemy.GetComponentInChildren<Collider2D>();

        if (col == null)
        {
            return;
        }

        float lift = point.y - col.bounds.min.y + groundSkin;
        enemy.transform.position += Vector3.up * lift;
    }

    void OnDrawGizmos()
    {
        if (placement == SpawnPlacement.Ground)
        {
            Gizmos.color = new Color(0.3f, 1f, 0.4f, 0.9f);
        }
        else if (placement == SpawnPlacement.Air)
        {
            Gizmos.color = new Color(0.3f, 0.9f, 1f, 0.9f);
        }
        else
        {
            Gizmos.color = new Color(1f, 0.9f, 0.3f, 0.9f);
        }

        Gizmos.DrawWireCube(transform.position, size);
    }
}
