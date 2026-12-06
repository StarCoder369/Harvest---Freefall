using System.Collections.Generic;
using UnityEngine;

public interface IPoolable
{
    void OnSpawned();
}

public class PooledObject : MonoBehaviour
{
    public GameObject prefab;
}

[System.Serializable]
public class PoolEntry
{
    public GameObject prefab;
    public int count = 3;
}

public class PoolManager : MonoBehaviour
{
    public static PoolManager Instance;

    public PoolEntry[] prewarm;

    Dictionary<GameObject, Queue<GameObject>> pools = new Dictionary<GameObject, Queue<GameObject>>();

    void Awake()
    {
        Instance = this;

        for (int i = 0; i < prewarm.Length; i++)
        {
            Prewarm(prewarm[i].prefab, prewarm[i].count);
        }
    }

    public void Prewarm(GameObject prefab, int count)
    {
        Queue<GameObject> queue = GetQueue(prefab);

        while (queue.Count < count)
        {
            GameObject obj = CreateNew(prefab);
            obj.SetActive(false);
            queue.Enqueue(obj);
        }
    }

    Queue<GameObject> GetQueue(GameObject prefab)
    {
        Queue<GameObject> queue;

        if (!pools.TryGetValue(prefab, out queue))
        {
            queue = new Queue<GameObject>();
            pools.Add(prefab, queue);
        }

        return queue;
    }

    GameObject CreateNew(GameObject prefab)
    {
        GameObject obj = Instantiate(prefab, transform);
        PooledObject pooled = obj.AddComponent<PooledObject>();
        pooled.prefab = prefab;
        return obj;
    }

    public GameObject Spawn(GameObject prefab, Vector3 position, Quaternion rotation)
    {
        Queue<GameObject> queue = GetQueue(prefab);
        GameObject obj = null;

        while (obj == null && queue.Count > 0)
        {
            obj = queue.Dequeue();
        }

        if (obj == null)
        {
            obj = CreateNew(prefab);
        }

        obj.transform.SetPositionAndRotation(position, rotation);
        obj.SetActive(true);

        IPoolable[] poolables = obj.GetComponents<IPoolable>();

        for (int i = 0; i < poolables.Length; i++)
        {
            poolables[i].OnSpawned();
        }

        return obj;
    }

    public void Despawn(GameObject obj)
    {
        PooledObject pooled = obj.GetComponent<PooledObject>();

        if (pooled == null)
        {
            Destroy(obj);
            return;
        }

        if (!obj.activeSelf)
        {
            return;
        }

        obj.SetActive(false);
        GetQueue(pooled.prefab).Enqueue(obj);
    }
}
