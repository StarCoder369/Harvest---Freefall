using UnityEngine;

public interface IHittable
{
    void HitByEnemy(EnemyHit hit);
}

public struct EnemyHit
{
    public float damage;
    public Vector2 knockback;
    public float stun;
    public Vector2 origin;
    public Enemy source;
}

public enum EnemyState
{
    Idle,
    Wander,
    Chase,
    Attack,
    Hurt,
    Dead
}

public enum AttackPhase
{
    Windup,
    Active,
    Recovery
}

public class Enemy : MonoBehaviour, IPoolable
{
    public static System.Action<EnemyHit> PlayerHit;
    public static System.Action<Enemy> Killed;

    public Damageable damageable;
    public Animator animator;
    public Collider2D bodyCol;
    public Transform target;
    public LayerMask playerLayer;
    public LayerMask groundLayer;

    // All tuning now lives in this asset
    public EnemyData data;

    EnemyData cfg;

    public EnemyData Data
    {
        get
        {
            return cfg;
        }
    }

    public bool suicided;

    MoveMode mode => cfg.mode;
    bool stationary => cfg.stationary;
    bool artFacesRight => cfg.artFacesRight;
    bool interruptible => cfg.interruptible;
    float hurtDrag => cfg.hurtDrag;
    float spawnAttackDelay => cfg.spawnAttackDelay;
    float attackGap => cfg.attackGap;
    float deathLinger => cfg.deathLinger;
    bool gravityOnDeath => cfg.gravityOnDeath;
    float deathGravity => cfg.deathGravity;
    float contactDamage => cfg.contactDamage;
    Vector2 contactKnockback => cfg.contactKnockback;
    float contactInterval => cfg.contactInterval;
    EnemySenses senses => cfg.senses;
    EnemyBehaviour behaviour => cfg.behaviour;
    EnemyGround ground => cfg.ground;
    EnemyFlight flight => cfg.flight;
    EnemyHybrid hybrid => cfg.hybrid;
    EnemyAnims anims => cfg.anims;
    EnemyAttack[] attacks => cfg.attacks;

    public EnemyState state;
    public bool aware;
    public bool grounded;
    public bool airborne;
    public float facing = 1f;

    Rigidbody2D rb;
    float baseGravity;
    Vector2 home;
    bool homeSet;
    float stateTimer;
    float senseTimer;
    bool sightClear;
    bool seenLast;
    float awareTimer;
    float attackThinkTimer;
    float globalCooldown;
    float[] cooldowns;
    float contactTimer;
    float hopTimer;
    float jumpTimer;
    float hybridTimer;

    float moveDir;
    float moveSpeed;
    bool wantJump;
    bool blocked;
    bool intentMoving;
    bool airSeek;
    Vector2 airGoal;
    float airSpeed;
    float wanderDir;
    Vector2 wanderGoal;
    float strafePhase;

    EnemyAttack cur;
    AttackPhase phase;
    float attackTimer;
    float activeTime;
    int shotsFired;
    bool hitDone;
    float attackFacing = 1f;
    Vector2 dashVel;

    EnemyAnim curAnim;
    float frameTimer;

    static Transform playerTf;
    static Rigidbody2D playerRb;

    Transform Target
    {
        get
        {
            if (target != null)
            {
                return target;
            }

            if (playerTf == null)
            {
                PlayerController found = FindFirstObjectByType<PlayerController>();

                if (found != null)
                {
                    playerTf = found.transform;
                    playerRb = found.rb;
                }
            }

            return playerTf;
        }
    }

    Rigidbody2D TargetBody
    {
        get
        {
            if (target != null)
            {
                return target.GetComponent<Rigidbody2D>();
            }

            return playerRb;
        }
    }

    bool HasTarget
    {
        get
        {
            return Target != null;
        }
    }

    void Awake()
    {
        cfg = data;

        if (damageable == null)
        {
            damageable = GetComponent<Damageable>();
        }

        rb = damageable.rb;

        if (rb == null)
        {
            rb = GetComponent<Rigidbody2D>();
        }

        if (bodyCol == null)
        {
            bodyCol = GetComponentInChildren<Collider2D>();
        }

        baseGravity = rb.gravityScale;

        if (mode == MoveMode.Hybrid && baseGravity <= 0f)
        {
            baseGravity = deathGravity;
        }

        cooldowns = new float[attacks.Length];

        if (deathLinger > 0f)
        {
            damageable.deathDelay = deathLinger;
        }
    }

