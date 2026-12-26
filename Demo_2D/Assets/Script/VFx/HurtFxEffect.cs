using UnityEngine;

/// <summary>
/// 受伤特效（预制体版）：对应官方 Knight/Effects/Damage Effect。
/// 预制体内包含 Hit Pt 1 / Hit Pt 2 / Leak 三个 ParticleSystem、Hit Crack 序列帧和角色白闪层；
/// 由 PlayerVfx 在 Player/VFX/Hurt 下直接复用场景实例并调用 Initialize(SpriteRenderer)，之后通过 Play() / Cancel() 驱动。
/// 所有粒子参数、缩放和排序都在预制体里直接调整，本脚本只负责裂纹切帧、白闪和受击闪烁时序。
/// </summary>
public class HurtFxEffect : MonoBehaviour
{
    [Header("粒子层（Hit Pt 1 / Hit Pt 2 / Leak）")]
    [SerializeField] private ParticleSystem[] hurtParticles;

    [Header("冲击裂纹（Hit Crack）")]
    [SerializeField] private SpriteRenderer hitCrackRenderer;
    [SerializeField] private Sprite[] hitCrackFrames;
    [SerializeField] private float hitCrackFps = 20f;

    [Header("角色白闪")]
    [SerializeField] private SpriteRenderer flashRenderer;
    [SerializeField] private Color flashColor = new Color(1f, 0.98f, 0.94f, 1f);
    [SerializeField] private float flashDuration = 0.09f;

    [Header("受击闪烁")]
    [Tooltip("白闪开始后，角色进入明暗闪烁的时间点（秒）")]
    [SerializeField] private float blinkStart = 0.09f;
    [Tooltip("受击闪烁结束并恢复角色原色的时间（秒）")]
    [SerializeField] private float recoverTime = 0.45f;
    [SerializeField] private float blinkInterval = 0.06f;
    [Range(0f, 1f)]
    [Tooltip("闪烁暗态的透明度")]
    [SerializeField] private float blinkAlpha = 0.35f;

    private SpriteRenderer targetSprite;
    private Color originalSpriteColor = Color.white;
    private bool hasOriginalColor;
    private bool initialized;
    private bool playing;
    private float elapsed;
    private bool crackActive;

    private bool flashActive;
    private float flashElapsed;
    private float flashPlayDuration;

    public bool IsPlaying => playing;

    private void Awake()
    {
        if (flashRenderer != null)
            flashRenderer.enabled = false;
        HideOverlays();
        StopParticles(true);
    }

    /// <summary>
    /// 由 PlayerVfx 在实例化后调用：注入角色 SpriteRenderer，按角色显示比例缩放根节点并接管白闪层。
    /// </summary>
    public void Initialize(SpriteRenderer sprite)
    {
        targetSprite = sprite;
        if (targetSprite == null)
        {
            Debug.LogError("[HurtFxEffect] 缺少玩家 SpriteRenderer，无法初始化受伤特效。");
            enabled = false;
            return;
        }

        originalSpriteColor = targetSprite.color;
        hasOriginalColor = true;

        float fxScale = Mathf.Abs(targetSprite.transform.lossyScale.y);
        if (fxScale < 0.01f)
            fxScale = 0.63f;
        transform.localScale = Vector3.one * fxScale;

        if (flashRenderer != null)
        {
            // 跟随角色 SpriteRenderer 所在 Transform，尺寸、翻转与当前动画帧自动保持一致。
            flashRenderer.transform.SetParent(targetSprite.transform, false);
            flashRenderer.transform.localPosition = Vector3.zero;
            flashRenderer.transform.localRotation = Quaternion.identity;
            flashRenderer.transform.localScale = Vector3.one;
        }

        initialized = true;
        Cancel();
    }

    /// <summary>
    /// 播放一次受伤反馈；重复触发会先清空当前裂纹、白闪和粒子再从头播放。
    /// </summary>
    public void Play()
    {
        if (!initialized)
            return;

        Cancel();

        playing = true;
        elapsed = 0f;
        crackActive = hitCrackRenderer != null && hitCrackFrames != null && hitCrackFrames.Length > 0;
        if (crackActive)
        {
            hitCrackRenderer.sprite = hitCrackFrames[0];
            hitCrackRenderer.enabled = true;
        }

        PlayParticles();
        StartFlash(flashDuration);
    }

    /// <summary>
    /// 立即停止并清理受伤特效，恢复角色原色（由 PlayerVfx 在死亡触发前调用）。
    /// </summary>
    public void Cancel()
    {
        playing = false;
        elapsed = 0f;
        crackActive = false;

        flashActive = false;
        if (flashRenderer != null)
            flashRenderer.enabled = false;

        HideOverlays();
        StopParticles(true);
        RestoreSpriteColor();
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        UpdateFlash(dt);

        if (!playing)
            return;

        elapsed += dt;

        if (crackActive && hitCrackRenderer != null)
        {
            int frame = hitCrackFps > 0f
                ? Mathf.FloorToInt(elapsed * hitCrackFps)
                : hitCrackFrames.Length;
            if (frame >= hitCrackFrames.Length)
            {
                hitCrackRenderer.enabled = false;
                crackActive = false;
            }
            else
            {
                hitCrackRenderer.sprite = hitCrackFrames[frame];
            }
        }

        if (elapsed < blinkStart)
        {
            // 白闪覆盖期间保持原图 alpha。
        }
        else if (elapsed < recoverTime)
        {
            float interval = Mathf.Max(0.0001f, blinkInterval);
            int phase = Mathf.FloorToInt((elapsed - blinkStart) / interval);
            SetSpriteAlpha((phase & 1) == 0 ? 1f : blinkAlpha);
        }
        else
        {
            RestoreSpriteColor();
            playing = false;
            HideOverlays();
        }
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
        // 前段保持白色剪影，末段快速收掉，避免整段线性淡出显得发灰。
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
    }

    private void PlayParticles()
    {
        if (hurtParticles == null)
            return;
        for (int i = 0; i < hurtParticles.Length; i++)
        {
            ParticleSystem ps = hurtParticles[i];
            if (ps == null)
                continue;
            ps.Clear(true);
            ps.Play(true);
        }
    }

    private void StopParticles(bool clear)
    {
        if (hurtParticles == null)
            return;
        for (int i = 0; i < hurtParticles.Length; i++)
        {
            ParticleSystem ps = hurtParticles[i];
            if (ps == null)
                continue;
            if (clear)
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            else
                ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
    }

    private void OnDisable()
    {
        Cancel();
    }
}