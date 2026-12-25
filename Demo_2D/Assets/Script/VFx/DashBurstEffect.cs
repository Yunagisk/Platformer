using UnityEngine;

/// <summary>
/// 官方普通冲刺的 Dash Burst 特效：播放 Dash Effect 的 8 帧精灵动画
/// （25 fps、单次播放、约 0.32 秒），播放完隐藏自身。
/// </summary>
public class DashBurstEffect : MonoBehaviour
{
    [Header("引用")]
    [SerializeField] private SpriteRenderer spriteRenderer;

    [Header("帧动画")]
    [SerializeField] private Sprite[] frames;
    [SerializeField] private float framesPerSecond = 25f;

    [Header("颜色")]
    [Tooltip("官方 Dash Burst 的精灵颜色为纯白 (1, 1, 1, 1)")]
    [SerializeField] private Color tint = Color.white;

    private float timer;
    private int frameIndex = -1;
    private bool playing;
    private Vector3 startLocalPosition;
    private float driftDistance;
    private float driftDirection;
    private float playDuration;

    private void Awake()
    {
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();
        ApplyTint();
        Hide();
    }

    /// <summary>
    /// 在相对父节点的局部坐标播放一次冲刺爆发。
    /// localPosition：相对父节点（Player）的局部坐标；
    /// direction：冲刺方向（+1 向右，-1 向左）；size：整体缩放倍率；
    /// driftDistance：播放过程中沿冲刺方向额外移动的距离（正值向前拉开，负值向角色方向回收）。
    /// </summary>
    public void Play(Vector3 localPosition, float direction, float size, float driftDistance = 0f)
    {
        if (spriteRenderer == null || frames == null || frames.Length == 0)
            return;

        startLocalPosition = localPosition;
        driftDirection = direction < 0f ? -1f : 1f;
        this.driftDistance = driftDistance;
        playDuration = framesPerSecond > 0f ? frames.Length / framesPerSecond : 0f;

        transform.localPosition = localPosition;
        float scale = Mathf.Abs(size);
        transform.localScale = new Vector3(scale, scale, 1f);
        spriteRenderer.flipX = direction < 0f;

        ApplyTint();
        timer = 0f;
        frameIndex = 0;
        playing = true;
        spriteRenderer.sprite = frames[0];
        spriteRenderer.enabled = true;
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
        if (playDuration > 0f)
        {
            float progress = Mathf.Clamp01(timer / playDuration);
            transform.localPosition = startLocalPosition
                + new Vector3(driftDirection * driftDistance * progress, 0f, 0f);
        }
        int nextFrame = Mathf.FloorToInt(timer * framesPerSecond);

        if (nextFrame >= frames.Length)
        {
            Hide();
            return;
        }

        if (nextFrame != frameIndex)
        {
            frameIndex = nextFrame;
            spriteRenderer.sprite = frames[frameIndex];
        }
    }
}