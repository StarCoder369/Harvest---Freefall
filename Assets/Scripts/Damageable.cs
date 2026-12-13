using UnityEngine;

public struct HitInfo
{
    public float damage;
    public Vector2 knockback;
    public float stun;
    public Vector2 origin;
}

public class Damageable : MonoBehaviour, IPoolable
{
    public float maxHealth = 6f;
    public bool stompable = true;
    public Rigidbody2D rb;
    public SpriteRenderer sprite;
    public Color flashColor = Color.white;
    public Color telegraphColor = new(1f, 0.55f, 0.55f, 1f);
    public float flashTime = 0.09f;
    public float popScale = 1.3f;
    public float popRecover = 14f;
    public float deathDelay = 0.12f;
    public float knockbackMult = 1f;

    public bool despawnWhenBehind = true;
    public float despawnAbovePlayer = 18f;

    public bool alive = true;
    public bool telegraph;
    public float health;
    public float stunTimer;

    public System.Action<HitInfo> HitTaken;
    public System.Action Died;

    static Transform playerTransform;

    Color baseColor;
    Vector3 baseScale;
    float flashTimer;
    float deathTimer;

    void Awake()
    {
        health = maxHealth;

        if (sprite != null)
        {
            baseColor = sprite.color;
            baseScale = sprite.transform.localScale;
        }
    }

    public void OnSpawned()
    {
        alive = true;
        telegraph = false;
        health = maxHealth;
        stunTimer = 0f;
        flashTimer = 0f;
        deathTimer = 0f;

        WorldHealthBar healthBar = GetComponentInChildren<WorldHealthBar>(true);

        if (!healthBar.gameObject.activeSelf)
        {
            healthBar.gameObject.SetActive(true);
        }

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
                Despawn();
                return;
            }
        }
        else if (despawnWhenBehind && IsBehindPlayer())
        {
            Despawn();
            return;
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
        else if (telegraph)
        {
            sprite.color = telegraphColor;
        }
        else
        {
            sprite.color = baseColor;
        }

        float t = 1f - Mathf.Exp(-popRecover * dt);
        sprite.transform.localScale = Vector3.Lerp(sprite.transform.localScale, baseScale, t);
    }

    bool IsBehindPlayer()
    {
        if (playerTransform == null)
        {
            PlayerController found = FindFirstObjectByType<PlayerController>();

            if (found == null)
            {
                return false;
            }

            playerTransform = found.transform;
        }

        return transform.position.y > playerTransform.position.y + despawnAbovePlayer;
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

        bool killed = health <= 0f;

        if (killed)
        {
            alive = false;
            deathTimer = deathDelay;
            flashTimer = Mathf.Max(flashTime, deathDelay);
        }

        HitTaken?.Invoke(hit);

        if (killed)
        {
            Died?.Invoke();
        }

        return killed;
    }

    public void Despawn()
    {
        PoolManager.Instance.Despawn(gameObject);
    }
}
