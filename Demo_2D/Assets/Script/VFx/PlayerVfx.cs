using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 玩家特效统一入口，挂在 Player/VFX 子物体上。
/// 所有特效以预制体实例按动作分组摆放在 Player/VFX 下（Run / Jump / Dash / WallJump / Land / Hurt / Death），
/// 非 Play 模式可直接在场景 Hierarchy 中查看和调整；场景实例默认未激活，避免编辑模式画面堆叠，
/// 进入 Play 后由本脚本按顺序唤醒并初始化，之后只负责触发、复位和世界空间定位。
/// </summary>
public class PlayerVfx : MonoBehaviour
{
    [Header("持续粒子（场景内 VFX 子物体）")]
    [SerializeField] private ParticleSystem runDust;
    [SerializeField] private JumpFx jumpFx;
    [SerializeField] private JumpPuffEffect jumpPuff;
    [Tooltip("烟团相对 Player 脚下的偏移")]
    [SerializeField] private Vector2 jumpPuffOffset = new Vector2(0f, -0.35f);

    [Header("蹬墙跳尘土（待接入，F 键测试）")]
    [SerializeField] private DustPuff wallJumpDustPrefab;
    [SerializeField] private Vector2 wallJumpDustOffset = new Vector2(0.4f, -0.1f);
    [Tooltip("1 = 预制体原大小；0.5 = 一半；2 = 两倍")]
    [SerializeField] private float wallJumpDustScale = 1f;

    [Header("冲刺爆发")]
    [SerializeField] private DashBurstEffect dashBurst;
    [Tooltip("冲刺爆发相对 Player 的位置；x 会自动乘以冲刺方向")]
    [SerializeField] private Vector2 dashBurstOffset = new Vector2(1.67f, -0.22f);
    [Tooltip("冲刺爆发大小；1 = 官方帧贴图原始大小（100 PPU）")]
    [SerializeField] private float dashBurstScale = 0.96f;
    [Tooltip("动画播放过程中沿冲刺方向额外移动的距离；正值=继续拉开，负值=向角色方向回收，0=固定间距")]
    [SerializeField] private float dashBurstDrift = 0.35f;

    [Header("地面白冲附加特效")]
    [Tooltip("官方 backDashPrefab 里的 Hero Dash Puff；只在接地白冲时生成")]
    [SerializeField] private DashPuffEffect backDashPrefab;
    [Tooltip("Dash Puff 生成位置相对 Player 的偏移；x 会按冲刺方向镜像")]
    [SerializeField] private Vector2 backDashOffset = new Vector2(0.16f, -0.42f);
    [Tooltip("Dash Puff 大小倍率")]
    [SerializeField] private float backDashScale = 0.74f;

    [Header("脚底 Dash Ash")]
    [Tooltip("官方脚底 Dash Ash 尘土粒子层；白冲期间开启 Emission，冲刺结束关闭")]
    [SerializeField] private ParticleSystem dashAsh;
    [Tooltip("Dash Ash 相对 Player 的位置；x 会按冲刺方向镜像")]
    [SerializeField] private Vector2 dashAshOffset = new Vector2(-0.15f, -0.4f);
    [Tooltip("Dash Ash 整体大小倍率；1 = 预制体自身缩放")]
    [SerializeField] private float dashAshScale = 1f;

    [Header("落地尘土")]
    [Tooltip("轻落地预制体（SoftLandFx）：短时间下落或普通小跳落地时播放")]
    [SerializeField] private LandFxEffect softLandPrefab;
    [Tooltip("重落地预制体（HardLandFx）：下落超过 Player.hardLandFallTime 后落地时播放")]
    [SerializeField] private LandFxEffect hardLandPrefab;
    [Tooltip("落地特效根节点相对 Player 的偏移；默认对齐脚底地面")]
    [SerializeField] private Vector2 landOffset = new Vector2(0f, -0.5f);

    [Header("受伤 / 死亡")]
    [Tooltip("受伤预制体（HurtFx）：Hit Pt 1/2、Leak、Hit Crack 与角色白闪")]
    [SerializeField] private HurtFxEffect hurtFxPrefab;
    [Tooltip("死亡预制体（DeathFx）：Particle Wave、Shade Particles、Ash L/R、Death Crack、Hit Crack 与角色白闪淡出")]
    [SerializeField] private DeathFxEffect deathFxPrefab;

    private struct LandAnchorEntry
    {
        public LandFxEffect effect;
        public Vector3 worldPosition;
    }

    private struct BackDashAnchorEntry
    {
        public DashPuffEffect effect;
        public Vector3 worldPosition;
    }

