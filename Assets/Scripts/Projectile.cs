using System.Collections.Generic;
using UnityEngine;

public class Projectile : MonoBehaviour, IPoolable
{
    public Rigidbody2D rb;
    public SpriteRenderer sprite;
    public BoxCollider2D box;
    public LayerMask gndLayer;

    float damage;
    float speed;
    float timer;
    float knock;
    float knockUp;
    float stun;
    float hitstop;
    float shake;
    float bounceGuard;
    int pierce;
    int bounces;
    bool done;
    Vector2 dir;
    Vector2 size;
    List<Damageable> hitList = new();

    public void OnSpawned()
    {
        done = false;
        bounceGuard = 0f;
        hitList.Clear();
    }

    public void Launch(AttackData a, Vector2 direction, float charge)
    {
        dir = direction.normalized;
        size = a.projectileSize;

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

        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;

        transform.localScale = new Vector3(size.x, size.y, 1f);
        transform.rotation = Quaternion.Euler(0f, 0f, angle);
        sprite.color = a.projectileColor;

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

    void Finish()
    {
        done = true;
        PoolManager.Instance.Despawn(gameObject);
    }
}
