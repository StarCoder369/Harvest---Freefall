using System.Collections.Generic;
using UnityEngine;

public class Projectile : MonoBehaviour, IPoolable
{
    public Rigidbody2D rb;
    public SpriteRenderer sprite;
    public BoxCollider2D box;
    public LayerMask gndLayer;
    public Color reflectColor = new(0.4f, 1f, 1f, 1f);

    float damage;
    float speed;
    float timer;
    float knock;
    float knockUp;
    float stun;
    float hitstop;
    float shake;
    float gravity;
    float bounceGuard;
    float explodeRadius;
    int pierce;
    int bounces;
    bool done;
    bool hostile;
    bool reflected;
    Vector2 dir;
    Vector2 size;
    List<Damageable> hitList = new();

    static Collider2D[] blast = new Collider2D[32];
    static ContactFilter2D blastFilter;
    static bool filterReady;

    public bool IsHostile
    {
        get
        {
            return hostile;
        }
    }

    public bool Reflected
    {
        get
        {
            return reflected;
        }
    }

    public void OnSpawned()
    {
        done = false;
        hostile = false;
        reflected = false;
        gravity = 0f;
        bounceGuard = 0f;
        explodeRadius = 0f;
        hitList.Clear();
    }

    public void Launch(AttackData a, Vector2 direction, float charge)
    {
        damage = a.damage * Mathf.Lerp(1f, a.chargeDamageMult, charge);
        knock = a.knockback * Mathf.Lerp(1f, a.chargeKnockMult, charge);
        timer = a.projectileLife * Mathf.Lerp(1f, a.chargeRangeMult, charge);
        speed = a.projectileSpeed;
        knockUp = a.knockUp;
        stun = a.stun;
        hitstop = a.hitstop;
        shake = a.shake;
        pierce = a.pierce;
        bounces = a.bounces;
        hostile = false;

        Begin(direction, a.projectileSize, a.projectileColor);
    }

    public void LaunchHostile(EnemyAttack a, Vector2 direction)
    {
        damage = a.damage;
        knock = a.knockback.x;
        knockUp = a.knockback.y;
        timer = a.projectileLife;
        speed = a.projectileSpeed;
        stun = a.stun;
        hitstop = a.hitstop;
        shake = a.shake;
        gravity = a.projectileGravity;
        pierce = 0;
        bounces = a.projectileBounces;
        explodeRadius = a.explosionRadius;
        hostile = true;

        Begin(direction, a.projectileSize, a.projectileColor);
    }

    // Called by the player's melee deflect. Turns an enemy projectile into a player projectile.
    public void Reflect(Vector2 newDir, float damageMult, float speedMult)
    {
        hostile = false;
        reflected = true;
        damage *= damageMult;
        knock = Mathf.Max(knock, 6f);
        speed = Mathf.Max(speed, 8f) * speedMult;
        timer = Mathf.Max(timer, 1.5f);
        gravity = 0f;
        pierce = 0;
        bounceGuard = 0f;
        hitList.Clear();
        dir = newDir.normalized;
        sprite.color = reflectColor;
        rb.linearVelocity = dir * speed;
    }

    void Begin(Vector2 direction, Vector2 newSize, Color color)
    {
        dir = direction.normalized;
        size = newSize;

        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;

        transform.localScale = new Vector3(size.x, size.y, 1f);
        transform.rotation = Quaternion.Euler(0f, 0f, angle);
        sprite.color = color;

        rb.position = transform.position;
        rb.rotation = angle;
        rb.linearVelocity = dir * speed;
    }