    private struct WallJumpDustAnchorEntry
    {
        public DustPuff effect;
        public Vector3 worldPosition;
    }

    private readonly List<DashPuffEffect> backDashPool = new List<DashPuffEffect>();
    private readonly List<LandFxEffect> softLandPool = new List<LandFxEffect>();
    private readonly List<LandFxEffect> hardLandPool = new List<LandFxEffect>();
    private readonly List<LandAnchorEntry> landAnchors = new List<LandAnchorEntry>();
    private readonly List<BackDashAnchorEntry> backDashAnchors = new List<BackDashAnchorEntry>();
    private readonly List<WallJumpDustAnchorEntry> wallJumpDustAnchors = new List<WallJumpDustAnchorEntry>();
    private Transform runtimeRoot;
    private Vector3 dashAshBaseScale = Vector3.one;
    private HurtFxEffect hurtFx;
    private DeathFxEffect deathFx;
    private SpriteRenderer jumpPuffRenderer;
    private bool jumpPuffAnchored;
    private Vector3 jumpPuffWorldPosition;

    private void Awake()
    {
        if (runDust != null)
        {
            ActivateSceneInstance(runDust);
            runDust.Play();
            SetParticleEmission(runDust, false);
        }

        if (jumpFx != null)
        {
            ActivateSceneInstance(jumpFx);
            jumpFx.Initialize();
        }

        if (jumpPuff != null)
        {
            ActivateSceneInstance(jumpPuff);
            jumpPuffRenderer = jumpPuff.GetComponent<SpriteRenderer>();
            jumpPuff.Hide();
        }

        if (dashBurst != null)
        {
            // 槽位引用的是场景里 VFX/Dash 下的实例时先唤醒，再直接复用；
            // 只有仍引用预制体资产时才在运行时实例化一份，保持向后兼容。
            ActivateSceneInstance(dashBurst);
            if (!dashBurst.gameObject.scene.IsValid())
            {
                dashBurst = Instantiate(dashBurst, transform);
                dashBurst.name = "DashBurst";
                dashBurst.transform.localPosition = Vector3.zero;
            }
            dashBurst.Hide();
        }

        if (dashAsh != null)
        {
            // 槽位引用的是场景里 VFX/Dash 下的实例时先唤醒，再直接复用；
            // 只有仍引用预制体资产时才在运行时实例化一份并挂到 VFX 节点下。
            ActivateSceneInstance(dashAsh);
            if (!dashAsh.gameObject.scene.IsValid())
            {
                dashAsh = Instantiate(dashAsh, transform);
                dashAsh.name = "DashAsh";
                dashAsh.transform.localPosition = Vector3.zero;
                dashAsh.transform.localRotation = Quaternion.identity;
            }

            dashAshBaseScale = dashAsh.transform.localScale;
            dashAsh.Play();
            SetParticleEmission(dashAsh, false);
        }

        PrepareWallJumpTemplate();
        InitializeHurtDeathFx();
    }

    private void Start()
    {
        // 场景实例作为各对象池的第一份实例复用；它们在非 Play 模式下保存为未激活，
        // 这里先唤醒让 Awake 执行初始化与 Hide，再切换为池模式并登记进对象池。
        if (backDashPrefab != null && backDashPrefab.gameObject.scene.IsValid() && !backDashPool.Contains(backDashPrefab))
        {
            ActivateSceneInstance(backDashPrefab);
            backDashPrefab.ConfigureForPool();
            backDashPool.Add(backDashPrefab);
        }

        if (softLandPrefab != null && softLandPrefab.gameObject.scene.IsValid() && !softLandPool.Contains(softLandPrefab))
        {
            ActivateSceneInstance(softLandPrefab);
            softLandPrefab.ConfigureForPool();
            softLandPool.Add(softLandPrefab);
        }

        if (hardLandPrefab != null && hardLandPrefab.gameObject.scene.IsValid() && !hardLandPool.Contains(hardLandPrefab))
        {
            ActivateSceneInstance(hardLandPrefab);
            hardLandPrefab.ConfigureForPool();
            hardLandPool.Add(hardLandPrefab);
        }
    }

    private void PrepareWallJumpTemplate()
    {
        if (wallJumpDustPrefab == null)
            return;

        // 场景里 VFX/WallJump 下的实例仅作为可编辑模板：运行时先隐藏，
        // 避免 DustPuff 开局自动 Start 并在寿命结束后销毁自己。
        if (wallJumpDustPrefab.gameObject.scene.IsValid())
        {
            wallJumpDustPrefab.gameObject.SetActive(false);
        }
    }

    public void SetRunDust(bool active)
    {
        SetParticleEmission(runDust, active);
    }

