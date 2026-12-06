using UnityEngine;

public class WorldHealthBar : MonoBehaviour
{
    public Damageable damageable;
    public Collider2D body;
    public SpriteRenderer back;
    public SpriteRenderer fill;
    public float width = 1.2f;
    public float height = 0.12f;
    public float yOffset = 0.35f;
    public float showTime = 3f;
    public float fadeTime = 0.5f;

    float timer;
    float lastHealth = -1f;

    void OnEnable()
    {
        timer = 0f;
        lastHealth = -1f;
        SetAlpha(0f);
    }

    void LateUpdate()
    {
        if (damageable == null || body == null || !damageable.alive)
        {
            SetAlpha(0f);
            return;
        }

        if (lastHealth < 0f)
        {
            lastHealth = damageable.health;
        }

        if (damageable.health < lastHealth - 0.001f)
        {
            timer = showTime;
        }

        lastHealth = damageable.health;

        float frac = Mathf.Clamp01(damageable.health / Mathf.Max(damageable.maxHealth, 0.01f));
        Bounds b = body.bounds;
        transform.position = new Vector3(b.center.x, b.max.y + yOffset, 0f);
        transform.rotation = Quaternion.identity;

        timer -= Time.deltaTime;
        SetAlpha(frac >= 1f ? 0f : Mathf.Clamp01(timer / fadeTime));

        back.transform.localScale = new Vector3(width, height, 1f);
        fill.transform.localScale = new Vector3(width * frac, height * 0.7f, 1f);
        fill.transform.localPosition = new Vector3(-width * (1f - frac) * 0.5f, 0f, 0f);
    }

    void SetAlpha(float a)
    {
        if (back != null)
        {
            back.color = new Color(0f, 0f, 0f, 0.6f * a);
        }

        if (fill != null)
        {
            fill.color = new Color(0.9f, 0.25f, 0.25f, a);
        }
    }
}
