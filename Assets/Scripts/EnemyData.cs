using UnityEngine;

public enum MoveMode { Ground, Flying, Hybrid }
public enum HybridRule { PlayerAbove, Timer }
public enum AnimMode { None, Animator, Frames }
public enum EnemyAttackKind { Melee, Projectile, Dash, Explode, Summon }

[System.Serializable]
public class EnemyAnim
{
    public AnimMode mode = AnimMode.None;
    public string stateName = "";
    public float fade = 0.05f;
    public Sprite[] frames;
    public float fps = 10f;
    public bool loop = true;
}

[System.Serializable]
public class EnemyAnims
{
    public EnemyAnim idle = new();
    public EnemyAnim move = new();
    public EnemyAnim airIdle = new();
    public EnemyAnim airMove = new();
    public EnemyAnim jump = new();
    public EnemyAnim fall = new();
    public EnemyAnim hurt = new();
    public EnemyAnim death = new();

    public string speedParam = "";
    public string groundedParam = "";
    public string airborneParam = "";
}

[System.Serializable]
public class EnemySenses
{
    public float range = 10f;
    public float loseRange = 14f;
    public bool requireSight = true;
    public LayerMask sightLayer;
    public float memoryTime = 2f;
    public bool aggroOnHit = true;
    public float hitMemory = 4f;
}

[System.Serializable]
public class EnemyBehaviour
{
    public Vector2 idleTime = new(1f, 3f);
    public bool wander = true;
    public Vector2 wanderTime = new(1.5f, 3.5f);
    public float wanderRadius = 5f;
    public float leashRadius = 8f;
    public float stopDistance = 1f;
    public float retreatDistance;
    public float hoverHeight = 3f;
    public float strafeRadius;
    public float strafeSpeed = 1.5f;
}

[System.Serializable]
public class EnemyGround
{
    public float walkSpeed = 2f;
    public float runSpeed = 4f;
    public float acceleration = 30f;
    public float airControl = 0.3f;
    public float maxFallSpeed = 25f;
    public bool avoidEdges = true;
    public float edgeCheckDistance = 0.4f;
    public float edgeCheckDepth = 1.2f;
    public float wallCheckDistance = 0.3f;
    public bool canJump;
    public float jumpVelocity = 12f;
    public float jumpCooldown = 1f;
    public float jumpIfTargetAbove = 2f;
    public float jumpHorizontalRange = 4f;
    public bool hopper;
    public float hopVelocity = 10f;
    public Vector2 hopInterval = new(0.6f, 1.2f);
}

[System.Serializable]
public class EnemyFlight
{
    public float flySpeed = 3f;
    public float chaseSpeed = 5f;
    public float acceleration = 12f;
    public float arriveRadius = 1.5f;
    public float bobAmount = 0.3f;
    public float bobSpeed = 2f;
    public float avoidRadius = 0.4f;
    public float avoidDistance = 1.5f;
    public float avoidForce = 6f;
}

[System.Serializable]
public class EnemyHybrid
{
    public HybridRule rule = HybridRule.PlayerAbove;
    public float flyAboveThreshold = 2f;
    public Vector2 switchTime = new(3f, 6f);
    public float switchCooldown = 1.5f;
    public bool idleFlying;
    public float takeOffVelocity = 8f;
}

[System.Serializable]
public class EnemyAttack
{
    public string attackName = "Attack";
    public EnemyAttackKind kind = EnemyAttackKind.Melee;

    public float weight = 1f;
    public float minRange;
    public float maxRange = 2f;
    public float cooldown = 2f;
    public bool needsSight;
    public bool groundOnly;
    public bool airOnly;
    public bool chainOnly;
    public int chainTo = -1;
    public float chainChance = 1f;

    public float windup = 0.4f;
    public float active = 0.15f;
    public float recovery = 0.5f;
    public bool superArmor;
    public bool faceTarget = true;
    public bool trackWindup;

    public float damage = 1f;
    public Vector2 hitOffset = new(1f, 0f);
    public Vector2 hitSize = new(1.5f, 1f);
    public Vector2 knockback = new(6f, 3f);
    public float stun = 0.3f;
    public float hitstop = 0.05f;
    public float shake = 0.4f;

    public float dashSpeed = 12f;
    public float dashLaunchUp;
    public bool dashAimed;
    public bool stopOnHit = true;

    public GameObject projectilePrefab;
    public int projectileCount = 1;
    public float spread;
    public bool aimAtTarget = true;
    public float aimAngle;
    public float leadTarget;
    public Vector2 muzzleOffset = new(0.6f, 0f);
    public float projectileSpeed = 10f;
    public float projectileLife = 3f;
    public float projectileGravity;
    public int projectileBounces;
    public Vector2 projectileSize = new(0.4f, 0.4f);
    public Color projectileColor = new(1f, 0.3f, 0.3f, 1f);
    public int shots = 1;
    public float shotInterval = 0.2f;

    // NEW: exploding projectiles (radius > 0) and the Explode attack kind
    public float explosionRadius;
    public bool suicide;

    // NEW: Summon kind
    public GameObject summonPrefab;
    public int summonCount = 2;

    public EnemyAnim windupAnim = new();
    public EnemyAnim activeAnim = new();
    public EnemyAnim recoveryAnim = new();
}

[System.Serializable]
public class DropEntry
{
    public ItemData item;
    public Vector2Int amount = new(1, 1);
    [Range(0f, 1f)] public float chance = 1f;
}

[CreateAssetMenu(menuName = "Scriptable Objects/Enemy")]
public class EnemyData : ScriptableObject
{
    [Header("Identity")]
    public string displayName = "Enemy";
    public Sprite sprite;                 // drop your art here (overrides the prefab sprite on spawn)
    public Color tint = Color.white;      // used by the prefab builder
    public Vector2 bodySize = new(1f, 1f);

    [Header("Stats")]
    public float maxHealth = 6f;
    public float knockbackMult = 1f;
    public bool stompable = true;
    public bool isBoss;
    public EnemyData phaseTwo;
    [Range(0f, 1f)] public float phaseTwoThreshold = 0.5f;

    [Header("Loot")]
    public DropEntry[] drops = new DropEntry[0];

    [Header("Behaviour")]
    public MoveMode mode = MoveMode.Ground;
    public bool stationary;
    public bool artFacesRight = true;
    public bool interruptible = true;
    public float hurtDrag = 10f;
    public float spawnAttackDelay = 1f;
    public float attackGap = 0.2f;
    public float deathLinger;
    public bool gravityOnDeath = true;
    public float deathGravity = 3f;

    public float contactDamage;
    public Vector2 contactKnockback = new(6f, 4f);
    public float contactInterval = 0.8f;

    public EnemySenses senses = new();
    public EnemyBehaviour behaviour = new();
    public EnemyGround ground = new();
    public EnemyFlight flight = new();
    public EnemyHybrid hybrid = new();
    public EnemyAnims anims = new();
    public EnemyAttack[] attacks = new EnemyAttack[0];
}
