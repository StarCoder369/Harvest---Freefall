using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public enum CombatState
{
    Idle,
    Windup,
    Active,
    Recovery,
    Charging,
    StompDive,
    RageStomp
}

public class PlayerCombat : MonoBehaviour
{
    public InputActionReference attackInputRef;
    public InputActionReference aimInputRef;
    public InputActionReference jumpInputRef;

    public PlayerController pc;
    public Rigidbody2D rb;
    public Camera cam;
    public LayerMask enemyLayer;
    public LayerMask gndLayer;

    public WeaponData unarmed;
    public WeaponData activeWeapon;
    public int slotIndex;

    [Header("Deflect (bounce back enemy projectiles)")]
    public float deflectWindow = 0.12f;
    public float deflectCooldown = 0.7f;
    public float deflectDamageMult = 2f;
    public float deflectSpeedMult = 1.3f;
    bool deflectOpen;
    float nextDeflectTime;
    Collider2D[] projResults = new Collider2D[32];
    ContactFilter2D projFilter;
    public GameObject defaultProjectilePrefab;

    public SpriteRenderer meleeFx;
    public Transform aimMarker;
    public float aimMarkerDistance = 2.5f;

    public float attackBufferTime = 0.15f;
    public float killHitstop = 0.04f;
    public float killShake = 0.3f;
    public float chargedShake = 0.2f;

    public int stompDmg = 1;
    public float stompBounceVel = 16f;
    public float stompMinFallSpeed = 2f;
    public float stompHitstop = 0.05f;
    public float stompShake = 0.6f;

    public float stompMinHeight = 2f;
    public float diveSpeed = 34f;
    public float diveAirControl = 0.3f;
    public float diveMaxTime = 1.5f;
    public float diveDmg = 4f;
    public float diveBounceVel = 22f;
    public float diveHitstop = 0.08f;
    public float diveShake = 1f;

    public float rageThreshold = 0.22f;
    public float rageSpeed = 20f;
    public float rageAirControl = 0.2f;
    public float rageMaxTime = 1.6f;
    public float rageTickTime = 0.07f;
    public float rageTickDmg = 1.2f;
    public float rageRadius = 1.5f;
    public float rageTickHitstop = 0.02f;
    public float rageTickShake = 0.25f;
    public float rageExitBounce = 14f;

    public float slamRadius = 3f;
    public float slamDmg = 3f;
    public float slamKnock = 12f;
    public float slamLift = 8f;
    public float slamShake = 1.2f;
    public float slamHitstop = 0.1f;

    public CombatState state;
    public Vector2 aimDir = Vector2.right;
    public int comboIndex;
    public bool showTxt = true;

    public TMP_Text weaponNameTxt;
    public TMP_Text comboTxt;

    AttackData cur;
    float curCharge;
    float attackTime;
    float attackBuffer;
    float comboTimer;
    bool comboAir;
    bool holding;
    bool holdAir;
    float holdTimer;
    float chargeHeld;
    float chargeFrac;
    float slowTimer;
    bool slowing;
    bool chargedFlag;
    bool pogoDone;
    float stompTimer;
    float stompHeld;
    bool stompReleased;
    float rageTimer;
    float rageTick;
    bool ignoringEnemies;
    int enemyLayerIndex;
    int playerLayerIndex;
    Vector3 markerScale;
    ContactFilter2D filter;
    Collider2D[] results = new Collider2D[24];
    List<Damageable> hitSet = new();

    public WeaponData Current
    {
        get { return activeWeapon != null ? activeWeapon : unarmed; }
    }

    void Awake()
    {
        if (cam == null)
        {
            cam = Camera.main;
        }

        filter = new ContactFilter2D();
        filter.SetLayerMask(enemyLayer);

        enemyLayerIndex = Mathf.RoundToInt(Mathf.Log(enemyLayer.value, 2f));
        playerLayerIndex = gameObject.layer;
        markerScale = aimMarker.localScale;
        meleeFx.enabled = false;
        projFilter = ContactFilter2D.noFilter;

    }

    void OnEnable()
    {
        attackInputRef.action.Enable();
        aimInputRef.action.Enable();
    }

    void OnDisable()
    {
        attackInputRef.action.Disable();
        aimInputRef.action.Disable();
        SetEnemyCollision(true);
        ReleaseSlow();
    }

    void Start()
    {
        if (PlayerInventory.Instance != null)
        {
            PlayerInventory.Instance.Changed += RefreshFromInventory;
        }

        slotIndex = 1;
        RefreshFromInventory();
    }