    void OnEnable()
    {
        damageable.HitTaken += OnHit;
        damageable.Died += OnDeath;
    }

    void OnDisable()
    {
        if (damageable != null)
        {
            damageable.HitTaken -= OnHit;
            damageable.Died -= OnDeath;
        }
    }

    void ApplyData(EnemyData d, bool fullHealth)
    {
        cfg = d;
        damageable.maxHealth = d.maxHealth;
        damageable.knockbackMult = d.knockbackMult;
        damageable.stompable = d.stompable;

        if (fullHealth)
        {
            damageable.health = d.maxHealth;
        }

        if (d.sprite != null && damageable.sprite != null)
        {
            damageable.sprite.sprite = d.sprite;
        }

        if (cooldowns == null || cooldowns.Length != d.attacks.Length)
        {
            cooldowns = new float[d.attacks.Length];
        }

        if (d.deathLinger > 0f)
        {
            damageable.deathDelay = d.deathLinger;
        }
    }

    public void OnSpawned()
    {
        suicided = false;
        ApplyData(data, true);

        state = EnemyState.Idle;
        stateTimer = Random.Range(behaviour.idleTime.x, behaviour.idleTime.y);
        homeSet = false;
        aware = false;
        seenLast = false;
        sightClear = false;
        awareTimer = 0f;
        senseTimer = 0f;
        attackThinkTimer = 0f;
        globalCooldown = spawnAttackDelay;
        contactTimer = 0f;
        hopTimer = 0f;
        jumpTimer = 0f;
        hybridTimer = Random.Range(hybrid.switchTime.x, hybrid.switchTime.y);
        cur = null;
        curAnim = null;
        frameTimer = 0f;
        facing = Random.value < 0.5f ? -1f : 1f;

        for (int i = 0; i < cooldowns.Length; i++)
        {
            cooldowns[i] = 0f;
        }

        ClearMove();

        airborne = mode == MoveMode.Flying || (mode == MoveMode.Hybrid && hybrid.idleFlying);
        rb.gravityScale = airborne ? 0f : baseGravity;

        if (bodyCol != null)
        {
            bodyCol.enabled = true;
        }

        damageable.telegraph = false;
    }

    void Update()
    {
        if (state == EnemyState.Dead)
        {
            UpdateFrames();
            return;
        }

        float dt = Time.deltaTime;

        if (!homeSet)
        {
            home = rb.position;
            homeSet = true;
        }

        UpdateSenses(dt);
        TickCooldowns(dt);
        UpdateHybrid(dt);
        ContactDamage(dt);

        switch (state)
        {
            case EnemyState.Idle:
                ThinkIdle(dt);
                break;
            case EnemyState.Wander:
                ThinkWander(dt);
                break;
            case EnemyState.Chase:
                ThinkChase(dt);
                break;
            case EnemyState.Attack:
                ThinkAttack(dt);
                break;
            case EnemyState.Hurt:
                ThinkHurt();
                break;
        }

        UpdateFacing();
        PlayAnim(PickAnim(), false);
        UpdateAnimParams();
        UpdateFrames();
    }

    void FixedUpdate()
    {
        if (state == EnemyState.Dead)
        {
            return;
        }

        Vector2 vel = rb.linearVelocity;
        float dt = Time.fixedDeltaTime;

        CheckGround(vel);

        if (state == EnemyState.Hurt)
        {
            vel.x = Mathf.MoveTowards(vel.x, 0f, hurtDrag * dt);

            if (airborne)
            {
                vel.y = Mathf.MoveTowards(vel.y, 0f, hurtDrag * dt);
            }

            rb.linearVelocity = vel;
            return;
        }

        bool dashing = state == EnemyState.Attack && cur != null &&
            cur.kind == EnemyAttackKind.Dash && phase == AttackPhase.Active;

        if (dashing)
        {
            if (cur.dashAimed && airborne)
            {
                vel = dashVel;
            }
            else
            {
                vel.x = dashVel.x;
            }
        }
        else if (airborne)
        {
            vel = ApplyAir(vel, dt);
        }
        else
        {
            vel = ApplyGround(vel, dt);
        }

        rb.linearVelocity = vel;
    }

    void ClearMove()
    {
        moveDir = 0f;
        moveSpeed = 0f;
        wantJump = false;
        airSeek = false;
        intentMoving = false;
    }