    public void SpawnWallJumpDust()
    {
        if (wallJumpDustPrefab == null)
            return;

        Vector3 spawnPosition = transform.position + (Vector3)wallJumpDustOffset;
        // 场景实例作为模板时，克隆体挂回同一个 VFX/WallJump 分组，运行时不离开 Player/VFX；
        // 只有兜底使用纯资产引用时才放到 Runtime VFX。
        Transform parent = wallJumpDustPrefab.gameObject.scene.IsValid()
            ? wallJumpDustPrefab.transform.parent
            : GetRuntimeRoot();
        DustPuff puff = Instantiate(wallJumpDustPrefab, spawnPosition, Quaternion.identity, parent);
        puff.SetSizeMultiplier(wallJumpDustScale);
        // 场景模板在运行时处于隐藏状态，克隆体要显式激活才会执行 DustPuff.Start/Update。
        if (!puff.gameObject.activeSelf)
            puff.gameObject.SetActive(true);
        AnchorWallJumpDust(puff, spawnPosition);
    }

    public void PlayJump(float horizontalVelocity)
    {
        if (jumpFx != null)
            jumpFx.Play(horizontalVelocity);

        if (jumpPuff != null)
        {
            // Jump Puff 要留在起跳点，不能跟着 Player 一起上升：
            // 保持挂在 Player/VFX/Jump 下，记录起跳世界坐标并在每帧抵消父节点位移。
            jumpPuffWorldPosition = transform.position
                + new Vector3(jumpPuffOffset.x, jumpPuffOffset.y, 0f);
            jumpPuff.transform.position = jumpPuffWorldPosition;
            jumpPuff.Play(horizontalVelocity);
            jumpPuffAnchored = jumpPuffRenderer != null && jumpPuffRenderer.enabled;
        }
    }

    public void UpdateJumpTrail(float elapsed, float verticalVelocity)
    {
        if (jumpFx != null)
            jumpFx.UpdateTrail(elapsed, verticalVelocity);
    }

    public void PlayDashBurst(float direction)
    {
        if (dashBurst == null)
            return;

        Vector3 localPosition = new Vector3(dashBurstOffset.x * direction, dashBurstOffset.y, 0f);
        dashBurst.Play(localPosition, direction, dashBurstScale, dashBurstDrift);
    }

    public void PlayBackDash(float direction)
    {
        if (backDashPrefab == null)
            return;

        DashPuffEffect puff = GetBackDashPuff();
        if (puff == null)
            return;

        // 烟团要留在冲刺起点，不随 Player 移动：
        // 保持挂在 VFX/Dash 下，记录生成世界坐标并在每帧抵消父节点位移。
        Vector3 spawnPosition = transform.position
            + new Vector3(backDashOffset.x * direction, backDashOffset.y, 0f);
        AnchorBackDashPuff(puff, spawnPosition);
        puff.Play(direction, backDashScale);
    }

    public void SetDashAsh(bool active, float direction)
    {
        if (dashAsh == null)
            return;

        if (active)
        {
            dashAsh.transform.localPosition = new Vector3(dashAshOffset.x * direction, dashAshOffset.y, 0f);
            dashAsh.transform.localScale = dashAshBaseScale * Mathf.Abs(dashAshScale);
            dashAsh.Clear(true);
            if (!dashAsh.isPlaying)
                dashAsh.Play(true);
        }
        SetParticleEmission(dashAsh, active);
    }

    /// <summary>
    /// 播放落地尘土。hard = false 播放轻落地，hard = true 播放重落地。
    /// 池中实例留在 VFX/Land 分组内，播放时记录落点世界坐标，播放完由 LandFxEffect 自动隐藏回池。
    /// </summary>
    public void PlayLand(bool hard)
    {
        LandFxEffect prefab = hard ? hardLandPrefab : softLandPrefab;
        if (prefab == null)
            return;

        List<LandFxEffect> pool = hard ? hardLandPool : softLandPool;
        LandFxEffect instance = GetLandFx(prefab, pool);
        if (instance == null)
            return;

        // 落地尘土固定在落地位置，不跟随 Player 移动：
        // 保持挂在 VFX/Land 下，通过 LateUpdate 抵消父节点位移，不再移到 Runtime VFX。
        Vector3 spawnPosition = transform.position
            + new Vector3(landOffset.x, landOffset.y, 0f);
        AnchorLandFx(instance, spawnPosition);
        instance.Play();
    }

    private void Update()
    {
        KeepEffectsAnchored();
    }

    private void LateUpdate()
    {
        KeepEffectsAnchored();
    }

