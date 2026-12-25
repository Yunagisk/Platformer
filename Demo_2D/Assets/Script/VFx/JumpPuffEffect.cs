using UnityEngine;

/// <summary>
/// 官方 Jump Puff 的 5 帧精灵动画：起跳时从第 0 帧开始，
/// 按水平速度旋转精灵，播放完后隐藏自身。
/// </summary>
public class JumpPuffEffect : MonoBehaviour
{
    [Header("引用")]
    [SerializeField] private SpriteRenderer spriteRenderer;

    [Header("帧动画")]
    [SerializeField] private Sprite[] frames;
    [SerializeField] private float framesPerSecond = 20f;

    [Header("颜色")]
    [Tooltip("官方 Jump Puff 的 tk2dSprite 颜色：0.2770, 0.3066, 0.4485, 1")]
    [SerializeField] private Color tint = new Color(0.27703288f, 0.30660126f, 0.44852942f, 1f);

    [Header("倾斜角度")]
    [Tooltip("水平速度对旋转角度的系数，官方为 -3")]
    [SerializeField] private float anglePerHorizontalSpeed = -3f;
    [Tooltip("静止起跳时的基础角度，官方为 2.6")]
    [SerializeField] private float baseAngle = 2.6f;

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

    public void Play(float horizontalVelocity)
    {
        if (spriteRenderer == null || frames == null || frames.Length == 0)
            return;

        ApplyTint();
        transform.localEulerAngles = new Vector3(
            0f,
            0f,
            horizontalVelocity * anglePerHorizontalSpeed + baseAngle
        );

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