    void SetState(EnemyState next)
    {
        state = next;

        switch (next)
        {
            case EnemyState.Idle:
                stateTimer = Random.Range(behaviour.idleTime.x, behaviour.idleTime.y);
                break;
            case EnemyState.Wander:
                BeginWander();
                break;
            case EnemyState.Hurt:
                PlayAnim(anims.hurt, true);
                break;
        }
    }

    void UpdateSenses(float dt)
    {
        Transform t = Target;

        if (t == null)
        {
            aware = false;
            return;
        }

        senseTimer -= dt;

        if (senseTimer <= 0f)
        {
            senseTimer = 0.1f;

            Vector2 eye = rb.position;
            Vector2 goal = t.position;
            float dist = Vector2.Distance(eye, goal);

            sightClear = Physics2D.Linecast(eye, goal, senses.sightLayer).collider == null;

            float reach = aware ? senses.loseRange : senses.range;
            bool sees = dist <= reach && (!senses.requireSight || sightClear);

            seenLast = sees;

            if (sees)
            {
                aware = true;
                awareTimer = senses.memoryTime;
            }
        }

        if (aware && !seenLast)
        {
            awareTimer -= dt;

            if (awareTimer <= 0f)
            {
                aware = false;
            }
        }
    }

    void TickCooldowns(float dt)
    {
        globalCooldown -= dt;

        for (int i = 0; i < cooldowns.Length; i++)
        {
            cooldowns[i] -= dt;
        }
    }

    void UpdateHybrid(float dt)
    {
        if (mode != MoveMode.Hybrid)
        {
            return;
        }

        hybridTimer -= dt;

        if (state == EnemyState.Attack || state == EnemyState.Hurt)
        {
            return;
        }

        bool wantAir = airborne;

        if (hybrid.rule == HybridRule.Timer)
        {
            if (hybridTimer <= 0f)
            {
                wantAir = !airborne;
                hybridTimer = Random.Range(hybrid.switchTime.x, hybrid.switchTime.y);
            }
        }
        else if (hybridTimer <= 0f)
        {
            if (aware && HasTarget)
            {
                wantAir = Target.position.y > rb.position.y + hybrid.flyAboveThreshold;
            }
            else
            {
                wantAir = hybrid.idleFlying;
            }
        }

        if (wantAir != airborne)
        {
            SetAirborne(wantAir);
            hybridTimer = Mathf.Max(hybridTimer, hybrid.switchCooldown);
        }
    }

    void SetAirborne(bool air)
    {
        airborne = air;
        rb.gravityScale = air ? 0f : baseGravity;

        if (air)
        {
            Vector2 vel = rb.linearVelocity;
            vel.y = Mathf.Max(vel.y, hybrid.takeOffVelocity);
            rb.linearVelocity = vel;
        }

        if (state == EnemyState.Wander)
        {
            BeginWander();
        }
    }

    void ContactDamage(float dt)
    {
        if (contactDamage <= 0f)
        {
            return;
        }

        contactTimer -= dt;

        if (contactTimer > 0f)
        {
            return;
        }

        Bounds b = bodyCol.bounds;
        Collider2D hit = Physics2D.OverlapBox(b.center, b.size, 0f, playerLayer);

        if (hit == null)
        {
            return;
        }

        contactTimer = contactInterval;

        float side = hit.bounds.center.x >= b.center.x ? 1f : -1f;
        DealHit(hit, contactDamage, new Vector2(contactKnockback.x * side, contactKnockback.y), 0.2f);
        GameFeel.Impact(0.05f, 0.4f);
    }

    void ThinkIdle(float dt)
    {
        ClearMove();
        stateTimer -= dt;

        if (aware)
        {
            SetState(EnemyState.Chase);
            return;
        }

        if (stateTimer <= 0f)
        {
            if (behaviour.wander && !stationary)
            {
                SetState(EnemyState.Wander);
            }
            else
            {
                stateTimer = Random.Range(behaviour.idleTime.x, behaviour.idleTime.y);
            }
        }
    }

    void BeginWander()
    {
        stateTimer = Random.Range(behaviour.wanderTime.x, behaviour.wanderTime.y);
        blocked = false;

        if (airborne)
        {
            wanderGoal = home + Random.insideUnitCircle * behaviour.wanderRadius;
        }
        else
        {
            wanderDir = Random.value < 0.5f ? -1f : 1f;
        }
    }

