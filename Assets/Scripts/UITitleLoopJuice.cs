using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(RectTransform))]
public sealed class UITitleLoopJuice : MonoBehaviour
{
    [InspectorName("启用标题循环动画")]
    public bool juiceEnabled = true;
    [InspectorName("最大放大倍率")]
    [Min(1f)] public float enlargedScale = 1.06f;
    [InspectorName("呼吸半周期时间")]
    [Tooltip("从最小到最大所需时间，完整呼吸周期为这个数值的两倍。")]
    [Min(0.01f)] public float enlargeDuration = 1.4f;
    [InspectorName("最小缩小倍率")]
    [Range(0.5f, 1f)] public float compressedScale = 0.97f;
    [InspectorName("左右旋转幅度")]
    [Tooltip("围绕原始角度左右摆动的角度，设为 0 关闭旋转。")]
    [Min(0f)] public float rotationAmplitude = 2f;
    [InspectorName("左右旋转周期")]
    [Min(0.01f)] public float rotationPeriod = 3.6f;
    [InspectorName("左右偏移幅度")]
    [Tooltip("Canvas 坐标单位；0 表示不左右移动。")]
    [Min(0f)] public float horizontalAmplitude = 0f;
    [InspectorName("左右偏移周期")]
    [Min(0.01f)] public float horizontalPeriod = 3.6f;
    [InspectorName("上下浮动幅度")]
    [Tooltip("Canvas 坐标单位；0 表示不上下移动。")]
    [Min(0f)] public float verticalAmplitude = 0f;
    [InspectorName("上下浮动周期")]
    [Min(0.01f)] public float verticalPeriod = 4f;

    private RectTransform rect;
    private Vector3 baseScale;
    private Vector2 basePosition;
    private Quaternion baseRotation;
    private float elapsed;
    private bool captured;

    private void OnEnable()
    {
        if (!Application.isPlaying) return;
        rect = (RectTransform)transform;
        baseScale = rect.localScale;
        basePosition = rect.anchoredPosition;
        baseRotation = rect.localRotation;
        elapsed = 0f;
        captured = true;
    }

    private void Update()
    {
        if (!captured) return;
        if (!juiceEnabled)
        {
            Restore();
            elapsed = 0f;
            return;
        }
        elapsed += Time.unscaledDeltaTime;
        float large = Mathf.Max(1f, enlargedScale);
        float small = Mathf.Clamp(compressedScale, 0.5f, 1f);
        // Start at the authored size, then smoothly breathe without overshoot.
        float range = large - small;
        float phase = range > 0.0001f ? Mathf.Asin(Mathf.Clamp((2f - large - small) / range, -1f, 1f)) : 0f;
        float wave = Mathf.Sin(elapsed * Mathf.PI / Mathf.Max(0.01f, enlargeDuration) + phase);
        float scale = Mathf.Lerp(small, large, (wave + 1f) * 0.5f);
        rect.localScale = baseScale * scale;
        rect.anchoredPosition = basePosition + Vector2.right *
            (Mathf.Sin(elapsed * Mathf.PI * 2f / Mathf.Max(0.01f, horizontalPeriod)) * horizontalAmplitude)
            + Vector2.up * (Mathf.Sin(elapsed * Mathf.PI * 2f / Mathf.Max(0.01f, verticalPeriod)) * verticalAmplitude);
        float angle = Mathf.Sin(elapsed * Mathf.PI * 2f / Mathf.Max(0.01f, rotationPeriod)) * rotationAmplitude;
        rect.localRotation = baseRotation * Quaternion.Euler(0f, 0f, angle);
    }

    private void Restore()
    {
        if (!captured || rect == null) return;
        rect.localScale = baseScale;
        rect.anchoredPosition = basePosition;
        rect.localRotation = baseRotation;
    }

    private void OnDisable() { Restore(); captured = false; }
}
