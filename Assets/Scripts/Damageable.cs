using UnityEngine;

public struct HitInfo
{
    public float damage;
    public Vector2 knockback;
    public float stun;
    public Vector2 origin;
}

public class Damageable : MonoBehaviour
{
    public float maxHealth = 6f;
    public bool stompable = true;
    public Rigidbody2D rb;
    public SpriteRenderer sprite;
    public Color flashColor = Color.white;
    public float flashTime = 0.09f;
    public float popScale = 1.3f;
    public float popRecover = 14f;
    public float deathDelay = 0.12f;
    public float knockbackMult = 1f;

    public bool alive = true;
    public float health;
    public float stunTimer;

    Color baseColor;
    Vector3 baseScale;
    Vector3 homePos;
    float flashTimer;
    float deathTimer;

    void Awake()
    {
        health = maxHealth;
        homePos = transform.localPosition;

        if (sprite != null)
        {
            baseColor = sprite.color;
            baseScale = sprite.transform.localScale;
        }
    }

    void Update()
    {
        float dt = Time.deltaTime;

        if (stunTimer > 0f)
        {
            stunTimer -= dt;
        }

        if (!alive)
        {
            deathTimer -= dt;

            if (deathTimer <= 0f)
            {
                gameObject.SetActive(false);
            }
        }

        if (sprite == null)
        {
            return;
        }

        if (flashTimer > 0f)
        {
            flashTimer -= dt;
            sprite.color = flashColor;
        }
        else
        {
            sprite.color = baseColor;
        }

        float t = 1f - Mathf.Exp(-popRecover * dt);
        sprite.transform.localScale = Vector3.Lerp(sprite.transform.localScale, baseScale, t);
    }

    public bool TakeHit(HitInfo hit)
    {
        if (!alive)
        {
            return false;
        }

        health -= hit.damage;
        flashTimer = flashTime;
        stunTimer = Mathf.Max(stunTimer, hit.stun);

        if (sprite != null)
        {
            sprite.transform.localScale = baseScale * popScale;
        }

        if (rb != null)
        {
            rb.linearVelocity = hit.knockback * knockbackMult;
        }

        if (health <= 0f)
        {
            alive = false;
            deathTimer = deathDelay;
            flashTimer = Mathf.Max(flashTime, deathDelay);
            return true;
        }

        return false;
    }

    public void Revive()
    {
        gameObject.SetActive(true);

        alive = true;
        health = maxHealth;
        stunTimer = 0f;
        flashTimer = 0f;
        deathTimer = 0f;
        transform.localPosition = homePos;

        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
        }

        if (sprite != null)
        {
            sprite.color = baseColor;
            sprite.transform.localScale = baseScale;
        }
    }
}