    void ThinkWander(float dt)
    {
        if (aware)
        {
            SetState(EnemyState.Chase);
            return;
        }

        stateTimer -= dt;

        if (airborne)
        {
            moveDir = 0f;
            airSeek = true;
            airGoal = wanderGoal;
            airSpeed = flight.flySpeed;
            intentMoving = true;

            if (Vector2.Distance(rb.position, wanderGoal) < 0.5f || stateTimer <= 0f)
            {
                SetState(EnemyState.Idle);
            }

            return;
        }

        airSeek = false;

        if (blocked)
        {
            wanderDir = -wanderDir;
            blocked = false;
        }

        if (behaviour.leashRadius > 0f)
        {
            float off = rb.position.x - home.x;

            if (Mathf.Abs(off) > behaviour.leashRadius)
            {
                wanderDir = -Mathf.Sign(off);
            }
        }

        moveDir = wanderDir;
        moveSpeed = ground.walkSpeed;
        intentMoving = true;

        if (stateTimer <= 0f)
        {
            SetState(EnemyState.Idle);
        }
    }

    void ThinkChase(float dt)
    {
        if (!aware || !HasTarget)
        {
            SetState(EnemyState.Idle);
            return;
        }

        Vector2 toTarget = (Vector2)Target.position - rb.position;
        float dist = toTarget.magnitude;

        if (TryStartAttack(dt, dist))
        {
            return;
        }

        if (stationary)
        {
            ClearMove();
            return;
        }

        if (airborne)
        {
            ChaseAir(toTarget, dist, dt);
        }
        else
        {
            ChaseGround(toTarget, dist);
        }
    }

    void ChaseGround(Vector2 toTarget, float dist)
    {
        float flat = Mathf.Abs(toTarget.x);
        float dir = Mathf.Sign(toTarget.x);

        if (behaviour.retreatDistance > 0f && dist < behaviour.retreatDistance)
        {
            dir = -dir;
        }
        else if (flat <= behaviour.stopDistance)
        {
            dir = 0f;
        }

        airSeek = false;
        moveDir = dir;
        moveSpeed = ground.runSpeed;
        intentMoving = dir != 0f;
        wantJump = ground.canJump && toTarget.y > ground.jumpIfTargetAbove && flat < ground.jumpHorizontalRange;
    }

    void ChaseAir(Vector2 toTarget, float dist, float dt)
    {
        strafePhase += behaviour.strafeSpeed * dt;

        Vector2 goal = (Vector2)Target.position + new Vector2(Mathf.Sin(strafePhase) * behaviour.strafeRadius, behaviour.hoverHeight);

        if (behaviour.retreatDistance > 0f && dist < behaviour.retreatDistance)
        {
            goal = rb.position - toTarget.normalized * 3f;
        }

        float toGoal = Vector2.Distance(goal, rb.position);

        moveDir = 0f;
        airGoal = goal;
        airSpeed = flight.chaseSpeed;
        airSeek = toGoal > behaviour.stopDistance;
        intentMoving = airSeek;
    }

    void ThinkHurt()
    {
        ClearMove();

        if (damageable.stunTimer <= 0f)
        {
            SetState(aware ? EnemyState.Chase : EnemyState.Idle);
        }
    }

    bool TryStartAttack(float dt, float dist)
    {
        if (attacks.Length == 0 || globalCooldown > 0f)
        {
            return false;
        }

        attackThinkTimer -= dt;

        if (attackThinkTimer > 0f)
        {
            return false;
        }

        attackThinkTimer = 0.12f;

        float total = 0f;

        for (int i = 0; i < attacks.Length; i++)
        {
            if (CanUse(i, dist))
            {
                total += attacks[i].weight;
            }
        }

        if (total <= 0f)
        {
            return false;
        }

        float roll = Random.Range(0f, total);
        int pick = -1;

        for (int i = 0; i < attacks.Length; i++)
        {
            if (!CanUse(i, dist))
            {
                continue;
            }

            pick = i;
            roll -= attacks[i].weight;

            if (roll <= 0f)
            {
                break;
            }
        }

        if (pick < 0)
        {
            return false;
        }

        StartAttack(pick);
        return true;
    }