    void OnDestroy()
    {
        if (PlayerInventory.Instance != null)
        {
            PlayerInventory.Instance.Changed -= RefreshFromInventory;
        }
    }

    void Update()
    {
        UpdateAim();

        Keyboard kb = Keyboard.current;
        if (kb != null)
        {
            for (int i = 0; i < PlayerInventory.SlotCount; i++)
            {
                if (kb[Key.Digit1 + i].wasPressedThisFrame) { SelectSlot(i); }
            }
        }

        if (attackInputRef.action.WasPressedThisFrame())
        {
            attackBuffer = attackBufferTime;
        }
        else
        {
            attackBuffer -= Time.unscaledDeltaTime;
        }

        if (comboTimer > 0f)
        {
            comboTimer -= Time.deltaTime;

            if (comboTimer <= 0f)
            {
                comboIndex = 0;
            }
        }

        if (jumpInputRef.action.WasPressedThisFrame() && CanStomp())
        {
            StartStomp();
        }

        switch (state)
        {
            case CombatState.Idle:
                UpdateIdle();
                break;
            case CombatState.Windup:
            case CombatState.Active:
            case CombatState.Recovery:
                UpdateAttack();
                break;
            case CombatState.Charging:
                UpdateCharging();
                break;
            case CombatState.StompDive:
                UpdateDive();
                break;
            case CombatState.RageStomp:
                UpdateRage();
                break;
        }

        UpdateTxt();
    }

