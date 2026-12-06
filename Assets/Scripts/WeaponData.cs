using UnityEngine;

public enum AttackKind
{
    Melee,
    Projectile
}

public enum WeaponSlot
{
    Melee,
    Ranged
}

[System.Serializable]
public class AttackData
{
    public string attackName = "Attack";
    public AttackKind kind = AttackKind.Melee;
    public bool aimed;

    public float damage = 1f;
    public float windup = 0.04f;
    public float active = 0.08f;
    public float recovery = 0.15f;
    public float chainTime = 0.15f;

    public Vector2 hitSize = new(1.2f, 1f);
    public float hitOffset = 1f;

    public float knockback = 5f;
    public float knockUp = 1f;
    public float stun = 0.2f;
    public float hitstop = 0.04f;
    public float shake = 0.3f;

    public float lunge;
    public float recoil;
    public float pogo;
    public float moveMult = 0.5f;
    public float fallMult = 0.3f;
    public float jumpMult = 0.4f;

    public GameObject projectilePrefab;
    public Vector2 projectileSize = new(0.5f, 0.2f);
    public Color projectileColor = Color.white;
    public float projectileSpeed = 30f;
    public float projectileLife = 0.8f;
    public int projectileCount = 1;
    public float spread;
    public float jitter;
    public int pierce;
    public int bounces;
    public float muzzleDistance = 0.8f;

    public float chargeTime = 0.6f;
    public float slowScale = 1f;
    public float slowMaxTime = 1f;
    public float chargeDamageMult = 1f;
    public float chargeRangeMult = 1f;
    public float chargeKnockMult = 1f;
}

[CreateAssetMenu(menuName = "Scriptable Objects/Weapon")]
public class WeaponData : ScriptableObject
{
    public string weaponName = "Weapon";
    public WeaponSlot slot;
    public Color fxColor = new(1f, 1f, 1f, 0.5f);
    public float holdThreshold = 0.18f;
    public float comboResetTime = 0.45f;

    public AttackData[] groundCombo;
    public AttackData[] airCombo;

    public bool hasGroundHold;
    public AttackData groundHold = new();

    public bool hasAirHold;
    public AttackData airHold = new();

    [Header("Shop")]
    public Sprite icon;
    [TextArea] public string description;
    public int tier = 1;
    public ItemCost[] recipe; // leave empty = not sold in the shop
}