    bool CanUse(int index, float dist)
    {
        EnemyAttack a = attacks[index];

        if (a.chainOnly || a.weight <= 0f || cooldowns[index] > 0f)
        {
            return false;
        }

        if (dist < a.minRange || dist > a.maxRange)
        {
            return false;
        }

        if (a.needsSight && !sightClear)
        {
            return false;
        }

        if (a.groundOnly && airborne)
        {
            return false;
        }

        if (a.airOnly && !airborne)
        {
            return false;
        }

        return true;
    }

    void StartAttack(int index)
    {
        cur = attacks[index];
        state = EnemyState.Attack;
        phase = AttackPhase.Windup;
        attackTimer = cur.windup;
        activeTime = 0f;
        shotsFired = 0;
        hitDone = false;
        cooldowns[index] = cur.cooldown;
        globalCooldown = attackGap;

        if (cur.faceTarget && HasTarget)
        {
            FaceTarget();
        }

        attackFacing = facing;
        ClearMove();
        damageable.telegraph = cur.windup > 0f;
        PlayAnim(cur.windupAnim, true);
    }

    void ThinkAttack(float dt)
    {
        attackTimer -= dt;

        if (phase == AttackPhase.Windup)
        {
            if (cur.trackWindup && HasTarget)
            {
                FaceTarget();
                attackFacing = facing;
            }

            if (attackTimer <= 0f)
            {
                EnterActive();
            }
        }
        else if (phase == AttackPhase.Active)
        {
            activeTime += dt;
            RunActive();

            if (attackTimer <= 0f)
            {
                phase = AttackPhase.Recovery;
                attackTimer = cur.recovery;
                PlayAnim(cur.recoveryAnim, true);
            }
        }
        else if (attackTimer <= 0f)
        {
            FinishAttack();
        }
    }

    float ActiveDuration(EnemyAttack a)
    {
        if (a.kind == EnemyAttackKind.Projectile)
        {
            return Mathf.Max(a.active, (Mathf.Max(1, a.shots) - 1) * a.shotInterval);
        }

        return a.active;
    }

    void EnterActive()
    {
        phase = AttackPhase.Active;
        attackTimer = ActiveDuration(cur);
        activeTime = 0f;
        damageable.telegraph = false;
        PlayAnim(cur.activeAnim, true);

        if (cur.kind == EnemyAttackKind.Dash)
        {
            BeginDash();
        }
        else if (cur.kind == EnemyAttackKind.Explode)
        {
            DoExplosion();
        }
        else if (cur.kind == EnemyAttackKind.Summon)
        {
            DoSummon();
        }
    }

    void RunActive()
    {
        if (cur == null)
        {
            return;
        }

        if (cur.kind == EnemyAttackKind.Projectile)
        {
            int total = Mathf.Max(1, cur.shots);

            while (shotsFired < total && activeTime >= shotsFired * cur.shotInterval)
            {
                FireShot();
                shotsFired++;
            }
        }
        else if (cur.kind == EnemyAttackKind.Melee || cur.kind == EnemyAttackKind.Dash)
        {
            CheckHit();
        }
    }

    void FinishAttack()
    {
        damageable.telegraph = false;

        EnemyAttack finished = cur;
        bool chain = finished.chainTo >= 0 && finished.chainTo < attacks.Length &&
            Random.value <= finished.chainChance && HasTarget;

        if (chain)
        {
            StartAttack(finished.chainTo);
            return;
        }

        SetState(aware ? EnemyState.Chase : EnemyState.Idle);
    }

    void BeginDash()
    {
        Vector2 dir = new Vector2(attackFacing, 0f);

        if (cur.dashAimed && HasTarget)
        {
            dir = ((Vector2)Target.position - rb.position).normalized;
        }

        dashVel = dir * cur.dashSpeed;

        if (cur.dashLaunchUp > 0f)
        {
            Vector2 vel = rb.linearVelocity;
            vel.y = cur.dashLaunchUp;
            rb.linearVelocity = vel;
        }
    }

    void CheckHit()
    {
        if (hitDone)
        {
            return;
        }

        Vector2 center = rb.position + new Vector2(cur.hitOffset.x * attackFacing, cur.hitOffset.y);
        Collider2D col = Physics2D.OverlapBox(center, cur.hitSize, 0f, playerLayer);

        if (col == null)
        {
            return;
        }

        hitDone = true;

        float side = col.bounds.center.x >= rb.position.x ? 1f : -1f;
        DealHit(col, cur.damage, new Vector2(cur.knockback.x * side, cur.knockback.y), cur.stun);
        GameFeel.Impact(cur.hitstop, cur.shake);

        if (cur.kind == EnemyAttackKind.Dash && cur.stopOnHit)
        {
            attackTimer = 0f;
        }
    }

