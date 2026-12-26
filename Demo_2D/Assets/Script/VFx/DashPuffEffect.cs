using UnityEngine;

/// <summary>
/// 官方地面白冲额外生成的 BackdashTriple Effect 中的 Hero Dash Puff：
/// 8 帧 dash_puff 精灵动画（20 fps、单次播放），由 Player 在冲刺起点生成，
/// 播放完自动隐藏并销毁自身。
/// </summary>
public class DashPuffEffect : MonoBehaviour
{
    [Header("引用")]
    [SerializeField] private SpriteRenderer spriteRenderer;

    [Header("帧动画")]
    [SerializeField] private Sprite[] frames;
    [SerializeField] private float framesPerSecond = 20f;

    [Header("颜色")]
    [Tooltip("官方 Hero Dash Puff 的 tk2dSprite 颜色为纯白 (1, 1, 1, 1)")]
    [SerializeField] private Color tint = Color.white;

    [Header("播放结束")]
    [Tooltip("播放完最后一帧后销毁整个物体（非池化时使用；池化实例由 ConfigureForPool 关闭）")]
    [SerializeField] private bool destroyWhenFinished = true;

    /// <summary>
    /// 当前是否正在播放，供对象池筛选可复用的实例。
    /// </summary>
    public bool IsPlaying => playing;

    private float timer;
    private int frameIndex = -1;
    private bool playing;

    private void Awake()
    {
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();
        ApplyTint();
        Hide();
    }

    /// <summary>
    /// 在当前物体位置播放一次 Dash Puff。
    /// direction：冲刺方向（+1 向右，-1 向左；官方向右冲时水平翻转，向左冲时不翻转）；
    /// size：整体缩放倍率（绝对值）。
    /// </summary>
    public void Play(float direction, float size)
    {
        if (spriteRenderer == null || frames == null || frames.Length == 0)
        {
            Hide();
            if (destroyWhenFinished)
                Destroy(gameObject);
            return;
        }

        float scale = Mathf.Abs(size);
        transform.localScale = new Vector3(scale, scale, 1f);
        spriteRenderer.flipX = direction > 0f;

        ApplyTint();
        timer = 0f;
        frameIndex = 0;
        playing = true;
        spriteRenderer.sprite = frames[0];
        spriteRenderer.enabled = true;
    }

    /// <summary>
    /// 把实例切换为对象池复用模式：播放结束后只隐藏，不销毁自身。
    /// </summary>
    public void ConfigureForPool()
    {
        destroyWhenFinished = false;
        Hide();
    }

    public void Hide()
    {
        playing = false;
        frameIndex = -1;
        if (spriteRenderer != null)
            spriteRenderer.enabled = false;
    }

    private void ApplyTint()
    {
        if (spriteRenderer != null)
            spriteRenderer.color = tint;
    }

    private void Update()
    {
        if (!playing)
            return;

        timer += Time.deltaTime;
        int nextFrame = framesPerSecond > 0f ? Mathf.FloorToInt(timer * framesPerSecond) : frames.Length;

        if (nextFrame >= frames.Length)
        {
            Hide();
            if (destroyWhenFinished)
                Destroy(gameObject);
            return;
        }

        if (nextFrame != frameIndex)
        {
            frameIndex = nextFrame;
            spriteRenderer.sprite = frames[frameIndex];
        }
    }
}
