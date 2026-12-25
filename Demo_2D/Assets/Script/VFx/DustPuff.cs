using UnityEngine;

public class DustPuff : MonoBehaviour
{
    [SerializeField] private Sprite[] frames;

    [SerializeField] private float lifetime = 0.22f;
    [SerializeField] private float startScale = 0.2f;
    [SerializeField] private float endScale = 0.3f;

    [SerializeField, Range(0f, 1f)]
    private float fadeStart = 0.4f;

    private SpriteRenderer sr;
    private Color baseColor;
    private float age;
    private float sizeMultiplier = 1f; // 新增：大小倍率，默认 1

    // 新增：让生成这团尘土的代码设置它自己的大小倍率
    public void SetSizeMultiplier(float multiplier)
    {
        sizeMultiplier = Mathf.Max(0.01f, multiplier);
    }

    private void Start()
    {
        sr = GetComponent<SpriteRenderer>();

        if (sr == null)
        {
            Debug.LogError("DustPuff 需要挂在带 SpriteRenderer 的物体上");
            enabled = false;
            return;
        }

        if (frames == null || frames.Length == 0)
        {
            Debug.LogWarning("DustPuff: frames 还没有在 Inspector 里赋值");
            enabled = false;
            return;
        }

        baseColor = sr.color;
        sr.sprite = frames[0];

        // 修改：初始大小也乘上倍率
        float initialScale = startScale * sizeMultiplier;
        transform.localScale = new Vector3(initialScale, initialScale, 1f);

        age = 0f;
    }

    private void Update()
    {
        age += Time.deltaTime;

        // 0 → 1 的归一化进度
        float t = Mathf.Clamp01(age / Mathf.Max(0.01f, lifetime));

        // 按进度选当前帧
        int frameIndex = Mathf.Min(frames.Length - 1, Mathf.FloorToInt(t * frames.Length));
        sr.sprite = frames[frameIndex];

        // 修改：从小到大的过程也乘上倍率
        float scale = Mathf.Lerp(startScale, endScale, t) * sizeMultiplier;
        transform.localScale = new Vector3(scale, scale, 1f);

        // 过了 fadeStart 之后开始渐隐
        float alpha = 1f;
        if (t > fadeStart)
        {
            alpha = 1f - Mathf.InverseLerp(fadeStart, 1f, t);
        }

        Color c = baseColor;
        c.a = baseColor.a * alpha;
        sr.color = c;

        // 播完删除自己
        if (t >= 1f)
        {
            Destroy(gameObject);
        }
    }
}