    void DoExplosion()
    {
        Vector2 c = rb.position;
        Fx.Explosion(c, cur.explosionRadius, cur.projectileColor);

        Collider2D hit = Physics2D.OverlapCircle(c, cur.explosionRadius, playerLayer);

        if (hit != null)
        {
            float side = hit.bounds.center.x >= c.x ? 1f : -1f;
            DealHit(hit, cur.damage, new Vector2(cur.knockback.x * side, cur.knockback.y), cur.stun);
        }

        GameFeel.Impact(cur.hitstop, cur.shake);

        if (cur.suicide)
        {
            suicided = true;
            HitInfo self = new();
            self.damage = 99999f;
            self.origin = c;
            damageable.TakeHit(self);
        }
    }

    void DoSummon()
    {
        if (cur.summonPrefab == null)
        {
            return;
        }

        int n = Mathf.Max(1, cur.summonCount);

        for (int i = 0; i < n; i++)
        {
            float x = (i - (n - 1) * 0.5f) * 2f;
            Vector2 pos = rb.position + new Vector2(x + attackFacing * 1.5f, 1.5f);
            PoolManager.Instance.Spawn(cur.summonPrefab, pos, cur.summonPrefab.transform.rotation);
        }
    }

    void FireShot()
    {
        if (cur.projectilePrefab == null)
        {
            return;
        }

        Vector2 origin = rb.position + new Vector2(cur.muzzleOffset.x * attackFacing, cur.muzzleOffset.y);
        Vector2 baseDir = new Vector2(attackFacing, 0f);

        if (cur.aimAtTarget && HasTarget)
        {
            Vector2 aimPoint = Target.position;
            Rigidbody2D body = TargetBody;

            if (cur.leadTarget > 0f && body != null)
            {
                float travel = Vector2.Distance(origin, aimPoint) / Mathf.Max(cur.projectileSpeed, 0.1f);
                aimPoint += body.linearVelocity * travel * cur.leadTarget;
            }

            baseDir = (aimPoint - origin).normalized;
        }
        else
        {
            baseDir = Quaternion.Euler(0f, 0f, cur.aimAngle * attackFacing) * baseDir;
        }

        int count = Mathf.Max(1, cur.projectileCount);

        for (int i = 0; i < count; i++)
        {
            float t;

            if (count == 1)
            {
                t = 0f;
            }
            else if (cur.spread >= 359f)
            {
                t = i / (float)count - 0.5f;
            }
            else
            {
                t = i / (count - 1f) - 0.5f;
            }

            Vector2 dir = Quaternion.Euler(0f, 0f, t * cur.spread) * baseDir;
            GameObject obj = PoolManager.Instance.Spawn(cur.projectilePrefab, origin, Quaternion.identity);
            obj.GetComponent<Projectile>().LaunchHostile(cur, dir);
        }
    }

    void DealHit(Collider2D col, float damage, Vector2 knock, float stun)
    {
        EnemyHit hit = new();
        hit.damage = damage;
        hit.knockback = knock;
        hit.stun = stun;
        hit.origin = rb.position;
        hit.source = this;

        IHittable hittable = col.GetComponentInParent<IHittable>();

        if (hittable != null)
        {
            hittable.HitByEnemy(hit);
        }

        PlayerHit?.Invoke(hit);
    }

    void OnHit(HitInfo hit)
    {
        if (state == EnemyState.Dead || !damageable.alive)
        {
            return;
        }

        if (senses.aggroOnHit)
        {
            aware = true;
            seenLast = false;
            awareTimer = Mathf.Max(awareTimer, senses.hitMemory);
        }

        bool armored = state == EnemyState.Attack && cur != null && cur.superArmor;

        if (interruptible && !armored && damageable.stunTimer > 0f)
        {
            damageable.telegraph = false;
            ClearMove();
            SetState(EnemyState.Hurt);
        }

        CheckPhase();
    }

