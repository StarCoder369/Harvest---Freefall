using System.Collections.Generic;
using UnityEngine;

public class ThrownCore : MonoBehaviour, IPoolable
{
    public const float GravityScale = 2f;

    public Rigidbody2D rb;
    public LayerMask enemyLayer;

    public GameObject coreExplosion;

    ItemData item;
    float fuse;
    float armed;
    bool done;

    static List<Damageable> hitSet = new();

    public void OnSpawned()
    {
        done = false;
    }

    public void Throw(ItemData data, Vector2 velocity, Collider2D ignore)
    {
        item = data;
        fuse = data.fuse;
        armed = 0.06f;
        done = false;
        rb.linearVelocity = velocity;
        rb.angularVelocity = 360f;

        Collider2D mine = GetComponent<Collider2D>();

        if (ignore != null && mine != null)
        {
            Physics2D.IgnoreCollision(mine, ignore);
        }
    }

    void Update()
    {
        if (done)
        {
            return;
        }

        fuse -= Time.deltaTime;
        armed -= Time.deltaTime;

        if (fuse <= 0f)
        {
            Explode();
        }
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        if (!done && armed <= 0f)
        {
            Explode();
        }
    }

    void Explode()
    {
        done = true;

        Vector2 pos = rb.position;
        Fx.Explosion(coreExplosion, transform.position, destroyTime: 5f);

        Collider2D[] cols = Physics2D.OverlapCircleAll(pos, item.radius, enemyLayer);
        hitSet.Clear();

        foreach (Collider2D c in cols)
        {
            Damageable d = c.GetComponentInParent<Damageable>();

            if (d == null || !d.alive || hitSet.Contains(d))
            {
                continue;
            }

            hitSet.Add(d);

            Vector2 away = ((Vector2)c.bounds.center - pos);
            Vector2 dir = away.sqrMagnitude < 0.01f ? Vector2.up : away.normalized;

            HitInfo hit = new();
            hit.damage = item.damage;
            hit.knockback = dir * item.knockback + Vector2.up * 4f;
            hit.stun = 0.5f;
            hit.origin = pos;
            d.TakeHit(hit);
        }

        GameFeel.Impact(0.08f, 1f);
        PoolManager.Instance.Despawn(gameObject);
    }
}
