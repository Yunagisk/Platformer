using UnityEngine;

/// <summary>
/// 死亡特效（预制体版）：对应官方 Knight/Hero Death。
/// 预制体内包含 Particle Wave / Shade Particles / Ash L / Ash R 四个 ParticleSystem、
/// Death Crack 与 Hit Crack 两组序列帧，以及角色白闪层。
/// 由 PlayerVfx 在 Player/VFX/Death 下直接复用场景实例并调用 Initialize(SpriteRenderer, Transform)，
/// Play() 时记录触发位置并在 LateUpdate 抵消父节点位移，使特效留在 VFX/Death 下同时固定在世界空间；时序结束后恢复角色原色。
/// </summary>
public class DeathFxEffect : MonoBehaviour
{
    [Header("粒子层（Particle Wave / Shade Particles / Ash L / Ash R）")]
    [SerializeField] private ParticleSystem[] deathParticles;

    [Header("裂纹序列帧")]
    [Tooltip("Hit Crack：hit_crack_simple 三帧")]
    [SerializeField] private SpriteRenderer hitCrackRenderer;
    [Tooltip("Death Crack：low_health_hit0003 起播")]
    [SerializeField] private SpriteRenderer deathCrackRenderer;
    [SerializeField] private Sprite[] hitCrackFrames;
    [SerializeField] private Sprite[] deathCrackFrames;
    [SerializeField] private float hitCrackFps = 20f;
    [SerializeField] private float deathCrackFps = 12f;
    [Tooltip("Death Crack 从序列帧的第几帧开始播放；官方为 low_health_hit0003（索引 3）")]
    [SerializeField] private int deathCrackStartFrame = 3;

    [Header("角色白闪 / 淡出")]
    [SerializeField] private SpriteRenderer flashRenderer;
    [SerializeField] private Color flashColor = new Color(1f, 0.98f, 0.94f, 1f);
    [SerializeField] private float flashDuration = 0.20f;
    [SerializeField] private float playerFadeStart = 0.04f;
    [SerializeField] private float playerFadeDuration = 0.16f;
    [Tooltip("角色淡出后恢复显示的时间（秒）")]
    [SerializeField] private float restoreTime = 2.20f;

    [Header("时序")]
    [Tooltip("从死亡开始计时，到该时间点停止所有死亡粒子发射（秒）")]
    [SerializeField] private float ashEmissionTime = 0.85f;
    [Tooltip("死亡锁定时长：期间忽略重复死亡，并忽略受伤触发（秒）")]
    [SerializeField] private float lockTime = 1.60f;

    private SpriteRenderer targetSprite;
    private Transform playerRoot;
    private Color originalSpriteColor = Color.white;
    private bool hasOriginalColor;
    private float fxScale = 0.63f;
    private bool initialized;
    private bool worldAnchored;
    private Vector3 worldAnchorPosition;

    private bool deathActive;
    private bool deathLocked;
    private bool deathBaseAlphaLocked;
    private float deathElapsed;
    private bool deathHitCrackActive;
    private bool deathCrackActive;
    private bool deathEmissionStopped;

    private bool flashActive;
    private float flashElapsed;
    private float flashPlayDuration;

    public bool IsDeathLocked => deathLocked;
    public bool IsPlaying => deathActive;

    private void Awake()
    {
        if (flashRenderer != null)
            flashRenderer.enabled = false;
        HideOverlays();
        StopParticles(true);
    }

    /// <summary>
    /// 由 PlayerVfx 在实例化后调用：注入角色 SpriteRenderer 与玩家根节点，接管白闪层。
    /// </summary>
    public void Initialize(SpriteRenderer sprite, Transform ownerRoot)
    {
        targetSprite = sprite;
        playerRoot = ownerRoot != null ? ownerRoot : transform;

        if (targetSprite == null)
        {
            Debug.LogError("[DeathFxEffect] 缺少玩家 SpriteRenderer，无法初始化死亡特效。");
            enabled = false;
            return;
        }

        originalSpriteColor = targetSprite.color;
        hasOriginalColor = true;

        fxScale = Mathf.Abs(targetSprite.transform.lossyScale.y);
        if (fxScale < 0.01f)
            fxScale = 0.63f;

        if (flashRenderer != null)
        {
            flashRenderer.transform.SetParent(targetSprite.transform, false);
            flashRenderer.transform.localPosition = Vector3.zero;
            flashRenderer.transform.localRotation = Quaternion.identity;
            flashRenderer.transform.localScale = Vector3.one;
        }

        initialized = true;
        Cancel();
    }