    void CheckPhase()
    {
        if (cfg.phaseTwo == null || cfg.phaseTwo == cfg || !damageable.alive)
        {
            return;
        }

        if (damageable.health > damageable.maxHealth * cfg.phaseTwoThreshold)
        {
            return;
        }

        ApplyData(cfg.phaseTwo, false);

        if (damageable.sprite != null)
        {
            damageable.sprite.color = cfg.tint;
        }

        GameFeel.Impact(0.15f, 1.5f);
    }

    void OnDeath()
    {
        state = EnemyState.Dead;
        damageable.telegraph = false;
        ClearMove();

        if (gravityOnDeath)
        {
            rb.gravityScale = baseGravity > 0f ? baseGravity : deathGravity;
        }

        PlayAnim(anims.death, true);

        if (!suicided && PlayerInventory.Instance != null)
        {
            PlayerInventory.Instance.RollDrops(cfg.drops);
        }

        Killed?.Invoke(this);
    }

    void CheckGround(Vector2 vel)
    {
        Bounds b = bodyCol.bounds;
        Vector2 point = new Vector2(b.center.x, b.min.y - 0.05f);
        Vector2 size = new Vector2(b.size.x * 0.9f, 0.1f);

        grounded = vel.y <= 0.1f && Physics2D.OverlapBox(point, size, 0f, groundLayer) != null;
    }

    Vector2 ApplyGround(Vector2 vel, float dt)
    {
        jumpTimer -= dt;
        vel.y = Mathf.Max(vel.y, -ground.maxFallSpeed);

        if (ground.hopper)
        {
            hopTimer -= dt;

            if (grounded)
            {
                vel.x = Mathf.MoveTowards(vel.x, 0f, ground.acceleration * dt);

                if (moveDir != 0f && hopTimer <= 0f)
                {
                    vel.x = moveDir * moveSpeed;
                    vel.y = ground.hopVelocity;
                    hopTimer = Random.Range(ground.hopInterval.x, ground.hopInterval.y);
                }
            }

            return vel;
        }

        float targetSpeed = moveDir * moveSpeed;

        if (moveDir != 0f && grounded && ground.avoidEdges && EdgeAhead(moveDir))
        {
            targetSpeed = 0f;
            blocked = true;
        }

        if (moveDir != 0f && WallAhead(moveDir))
        {
            blocked = true;

            if (ground.canJump && grounded && jumpTimer <= 0f)
            {
                vel.y = ground.jumpVelocity;
                jumpTimer = ground.jumpCooldown;
            }
            else if (grounded)
            {
                targetSpeed = 0f;
            }
        }

        if (wantJump && grounded && jumpTimer <= 0f)
        {
            vel.y = ground.jumpVelocity;
            jumpTimer = ground.jumpCooldown;
        }

        float accel = grounded ? ground.acceleration : ground.acceleration * ground.airControl;
        vel.x = Mathf.MoveTowards(vel.x, targetSpeed, accel * dt);

        return vel;
    }

    bool EdgeAhead(float dir)
    {
        Bounds b = bodyCol.bounds;
        Vector2 origin = new Vector2(b.center.x + dir * (b.extents.x + ground.edgeCheckDistance), b.min.y + 0.1f);

        return Physics2D.Raycast(origin, Vector2.down, ground.edgeCheckDepth, groundLayer).collider == null;
    }

    bool WallAhead(float dir)
    {
        Bounds b = bodyCol.bounds;
        RaycastHit2D hit = Physics2D.Raycast(b.center, new Vector2(dir, 0f), b.extents.x + ground.wallCheckDistance, groundLayer);

        return hit.collider != null && Mathf.Abs(hit.normal.x) > 0.5f;
    }

    Vector2 ApplyAir(Vector2 vel, float dt)
    {
        Vector2 desired = Vector2.zero;

        if (airSeek)
        {
            Vector2 to = airGoal - rb.position;
            float dist = to.magnitude;

            if (dist > 0.05f)
            {
                desired = to / dist * airSpeed * Mathf.Clamp01(dist / flight.arriveRadius);
            }
        }

        desired.y += Mathf.Cos(Time.time * flight.bobSpeed) * flight.bobAmount * flight.bobSpeed;

        if (desired.sqrMagnitude > 0.01f)
        {
            RaycastHit2D hit = Physics2D.CircleCast(rb.position, flight.avoidRadius, desired.normalized, flight.avoidDistance, groundLayer);

            if (hit.collider != null)
            {
                desired += hit.normal * flight.avoidForce;
            }
        }

        return Vector2.MoveTowards(vel, desired, flight.acceleration * dt);
    }