    void UpdateAim()
    {
        Vector2 screen = aimInputRef.action.ReadValue<Vector2>();
        Vector3 world = cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, Mathf.Abs(cam.transform.position.z)));
        Vector2 toMouse = (Vector2)world - rb.position;

        if (toMouse.sqrMagnitude > 0.04f)
        {
            aimDir = toMouse.normalized;
        }

        aimMarker.position = rb.position + aimDir * aimMarkerDistance;
        aimMarker.localScale = markerScale * (1f + chargeFrac);
    }

    void FaceAim()
    {
        if (aimDir.x != 0f)
        {
            pc.facing = aimDir.x >= 0f ? 1f : -1f;
        }

        pc.lockFacing = true;
    }

    public void Equip(WeaponData w)
    {
        CancelAction();
        activeWeapon = w;
        comboIndex = 0;
    }

    WeaponData SlotWeapon(int idx)
    {
        if (idx == 0) { return unarmed; }
        PlayerInventory inv = PlayerInventory.Instance;
        return inv != null ? inv.slots[idx] : null;
    }

    bool Committed()
    {
        return state == CombatState.Windup || state == CombatState.Active || state == CombatState.StompDive || state == CombatState.RageStomp;
    }

    public void SelectSlot(int idx)
    {
        WeaponData w = SlotWeapon(idx);
        if (w == null || Committed()) { return; }
        CancelAction();
        slotIndex = idx;
        activeWeapon = w;
        comboIndex = 0;
    }

    public void RefreshFromInventory()
    {
        WeaponData w = SlotWeapon(slotIndex);
        if (w == null) { slotIndex = 0; w = unarmed; }
        if (w != activeWeapon)
        {
            CancelAction();
            activeWeapon = w;
            comboIndex = 0;
        }
    }

    void TryDeflect(Vector2 center, Vector2 size, float angle)
    {
        int n = Physics2D.OverlapBox(center, size, angle, projFilter, projResults);
        bool any = false;

        for (int i = 0; i < n; i++)
        {
            Projectile p = projResults[i].GetComponentInParent<Projectile>();
            if (p == null || !p.IsHostile) { continue; }
            p.Reflect(aimDir, deflectDamageMult, deflectSpeedMult);
            any = true;
        }

        if (any)
        {
            deflectOpen = false;
            GameFeel.Impact(0.08f, 0.6f);
        }
    }

    public void CancelAction()
    {
        if (state == CombatState.StompDive || state == CombatState.RageStomp)
        {
            EndStomp();
        }

        ReleaseSlow();
        holding = false;
        chargeFrac = 0f;
        state = CombatState.Idle;
        pc.moveMult = 1f;
        pc.fallMult = 1f;
        pc.jumpMult = 1f;
        pc.lockFacing = false;
        pc.forcedFallSpeed = 0f;
        meleeFx.enabled = false;
    }

    void UpdateIdle()
    {
        if (pc.dashing)
        {
            holding = false;
            return;
        }

        if (attackBuffer > 0f && !holding)
        {
            BeginPress();
        }

        if (!holding)
        {
            return;
        }

        WeaponData w = Current;
        holdTimer += Time.unscaledDeltaTime;

        if (!attackInputRef.action.IsPressed())
        {
            holding = false;
            StartLight(holdAir);
        }
        else if (holdTimer >= w.holdThreshold)
        {
            holding = false;
            StartCharge(holdAir ? w.airHold : w.groundHold);
        }
    }

    void BeginPress()
    {
        WeaponData w = Current;
        bool air = !pc.grounded;
        bool hasHold = air ? w.hasAirHold : w.hasGroundHold;

        attackBuffer = 0f;

        if (hasHold)
        {
            holding = true;
            holdAir = air;
            holdTimer = 0f;
        }
        else
        {
            StartLight(air);
        }
    }

    void StartLight(bool air)
    {
        WeaponData w = Current;
        AttackData[] combo = air ? w.airCombo : w.groundCombo;

        if (combo.Length == 0)
        {
            combo = air ? w.groundCombo : w.airCombo;
        }

        if (combo.Length == 0)
        {
            return;
        }

        if (air != comboAir)
        {
            comboIndex = 0;
            comboAir = air;
        }

        if (comboIndex >= combo.Length)
        {
            comboIndex = 0;
        }

        AttackData a = combo[comboIndex];
        comboIndex++;
        StartAttack(a, 0f);
    }

    void StartCharge(AttackData a)
    {
        cur = a;
        state = CombatState.Charging;
        chargeHeld = holdTimer;
        chargeFrac = 0f;
        slowTimer = 0f;
        chargedFlag = false;

        FaceAim();
        pc.moveMult = a.moveMult;
        pc.fallMult = pc.grounded ? 1f : a.fallMult;
        pc.jumpMult = a.jumpMult;

        if (a.slowScale < 1f)
        {
            TimeManager.Instance.SetSlow(a.slowScale);
            slowing = true;
        }
    }

    void UpdateCharging()
    {
        chargeHeld += Time.unscaledDeltaTime;
        chargeFrac = Mathf.Clamp01(chargeHeld / cur.chargeTime);
        FaceAim();

        if (slowing)
        {
            slowTimer += Time.unscaledDeltaTime;

            if (slowTimer >= cur.slowMaxTime)
            {
                ReleaseSlow();
            }
        }

        if (chargeFrac >= 1f && !chargedFlag)
        {
            chargedFlag = true;
            GameFeel.Impact(0f, chargedShake);
        }

        if (!attackInputRef.action.IsPressed())
        {
            float charge = chargeFrac;
            chargeFrac = 0f;
            ReleaseSlow();
            StartAttack(cur, charge);
        }
    }

    void ReleaseSlow()
    {
        if (slowing)
        {
            TimeManager.Instance.ClearSlow();
            slowing = false;
        }
    }

    void StartAttack(AttackData a, float charge)
    {
        cur = a;
        curCharge = charge;
        state = CombatState.Windup;
        attackTime = 0f;
        comboTimer = 0f;
        pogoDone = false;
        hitSet.Clear();

        FaceAim();
        pc.moveMult = a.moveMult;
        pc.fallMult = pc.grounded ? 1f : a.fallMult;
        pc.jumpMult = a.jumpMult;
    }

    void UpdateAttack()
    {
        attackTime += Time.deltaTime;

        float activeEnd = cur.windup + cur.active;
        float total = activeEnd + cur.recovery;

        if (state == CombatState.Windup && attackTime >= cur.windup)
        {
            EnterActive();
        }

        if (state == CombatState.Active)
        {
            if (cur.kind == AttackKind.Melee)
            {
                MeleeHit();
            }

            if (attackTime >= activeEnd)
            {
                state = CombatState.Recovery;
                meleeFx.enabled = false;
            }
        }

        if (state == CombatState.Recovery)
        {
            if (attackBuffer > 0f && attackTime >= cur.chainTime)
            {
                EndAttack();
                BeginPress();
            }
            else if (attackTime >= total)
            {
                EndAttack();
            }
        }
    }

    void EnterActive()
    {
        state = CombatState.Active;

        if (cur.lunge > 0f)
        {
            if (cur.aimed)
            {
                pc.SetVelocity(aimDir * cur.lunge);
            }
            else
            {
                pc.SetVelocityX(pc.facing * cur.lunge);
            }
        }

        if (cur.kind == AttackKind.Projectile)
        {
            FireProjectiles();
        }
        else
        {
            meleeFx.color = Current.fxColor;
            meleeFx.enabled = true;
            deflectOpen = Time.time >= nextDeflectTime;
            if (deflectOpen) { nextDeflectTime = Time.time + deflectCooldown; }
        }
    }

    void EndAttack()
    {
        state = CombatState.Idle;
        comboTimer = Current.comboResetTime;
        pc.moveMult = 1f;
        pc.fallMult = 1f;
        pc.jumpMult = 1f;
        pc.lockFacing = false;
        meleeFx.enabled = false;
    }

    void MeleeHit()
    {
        Vector2 dir = cur.aimed ? aimDir : new Vector2(pc.facing, 0f);
        Vector2 center = rb.position + dir * cur.hitOffset;
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        if (deflectOpen && attackTime - cur.windup <= deflectWindow) { TryDeflect(center, cur.hitSize, angle); }

        meleeFx.transform.position = center;
        meleeFx.transform.rotation = Quaternion.Euler(0f, 0f, angle);
        meleeFx.transform.localScale = new Vector3(cur.hitSize.x, cur.hitSize.y, 1f);

        int count = Physics2D.OverlapBox(center, cur.hitSize, angle, filter, results);
        int newHits = 0;
        bool killed = false;

        for (int i = 0; i < count; i++)
        {
            Damageable target = results[i].GetComponentInParent<Damageable>();

            if (target == null || !target.alive || hitSet.Contains(target))
            {
                continue;
            }

            hitSet.Add(target);
            newHits++;

            Vector2 push = dir * cur.knockback + Vector2.up * cur.knockUp;

            if (target.TakeHit(MakeHit(cur.damage, push, cur.stun)))
            {
                killed = true;
            }
        }

        if (newHits == 0)
        {
            return;
        }

        GameFeel.Impact(cur.hitstop + (killed ? killHitstop : 0f), cur.shake + (killed ? killShake : 0f));

        if (cur.pogo > 0f && !pogoDone && cur.aimed && dir.y < -0.6f)
        {
            pogoDone = true;
            pc.Bounce(cur.pogo);
        }
    }

    void FireProjectiles()
    {
        GameObject prefab = cur.projectilePrefab != null ? cur.projectilePrefab : defaultProjectilePrefab;
        int count = Mathf.Max(1, cur.projectileCount);

        for (int i = 0; i < count; i++)
        {
            float t = count == 1 ? 0f : (i / (count - 1f)) - 0.5f;
            float angle = t * cur.spread + Random.Range(-cur.jitter, cur.jitter);
            Vector2 dir = Quaternion.Euler(0f, 0f, angle) * aimDir;
            Vector2 pos = rb.position + aimDir * cur.muzzleDistance;

            GameObject obj = PoolManager.Instance.Spawn(prefab, pos, Quaternion.identity);
            obj.GetComponent<Projectile>().Launch(cur, dir, curCharge);
        }

        if (cur.recoil > 0f)
        {
            pc.AddImpulse(-aimDir * cur.recoil);
        }
    }

    HitInfo MakeHit(float damage, Vector2 knock, float stun)
    {
        HitInfo hit = new();
        hit.damage = damage;
        hit.knockback = knock;
        hit.stun = stun;
        hit.origin = rb.position;
        return hit;
    }

    bool CanStomp()
    {
        if (pc.grounded || pc.CoyoteActive || pc.dashing)
        {
            return false;
        }

        bool committed = state == CombatState.Windup || state == CombatState.Active || state == CombatState.StompDive || state == CombatState.RageStomp;

        if (committed)
        {
            return false;
        }

        return Physics2D.Raycast(rb.position, Vector2.down, stompMinHeight, gndLayer).collider == null;
    }

    void StartStomp()
    {
        ReleaseSlow();
        holding = false;
        chargeFrac = 0f;
        meleeFx.enabled = false;
        pc.ClearJumpBuffer();

        state = CombatState.StompDive;
        stompTimer = 0f;
        stompHeld = 0f;
        stompReleased = false;

        pc.lockFacing = false;
        pc.fallMult = 1f;
        pc.jumpMult = 1f;
        pc.forcedFallSpeed = diveSpeed;
        pc.moveMult = diveAirControl;
    }

    void UpdateDive()
    {
        stompTimer += Time.deltaTime;

        if (jumpInputRef.action.IsPressed() && !stompReleased)
        {
            stompHeld += Time.unscaledDeltaTime;
        }
        else
        {
            stompReleased = true;
        }

        if (!stompReleased && stompHeld >= rageThreshold)
        {
            StartRage();
            return;
        }

        if (pc.grounded && stompTimer > 0.05f)
        {
            Slam(1f);
            return;
        }

        if (stompTimer >= diveMaxTime)
        {
            EndStomp();
        }
    }

    void StartRage()
    {
        state = CombatState.RageStomp;
        rageTimer = 0f;
        rageTick = 0f;
        pc.forcedFallSpeed = rageSpeed;
        pc.moveMult = rageAirControl;
        SetEnemyCollision(false);
        GameFeel.Impact(0.03f, rageTickShake);
    }

    void UpdateRage()
    {
        rageTimer += Time.deltaTime;
        rageTick -= Time.deltaTime;

        if (rageTick <= 0f)
        {
            rageTick = rageTickTime;
            RageTick();
        }

        if (pc.grounded && rageTimer > 0.05f)
        {
            Slam(1f + rageTimer);
            return;
        }

        if (!jumpInputRef.action.IsPressed() || rageTimer >= rageMaxTime)
        {
            EndStomp();
            pc.Bounce(rageExitBounce);
            GameFeel.Impact(0.04f, 0.5f);
        }
    }

    void RageTick()
    {
        Vector2 center = rb.position + Vector2.down * 0.5f;
        int count = Physics2D.OverlapCircle(center, rageRadius, filter, results);
        bool any = false;
        bool killed = false;

        hitSet.Clear();

        for (int i = 0; i < count; i++)
        {
            Damageable target = results[i].GetComponentInParent<Damageable>();

            if (target == null || !target.alive || hitSet.Contains(target))
            {
                continue;
            }

            hitSet.Add(target);
            any = true;

            float side = target.transform.position.x >= rb.position.x ? 1f : -1f;

            if (target.TakeHit(MakeHit(rageTickDmg, new Vector2(side * 3f, -6f), 0.25f)))
            {
                killed = true;
            }
        }

        if (any)
        {
            GameFeel.Impact(rageTickHitstop + (killed ? killHitstop : 0f), rageTickShake);
        }
    }

    void Slam(float mult)
    {
        Vector2 center = rb.position + Vector2.down * 0.6f;
        int count = Physics2D.OverlapCircle(center, slamRadius, filter, results);
        bool killed = false;

        hitSet.Clear();

        for (int i = 0; i < count; i++)
        {
            Damageable target = results[i].GetComponentInParent<Damageable>();

            if (target == null || !target.alive || hitSet.Contains(target))
            {
                continue;
            }

            hitSet.Add(target);

            float side = target.transform.position.x >= rb.position.x ? 1f : -1f;
            Vector2 knock = new Vector2(side * slamKnock, slamLift);

            if (target.TakeHit(MakeHit(slamDmg * mult, knock, 0.4f)))
            {
                killed = true;
            }
        }

        EndStomp();
        GameFeel.Impact(slamHitstop + (killed ? killHitstop : 0f), slamShake * Mathf.Min(mult, 1.6f));
    }

    void EndStomp()
    {
        state = CombatState.Idle;
        pc.forcedFallSpeed = 0f;
        pc.moveMult = 1f;
        SetEnemyCollision(true);
    }

    void SetEnemyCollision(bool on)
    {
        bool ignore = !on;

        if (ignore == ignoringEnemies)
        {
            return;
        }

        ignoringEnemies = ignore;
        Physics2D.IgnoreLayerCollision(playerLayerIndex, enemyLayerIndex, ignore);
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        Damageable target = collision.collider.GetComponentInParent<Damageable>();

        if (target == null || !target.alive || !target.stompable)
        {
            return;
        }

        ContactPoint2D contact = collision.GetContact(0);

        if (contact.normal.y < 0.5f)
        {
            return;
        }

        if (state == CombatState.StompDive)
        {
            bool killed = target.TakeHit(MakeHit(diveDmg, new Vector2(0f, -5f), 0.4f));
            EndStomp();
            pc.Bounce(diveBounceVel);
            GameFeel.Impact(diveHitstop + (killed ? killHitstop : 0f), diveShake);
            return;
        }

        if (state == CombatState.RageStomp || pc.preStepVelocityY > -stompMinFallSpeed)
        {
            return;
        }

        bool passiveKill = target.TakeHit(MakeHit(stompDmg, new Vector2(0f, -3f), 0.2f));
        pc.Bounce(stompBounceVel);
        GameFeel.Impact(stompHitstop + (passiveKill ? killHitstop : 0f), stompShake);
    }

    void UpdateTxt()
    {
        if (!showTxt)
        {
            return;
        }

        weaponNameTxt.text = Current.weaponName + "   " + state;
        comboTxt.text = "Combo: " + comboIndex;
    }
}