    private void KeepEffectsAnchored()
    {
        KeepJumpPuffAnchored();
        KeepLandEffectsAnchored();
        KeepBackDashAnchored();
        KeepWallJumpDustAnchored();
    }

    private void KeepJumpPuffAnchored()
    {
        if (!jumpPuffAnchored)
            return;

        // JumpPuffEffect 播放期间启用 SpriteRenderer，播完 Hide() 会关闭它。
        if (jumpPuff == null || jumpPuffRenderer == null || !jumpPuffRenderer.enabled)
        {
            jumpPuffAnchored = false;
            return;
        }
        jumpPuff.transform.position = jumpPuffWorldPosition;
    }

    private void KeepLandEffectsAnchored()
    {
        if (landAnchors.Count == 0)
            return;

        for (int i = landAnchors.Count - 1; i >= 0; i--)
        {
            LandAnchorEntry entry = landAnchors[i];
            if (entry.effect == null || !entry.effect.IsPlaying)
            {
                landAnchors.RemoveAt(i);
                continue;
            }
            entry.effect.transform.position = entry.worldPosition;
        }
    }

    private void KeepBackDashAnchored()
    {
        if (backDashAnchors.Count == 0)
            return;

        for (int i = backDashAnchors.Count - 1; i >= 0; i--)
        {
            BackDashAnchorEntry entry = backDashAnchors[i];
            if (entry.effect == null || !entry.effect.IsPlaying)
            {
                backDashAnchors.RemoveAt(i);
                continue;
            }
            entry.effect.transform.position = entry.worldPosition;
        }
    }

    private void KeepWallJumpDustAnchored()
    {
        if (wallJumpDustAnchors.Count == 0)
            return;

        for (int i = wallJumpDustAnchors.Count - 1; i >= 0; i--)
        {
            WallJumpDustAnchorEntry entry = wallJumpDustAnchors[i];
            if (entry.effect == null)
            {
                wallJumpDustAnchors.RemoveAt(i);
                continue;
            }
            entry.effect.transform.position = entry.worldPosition;
        }
    }

    private void AnchorLandFx(LandFxEffect instance, Vector3 worldPosition)
    {
        instance.transform.position = worldPosition;

        for (int i = 0; i < landAnchors.Count; i++)
        {
            if (landAnchors[i].effect == instance)
            {
                LandAnchorEntry entry = landAnchors[i];
                entry.worldPosition = worldPosition;
                landAnchors[i] = entry;
                return;
            }
        }

        landAnchors.Add(new LandAnchorEntry
        {
            effect = instance,
            worldPosition = worldPosition
        });
    }

    private void AnchorBackDashPuff(DashPuffEffect instance, Vector3 worldPosition)
    {
        instance.transform.position = worldPosition;

        for (int i = 0; i < backDashAnchors.Count; i++)
        {
            if (backDashAnchors[i].effect == instance)
            {
                BackDashAnchorEntry entry = backDashAnchors[i];
                entry.worldPosition = worldPosition;
                backDashAnchors[i] = entry;
                return;
            }
        }

        backDashAnchors.Add(new BackDashAnchorEntry
        {
            effect = instance,
            worldPosition = worldPosition
        });
    }

    private void AnchorWallJumpDust(DustPuff instance, Vector3 worldPosition)
    {
        instance.transform.position = worldPosition;
        wallJumpDustAnchors.Add(new WallJumpDustAnchorEntry
        {
            effect = instance,
            worldPosition = worldPosition
        });
    }

    /// <summary>
    /// 播放受伤反馈（HurtFx 预制体；由 H 键测试入口触发）。
    /// 死亡锁定期内忽略；非锁定期会先取消死亡残留，再从头播放受伤特效。
    /// </summary>
    public void PlayHurt()
    {
        if (deathFx != null && deathFx.IsDeathLocked)
            return;
        if (deathFx != null)
            deathFx.Cancel();
        if (hurtFx != null)
            hurtFx.Play();
    }

    /// <summary>
    /// 播放死亡反馈（DeathFx 预制体；由 K 键测试入口触发）。
    /// 死亡锁定期内忽略；触发前先取消正在播放的受伤特效，避免抢角色颜色。
    /// </summary>
    public void PlayDeath()
    {
        if (deathFx == null || deathFx.IsDeathLocked)
            return;
        if (hurtFx != null)
            hurtFx.Cancel();
        // DeathFx 保留在 Player/VFX/Death 分组中，由 DeathFxEffect 自己把世界位置锚定在触发点。
        deathFx.Play();
    }

