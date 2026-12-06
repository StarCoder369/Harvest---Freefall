using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerConsumables : MonoBehaviour
{
    public PlayerController pc;
    public PlayerCombat combat;
    public float useCooldown = 0.4f;
    public Key useKey = Key.Q;

    float timer;

    void Update()
    {
        timer -= Time.deltaTime;

        Keyboard kb = Keyboard.current;

        if (kb != null && kb[useKey].wasPressedThisFrame)
        {
            Use();
        }
    }

    public void Use()
    {
        PlayerInventory inv = PlayerInventory.Instance;

        if (inv == null || inv.consumable == null || timer > 0f || pc.dead)
        {
            return;
        }

        ItemData item = inv.consumable;

        if (inv.Count(item) <= 0)
        {
            return;
        }

        if (item.effect == ConsumableEffect.Heal)
        {
            if (pc.health >= pc.maxHealth)
            {
                return;
            }

            pc.Heal(item.healAmount);
            inv.Remove(item, 1);
            Fx.Explosion(pc.rb.position, 1.6f, new Color(0.4f, 1f, 0.8f));
        }
        else if (item.effect == ConsumableEffect.Grenade && item.throwPrefab != null)
        {
            Throw(item);
            inv.Remove(item, 1);
        }
        else
        {
            return;
        }

        timer = useCooldown;
    }

    void Throw(ItemData item)
    {
        Camera cam = combat.cam != null ? combat.cam : Camera.main;
        Vector2 screen = Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
        Vector3 world = cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, Mathf.Abs(cam.transform.position.z)));

        Vector2 origin = pc.rb.position + Vector2.up * 0.3f;
        Vector2 d = (Vector2)world - origin;
        float t = Mathf.Clamp(d.magnitude / Mathf.Max(item.throwSpeed, 1f), 0.25f, 1.1f);
        Vector2 g = Physics2D.gravity * ThrownCore.GravityScale;
        Vector2 v = (d - 0.5f * g * t * t) / t;

        GameObject obj = PoolManager.Instance.Spawn(item.throwPrefab, origin, Quaternion.identity);
        obj.GetComponent<ThrownCore>().Throw(item, v, pc.GetComponentInChildren<Collider2D>());
    }
}
