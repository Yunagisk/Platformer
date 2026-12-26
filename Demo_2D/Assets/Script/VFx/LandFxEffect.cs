using UnityEngine;

/// <summary>
/// 落地尘土特效：一个预制体里同时包含 B（后层）和 F（前层）两个 ParticleSystem。
/// 播放一次后隐藏，可切换为对象池模式复用。
/// </summary>
public class LandFxEffect : MonoBehaviour
{
    [Header("粒子层（B 在后、F 在前）")]
    [SerializeField] private ParticleSystem[] layers;

    [Header("播放结束")]
    [Tooltip("播放完所有粒子后销毁整个物体（非池化时使用；池化实例由 ConfigureForPool 关闭）")]
    [SerializeField] private bool destroyWhenFinished = true;

    public bool IsPlaying => playing;

    private float remaining;
    private bool playing;

    private void Awake()
    {
        if (layers == null)
            layers = GetComponentsInChildren<ParticleSystem>(true);

        remaining = CalculateDuration();
        Hide();
    }

    /// <summary>
    /// 播放一次轻/重落地尘土。调用前由 PlayerVfx 设置好世界坐标。
    /// </summary>
    public void Play()
    {
        if (layers == null || layers.Length == 0)
        {
            if (destroyWhenFinished)
                Destroy(gameObject);
            return;
        }

        gameObject.SetActive(true);
        for (int i = 0; i < layers.Length; i++)
        {
            ParticleSystem ps = layers[i];
            if (ps == null)
                continue;
            ps.Clear(true);
            ps.Play(true);
        }

        remaining = CalculateDuration();
        playing = true;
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
        if (layers != null)
        {
            for (int i = 0; i < layers.Length; i++)
            {
                ParticleSystem ps = layers[i];
                if (ps == null)
                    continue;
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }
        gameObject.SetActive(false);
    }

    private float CalculateDuration()
    {
        float longest = 0f;
        if (layers == null)
            return longest;

        for (int i = 0; i < layers.Length; i++)
        {
            ParticleSystem ps = layers[i];
            if (ps == null)
                continue;

            ParticleSystem.MainModule main = ps.main;
            float maxLifetime = main.startLifetime.constantMax;
            longest = Mathf.Max(longest, main.duration + maxLifetime);
        }
        return longest;
    }

    private void Update()
    {
        if (!playing)
            return;

        remaining -= Time.deltaTime;
        if (remaining > 0f)
            return;

        Hide();
        if (destroyWhenFinished)
            Destroy(gameObject);
    }
}