    /// <summary>
    /// 播放一次死亡反馈。死亡锁定期内忽略重复触发。
    /// </summary>
    public void Play()
    {
        if (!initialized || deathLocked)
            return;

        Cancel();

        // 死亡位置固定在触发瞬间的玩家位置，不跟随角色移动；
        // 根节点仍留在 Player/VFX/Death 下，由 LateUpdate 抵消父节点位移。
        worldAnchorPosition = playerRoot != null ? playerRoot.position : transform.position;
        transform.rotation = Quaternion.identity;
        transform.localScale = Vector3.one * fxScale;
        transform.position = worldAnchorPosition;
        worldAnchored = true;

        deathActive = true;
        deathLocked = true;
        deathBaseAlphaLocked = true;
        deathElapsed = 0f;
        deathEmissionStopped = false;

        deathHitCrackActive = hitCrackRenderer != null && hitCrackFrames != null && hitCrackFrames.Length > 0;
        if (deathHitCrackActive)
        {
            hitCrackRenderer.sprite = hitCrackFrames[0];
            hitCrackRenderer.enabled = true;
        }

        deathCrackActive = deathCrackRenderer != null && deathCrackFrames != null && deathCrackFrames.Length > 0;
        if (deathCrackActive)
        {
            int startIndex = Mathf.Clamp(deathCrackStartFrame, 0, deathCrackFrames.Length - 1);
            deathCrackRenderer.sprite = deathCrackFrames[startIndex];
            deathCrackRenderer.enabled = true;
        }

        PlayParticles();
        StartFlash(flashDuration);
    }

    /// <summary>
    /// 立即停止并清理死亡特效，解除锁定并恢复角色原色（受伤或重复触发前由 PlayerVfx 调用）。
    /// </summary>
    public void Cancel()
    {
        worldAnchored = false;
        deathActive = false;
        deathLocked = false;
        deathBaseAlphaLocked = false;
        deathHitCrackActive = false;
        deathCrackActive = false;
        deathEmissionStopped = false;
        deathElapsed = 0f;

        flashActive = false;
        if (flashRenderer != null)
            flashRenderer.enabled = false;

        HideOverlays();
        StopParticles(true);
        RestoreSpriteColor();
    }

    private void LateUpdate()
    {
        if (!worldAnchored)
            return;

        // 父节点（Player/VFX/Death）会随角色移动，每帧把世界位置拉回触发点，
        // 这样运行时 Hierarchy 也始终保留在 VFX/Death 分组里。
        transform.position = worldAnchorPosition;
    }