    void FixedUpdate()
    {
        if (done)
        {
            return;
        }

        timer -= Time.fixedDeltaTime;

        if (timer <= 0f)
        {
            Finish();
            return;
        }

        if (gravity != 0f)
        {
            Vector2 v = dir * speed;
            v.y -= gravity * Time.fixedDeltaTime;
            speed = Mathf.Max(v.magnitude, 0.01f);
            dir = v / speed;
        }

        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;

        if (bounceGuard > 0f)
        {
            bounceGuard -= Time.fixedDeltaTime;
        }
        else
        {
            float step = speed * Time.fixedDeltaTime;
            Vector2 castSize = new(size.x * box.size.x, size.y * box.size.y);
            RaycastHit2D hit = Physics2D.BoxCast(rb.position, castSize, angle, dir, step, gndLayer);

            if (hit.collider != null)
            {
                if (bounces <= 0)
                {
                    Finish();
                    return;
                }

                bounces--;
                dir = Vector2.Reflect(dir, hit.normal);
                rb.position = hit.centroid + hit.normal * 0.05f;
                bounceGuard = 0.03f;
                angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            }
        }

        rb.rotation = angle;
        rb.linearVelocity = dir * speed;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (done)
        {
            return;
        }

        if (hostile)
        {
            HitPlayer(other);
            return;
        }

        Damageable target = other.GetComponentInParent<Damageable>();

        if (target == null || !target.alive || hitList.Contains(target))
        {
            return;
        }

        hitList.Add(target);

        HitInfo hit = new();
        hit.damage = damage;
        hit.knockback = dir * knock + Vector2.up * knockUp;
        hit.stun = stun;
        hit.origin = rb.position;

        bool killed = target.TakeHit(hit);
        GameFeel.Impact(hitstop + (killed ? 0.04f : 0f), shake + (killed ? 0.3f : 0f));

        if (pierce <= 0)
        {
            Finish();
        }
        else
        {
            pierce--;
        }
    }

    void HitPlayer(Collider2D other)
    {
        if (other.GetComponentInParent<PlayerController>() == null)
        {
            return;
        }

        if (explodeRadius > 0f)
        {
            Finish();
            return;
        }

        float side = dir.x >= 0f ? 1f : -1f;

        EnemyHit hit = new();
        hit.damage = damage;
        hit.knockback = new Vector2(knock * side, knockUp);
        hit.stun = stun;
        hit.origin = rb.position;

        IHittable hittable = other.GetComponentInParent<IHittable>();

        if (hittable != null)
        {
            hittable.HitByEnemy(hit);
        }

        Enemy.PlayerHit?.Invoke(hit);
        GameFeel.Impact(hitstop, shake);
        Finish();
    }

    void Explode()
    {
        if (explodeRadius <= 0f)
        {
            return;
        }

        if (!filterReady)
        {
            blastFilter = ContactFilter2D.noFilter;

            filterReady = true;
        }

        Vector2 pos = rb.position;
        Fx.Explosion(pos, explodeRadius, sprite.color);

        int count = Physics2D.OverlapCircle(pos, explodeRadius, blastFilter, blast);
        bool hitPlayer = false;
        hitList.Clear();

        for (int i = 0; i < count; i++)
        {
            Collider2D c = blast[i];
            float side = c.bounds.center.x >= pos.x ? 1f : -1f;

            if (hostile)
            {
                if (hitPlayer)
                {
                    continue;
                }

                IHittable h = c.GetComponentInParent<IHittable>();

                if (h == null)
                {
                    continue;
                }

                hitPlayer = true;

                EnemyHit hit = new();
                hit.damage = damage;
                hit.knockback = new Vector2(Mathf.Max(knock, 6f) * side, Mathf.Max(knockUp, 5f));
                hit.stun = Mathf.Max(stun, 0.25f);
                hit.origin = pos;

                h.HitByEnemy(hit);
                Enemy.PlayerHit?.Invoke(hit);
            }
            else
            {
                Damageable t = c.GetComponentInParent<Damageable>();

                if (t == null || !t.alive || hitList.Contains(t))
                {
                    continue;
                }

                hitList.Add(t);

                HitInfo hi = new();
                hi.damage = damage;
                hi.knockback = new Vector2(side * knock, 4f);
                hi.stun = stun;
                hi.origin = pos;
                t.TakeHit(hi);
            }
        }

        GameFeel.Impact(hitstop, shake);
    }

    void Finish()
    {
        done = true;
        Explode();
        PoolManager.Instance.Despawn(gameObject);
    }
}