    /// <summary>
    /// 初始化受伤 / 死亡特效。槽位引用的是 Player/VFX/Hurt、Player/VFX/Death 下的场景实例时直接复用；
    /// 仍引用预制体资产时才在运行时实例化一份，保持向后兼容。
    /// </summary>
    private void InitializeHurtDeathFx()
    {
        Player owner = GetComponentInParent<Player>();
        Transform playerRoot = owner != null ? owner.transform : transform;
        SpriteRenderer targetSprite = owner != null ? owner.GetComponentInChildren<SpriteRenderer>() : GetComponentInParent<SpriteRenderer>();
        if (targetSprite == null)
        {
            Debug.LogError("[PlayerVfx] 缺少玩家 SpriteRenderer，无法初始化受伤/死亡特效。");
            return;
        }

        if (hurtFxPrefab != null)
        {
            ActivateSceneInstance(hurtFxPrefab);
            if (hurtFxPrefab.gameObject.scene.IsValid())
            {
                hurtFx = hurtFxPrefab;
            }
            else
            {
                hurtFx = Instantiate(hurtFxPrefab, transform);
                hurtFx.name = "HurtFx";
                hurtFx.transform.localPosition = Vector3.zero;
                hurtFx.transform.localRotation = Quaternion.identity;
            }
            hurtFx.Initialize(targetSprite);
        }

        if (deathFxPrefab != null)
        {
            ActivateSceneInstance(deathFxPrefab);
            if (deathFxPrefab.gameObject.scene.IsValid())
            {
                deathFx = deathFxPrefab;
            }
            else
            {
                deathFx = Instantiate(deathFxPrefab, GetRuntimeRoot());
                deathFx.name = "DeathFx";
                deathFx.transform.localPosition = Vector3.zero;
                deathFx.transform.localRotation = Quaternion.identity;
            }
            deathFx.Initialize(targetSprite, playerRoot);
        }
    }

    private LandFxEffect GetLandFx(LandFxEffect prefab, List<LandFxEffect> pool)
    {
        for (int i = 0; i < pool.Count; i++)
        {
            LandFxEffect pooled = pool[i];
            if (pooled != null && !pooled.IsPlaying)
                return pooled;
        }

        // 从场景实例克隆到同一个 VFX/Land 分组，保持运行时层级仍在 Player/VFX 下；
        // 只有兜底使用纯资产引用时才放到 Runtime VFX。
        Transform parent = prefab.gameObject.scene.IsValid()
            ? prefab.transform.parent
            : GetRuntimeRoot();
        LandFxEffect instance = Instantiate(prefab, parent);
        instance.name = prefab.name;
        // 从隐藏的场景实例克隆出来时物体仍是 inactive，先唤醒一次 Awake 再切到池模式。
        if (!instance.gameObject.activeSelf)
            instance.gameObject.SetActive(true);
        instance.ConfigureForPool();
        pool.Add(instance);
        return instance;
    }

    private DashPuffEffect GetBackDashPuff()
    {
        for (int i = 0; i < backDashPool.Count; i++)
        {
            DashPuffEffect pooled = backDashPool[i];
            if (pooled != null && !pooled.IsPlaying)
                return pooled;
        }

        // 从场景实例克隆到同一个 VFX/Dash 分组，保持运行时层级仍在 Player/VFX 下；
        // 只有兜底使用纯资产引用时才放到 Runtime VFX。
        Transform parent = backDashPrefab.gameObject.scene.IsValid()
            ? backDashPrefab.transform.parent
            : GetRuntimeRoot();
        DashPuffEffect instance = Instantiate(backDashPrefab, parent);
        instance.name = "BackDashPuff";
        instance.ConfigureForPool();
        backDashPool.Add(instance);
        return instance;
    }

    /// <summary>
    /// 场景里的特效实例在编辑模式下保存为未激活，进入 Play 后需要先唤醒，
    /// 让各自脚本的 Awake / OnEnable 按原逻辑完成隐藏和初始化；槽位仍引用预制体资产时不做 SetActive。
    /// </summary>
    private static void ActivateSceneInstance(Component target)
    {
        if (target == null)
            return;

        GameObject targetObject = target.gameObject;
        if (targetObject.scene.IsValid() && !targetObject.activeSelf)
            targetObject.SetActive(true);
    }

    private Transform GetRuntimeRoot()
    {
        if (runtimeRoot == null)
        {
            GameObject root = new GameObject("Runtime VFX");
            runtimeRoot = root.transform;
        }
        return runtimeRoot;
    }

    private static void SetParticleEmission(ParticleSystem system, bool enabled)
    {
        if (system == null)
            return;
        ParticleSystem.EmissionModule emission = system.emission;
        emission.enabled = enabled;
    }
}