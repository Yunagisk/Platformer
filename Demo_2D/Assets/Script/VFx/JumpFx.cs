using UnityEngine;

/// <summary>
/// 起跳喷射尘土与上升拖尾，挂在 JumpFx 预制体根节点上。
/// </summary>
public class JumpFx : MonoBehaviour
{
    [SerializeField] private ParticleSystem dustRight;
    [SerializeField] private ParticleSystem dustLeft;
    [SerializeField] private ParticleSystem trail;

    [SerializeField] private int dustRightCount = 20;
    [SerializeField] private int dustLeftCount = 20;
    [Tooltip("斜向跳时，在水平移动的反方向额外增加的粒子数量（0 = 不额外增加）")]
    [SerializeField] private int diagonalOppositeDustCount = 8;
    [Tooltip("起跳后拖尾持续发射的时间（秒），越小拖尾越短")]
    [SerializeField] private float trailDuration = 0.15f;

    public void Initialize()
    {
        if (dustRight != null)
        {
            dustRight.Play();
            SetEmission(dustRight, false);
        }
        if (dustLeft != null)
        {
            dustLeft.Play();
            SetEmission(dustLeft, false);
        }
        if (trail != null)
        {
            trail.Play();
            SetEmission(trail, false);
        }
    }

    /// <summary>
    /// 起跳瞬间调用：左右喷射固定数量粒子；斜向跳时在反方向补粒子，并清空/开启拖尾。
    /// </summary>
    public void Play(float horizontalVelocity)
    {
        int rightCount = dustRightCount;
        int leftCount = dustLeftCount;

        // 斜向跳：向右跳时在左侧（反方向）多补粒子，向左跳时在右侧多补
        if (horizontalVelocity > 0.01f)
        {
            leftCount += diagonalOppositeDustCount;
        }
        else if (horizontalVelocity < -0.01f)
        {
            rightCount += diagonalOppositeDustCount;
        }

        if (dustRight != null)
            dustRight.Emit(rightCount);
        if (dustLeft != null)
            dustLeft.Emit(leftCount);

        if (trail != null)
        {
            trail.Clear();
            SetEmission(trail, true);
        }
    }

    /// <summary>
    /// 每帧更新拖尾：开始下落或超过拖尾持续时间后关闭 Emission。
    /// </summary>
    public void UpdateTrail(float elapsed, float verticalVelocity)
    {
        if (trail == null)
            return;

        if (verticalVelocity <= 0f || elapsed >= trailDuration)
            SetEmission(trail, false);
    }

    private static void SetEmission(ParticleSystem system, bool enabled)
    {
        ParticleSystem.EmissionModule emission = system.emission;
        emission.enabled = enabled;
    }
}