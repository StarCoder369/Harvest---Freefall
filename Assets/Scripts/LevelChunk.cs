
using UnityEngine;

public enum ChunkType
{
    Floor,
    Gap
}

public enum HoleSide
{
    None,
    Left,
    Right
}

public class LevelChunk : MonoBehaviour, IPoolable
{
    public ChunkType type;
    public HoleSide holeSide;
    public Transform topAnchor;
    public Transform bottomAnchor;

    public float Height
    {
        get
        {
            return topAnchor.position.y - bottomAnchor.position.y;
        }
    }

    public void OnSpawned()
    {
        Stompable[] targets = GetComponentsInChildren<Stompable>(true);

        for (int i = 0; i < targets.Length; i++)
        {
            targets[i].Revive();
        }
    }
}