    private void Update()
    {
        if (worldAnchored)
            transform.position = worldAnchorPosition;

        float dt = Time.deltaTime;
        UpdateFlash(dt);

        if (!deathActive)
            return;

        deathElapsed += dt;

        if (deathElapsed >= lockTime)
            deathLocked = false;

        if (deathHitCrackActive && hitCrackRenderer != null)
        {
            int frame = hitCrackFps > 0f
                ? Mathf.FloorToInt(deathElapsed * hitCrackFps)
                : hitCrackFrames.Length;
            if (frame >= hitCrackFrames.Length)
            {
                hitCrackRenderer.enabled = false;
                deathHitCrackActive = false;
            }
            else
            {
                hitCrackRenderer.sprite = hitCrackFrames[frame];
            }
        }

        if (deathCrackActive && deathCrackRenderer != null)
        {
            int frame = deathCrackFps > 0f
                ? deathCrackStartFrame + Mathf.FloorToInt(deathElapsed * deathCrackFps)
                : deathCrackFrames.Length;
            if (frame < 0 || frame >= deathCrackFrames.Length)
            {
                deathCrackRenderer.enabled = false;
                deathCrackActive = false;
            }
            else
            {
                deathCrackRenderer.sprite = deathCrackFrames[frame];
            }
        }

        if (!deathEmissionStopped && deathElapsed >= ashEmissionTime)
        {
            deathEmissionStopped = true;
            StopEmitting();
        }

        if (deathBaseAlphaLocked)
        {
            if (deathElapsed < playerFadeStart)
            {
                SetSpriteAlpha(1f);
            }
            else if (deathElapsed < playerFadeStart + playerFadeDuration)
            {
                float t = Mathf.InverseLerp(playerFadeStart,
                    playerFadeStart + playerFadeDuration, deathElapsed);
                SetSpriteAlpha(1f - t);
            }
            else if (deathElapsed < restoreTime)
            {
                SetSpriteAlpha(0f);
            }
            else
            {
                RestoreSpriteColor();
                deathBaseAlphaLocked = false;
            }
        }

        bool anyOverlay = deathHitCrackActive || deathCrackActive;
        if (!anyOverlay && !deathBaseAlphaLocked && !deathLocked)
            deathActive = false;
    }

    private void StartFlash(float duration)
    {
        if (flashRenderer == null || targetSprite == null)
            return;

        flashElapsed = 0f;
        flashPlayDuration = Mathf.Max(0.01f, duration);
        flashActive = true;
        flashRenderer.enabled = true;
        SyncFlashSprite();
        UpdateFlashVisual(0f);
    }

    private void UpdateFlash(float dt)
    {
        if (!flashActive || flashRenderer == null)
            return;

        flashElapsed += dt;
        if (flashElapsed >= flashPlayDuration)
        {
            flashActive = false;
            flashRenderer.enabled = false;
            return;
        }

        SyncFlashSprite();
        float t = Mathf.Clamp01(flashElapsed / flashPlayDuration);
        float alpha = 1f - t * t;
        UpdateFlashVisual(alpha);
    }

    private void SyncFlashSprite()
    {
        if (targetSprite == null || flashRenderer == null)
            return;
        flashRenderer.sprite = targetSprite.sprite;
        flashRenderer.flipX = targetSprite.flipX;
        flashRenderer.flipY = targetSprite.flipY;
    }

    private void UpdateFlashVisual(float alpha)
    {
        if (flashRenderer == null)
            return;
        flashRenderer.color = new Color(flashColor.r, flashColor.g, flashColor.b, Mathf.Clamp01(alpha));
    }

    private void SetSpriteAlpha(float alpha)
    {
        if (targetSprite == null || !hasOriginalColor)
            return;
        Color c = originalSpriteColor;
        c.a = originalSpriteColor.a * Mathf.Clamp01(alpha);
        targetSprite.color = c;
    }

    private void RestoreSpriteColor()
    {
        if (targetSprite != null && hasOriginalColor)
            targetSprite.color = originalSpriteColor;
    }

    private void HideOverlays()
    {
        if (hitCrackRenderer != null)
            hitCrackRenderer.enabled = false;
        if (deathCrackRenderer != null)
            deathCrackRenderer.enabled = false;
    }

    private void PlayParticles()
    {
        if (deathParticles == null)
            return;
        for (int i = 0; i < deathParticles.Length; i++)
        {
            ParticleSystem ps = deathParticles[i];
            if (ps == null)
                continue;
            ps.Clear(true);
            ps.Play(true);
        }
    }

    private void StopParticles(bool clear)
    {
        if (deathParticles == null)
            return;
        for (int i = 0; i < deathParticles.Length; i++)
        {
            ParticleSystem ps = deathParticles[i];
            if (ps == null)
                continue;
            if (clear)
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            else
                ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
    }

    private void StopEmitting()
    {
        if (deathParticles == null)
            return;
        for (int i = 0; i < deathParticles.Length; i++)
        {
            ParticleSystem ps = deathParticles[i];
            if (ps == null)
                continue;
            ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
    }

    private void OnDisable()
    {
        Cancel();
    }
}