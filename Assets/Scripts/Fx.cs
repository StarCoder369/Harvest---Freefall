using UnityEngine;

public static class Fx
{
    static Sprite circle;

    public static Sprite Circle
    {
        get
        {
            if (circle != null)
            {
                return circle;
            }

            int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            float r = size * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(
                        new Vector2(x + 0.5f, y + 0.5f),
                        new Vector2(r, r)
                    ) / r;

                    tex.SetPixel(x, y,
                        new Color(1f, 1f, 1f, Mathf.Clamp01((1f - d) * 6f)));
                }
            }

            tex.Apply();
            circle = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);

            return circle;
        }
    }

    public static void Explosion(Vector2 pos, float radius, Color color)
    {
        GameObject go = new GameObject("ExplosionFx");
        go.transform.position = pos;
        go.AddComponent<ExplosionFx>().Init(radius, color);
    }

    public static GameObject Explosion(GameObject prefab, Vector2 pos, float radius = 1f, float destroyTime = 3f)
    {
        if (prefab == null)
        {
            return null;
        }

        GameObject go = Object.Instantiate(prefab, pos, Quaternion.identity);
        go.transform.localScale *= radius;

        go.AddComponent<ObjectExplosionFx>().Init(destroyTime);

        return go;
    }
}

public class ExplosionFx : MonoBehaviour
{
    SpriteRenderer sr;
    float t;
    float life = 0.3f;
    float radius;
    Color color;

    public void Init(float r, Color c)
    {
        radius = r;
        color = c;

        sr = gameObject.AddComponent<SpriteRenderer>();
        sr.sprite = Fx.Circle;
        sr.sortingOrder = 50;

        Apply(0f);
    }

    void Update()
    {
        t += Time.unscaledDeltaTime;

        if (t >= life)
        {
            Destroy(gameObject);
            return;
        }

        Apply(t / life);
    }

    void Apply(float k)
    {
        float s = Mathf.Lerp(
            0.3f,
            1f,
            1f - (1f - k) * (1f - k)
        ) * radius * 2f;

        transform.localScale = new Vector3(s, s, 1f);

        Color c = color;
        c.a = (1f - k) * 0.7f;
        sr.color = c;
    }
}


public class ObjectExplosionFx : MonoBehaviour
{
    float time;
    float life = 3f;

    public void Init(float destroyTime)
    {
        life = destroyTime;
    }

    void Update()
    {
        time += Time.deltaTime;

        if (time >= life)
        {
            Destroy(gameObject);
            return;
        }
    }

}