using UnityEngine;

public enum ChunkType
{
    Floor,
    Gap
}

public class LevelChunk : MonoBehaviour
{
    public ChunkType type;

    public Transform topAnchor;
    public Transform bottomAnchor;

    public Transform leftSlab;
    public Transform rightSlab;

    public Transform[] groundProps;
    public float propMargin = 1.5f;

    EnemySpawnZone[] zones;

    public float Height
    {
        get
        {
            return topAnchor.position.y - bottomAnchor.position.y;
        }
    }

    void Awake()
    {
        zones = GetComponentsInChildren<EnemySpawnZone>(true);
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

    public void PlaceEnemies(float density, LayerMask groundLayer)
    {
        Physics2D.SyncTransforms();

        for (int i = 0; i < zones.Length; i++)
        {
            zones[i].Spawn(density, groundLayer);
        }

        Physics2D.SyncTransforms();
    }
}