    void FaceTarget()
    {
        facing = Target.position.x >= rb.position.x ? 1f : -1f;
    }

    void UpdateFacing()
    {
        if (state == EnemyState.Attack || state == EnemyState.Hurt)
        {
            return;
        }

        if (state == EnemyState.Chase && HasTarget)
        {
            FaceTarget();
        }
        else if (!airborne && moveDir != 0f)
        {
            facing = moveDir;
        }
        else if (airborne && Mathf.Abs(rb.linearVelocity.x) > 0.3f)
        {
            facing = Mathf.Sign(rb.linearVelocity.x);
        }

        if (damageable.sprite != null)
        {
            damageable.sprite.flipX = artFacesRight ? facing < 0f : facing > 0f;
        }
    }

    EnemyAnim PickAnim()
    {
        switch (state)
        {
            case EnemyState.Hurt:
                return anims.hurt;
            case EnemyState.Dead:
                return anims.death;
            case EnemyState.Attack:
                return null;
        }

        if (!airborne && !grounded)
        {
            float vy = rb.linearVelocity.y;

            if (vy < -2f && anims.fall.mode != AnimMode.None)
            {
                return anims.fall;
            }

            if (vy > 2f && anims.jump.mode != AnimMode.None)
            {
                return anims.jump;
            }
        }

        if (airborne)
        {
            EnemyAnim air = intentMoving ? anims.airMove : anims.airIdle;

            if (air.mode != AnimMode.None)
            {
                return air;
            }
        }

        return intentMoving ? anims.move : anims.idle;
    }

    void PlayAnim(EnemyAnim a, bool restart)
    {
        if (a == null || a.mode == AnimMode.None)
        {
            return;
        }

        if (a == curAnim && !restart)
        {
            return;
        }

        curAnim = a;
        frameTimer = 0f;

        if (a.mode == AnimMode.Animator)
        {
            if (animator != null)
            {
                animator.enabled = true;
                animator.CrossFadeInFixedTime(a.stateName, a.fade, 0, 0f);
            }
        }
        else
        {
            if (animator != null)
            {
                animator.enabled = false;
            }

            ApplyFrame(a, 0f);
        }
    }

    void UpdateFrames()
    {
        if (curAnim == null || curAnim.mode != AnimMode.Frames)
        {
            return;
        }

        frameTimer += Time.deltaTime;
        ApplyFrame(curAnim, frameTimer);
    }

    void ApplyFrame(EnemyAnim a, float time)
    {
        if (a.frames == null || a.frames.Length == 0 || damageable.sprite == null)
        {
            return;
        }

        int index = Mathf.FloorToInt(time * Mathf.Max(a.fps, 0.01f));

        if (a.loop)
        {
            index %= a.frames.Length;
        }
        else
        {
            index = Mathf.Min(index, a.frames.Length - 1);
        }

        damageable.sprite.sprite = a.frames[index];
    }

    void UpdateAnimParams()
    {
        if (animator == null || !animator.enabled)
        {
            return;
        }

        if (anims.speedParam.Length > 0)
        {
            animator.SetFloat(anims.speedParam, Mathf.Abs(rb.linearVelocity.x));
        }

        if (anims.groundedParam.Length > 0)
        {
            animator.SetBool(anims.groundedParam, grounded);
        }

        if (anims.airborneParam.Length > 0)
        {
            animator.SetBool(anims.airborneParam, airborne);
        }
    }

    void OnDrawGizmosSelected()
    {
        EnemyData d = cfg != null ? cfg : data;

        if (d == null)
        {
            return;
        }

        Vector3 pos = transform.position;

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(pos, d.senses.range);

        Gizmos.color = new Color(1f, 0.6f, 0.1f, 0.6f);
        Gizmos.DrawWireSphere(pos, d.senses.loseRange);

        float side = Application.isPlaying ? facing : 1f;

        for (int i = 0; i < d.attacks.Length; i++)
        {
            EnemyAttack a = d.attacks[i];

            if (a.kind != EnemyAttackKind.Melee && a.kind != EnemyAttackKind.Dash)
            {
                continue;
            }

            Gizmos.color = new Color(1f, 0.2f, 0.2f, 0.9f);
            Gizmos.DrawWireCube(pos + new Vector3(a.hitOffset.x * side, a.hitOffset.y, 0f), a.hitSize);
        }
    }
}
