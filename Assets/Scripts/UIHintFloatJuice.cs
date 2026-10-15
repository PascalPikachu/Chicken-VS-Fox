using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(RectTransform))]
public sealed class UIHintFloatJuice : MonoBehaviour
{
    [InspectorName("启用提示浮动")]
    public bool floatEnabled = true;
    [InspectorName("上浮距离")]
    [Tooltip("Canvas 坐标单位，随 Canvas 一起缩放。只上浮，不低于编辑器中的原位置。")]
    [Min(0f)] public float floatDistance = 5f;
    [InspectorName("浮动完整周期")]
    [Tooltip("从原点上浮再回到原点所需的秒数。")]
    [Min(0.01f)] public float floatPeriod = 2.8f;

    private RectTransform rect;
    private Vector2 basePosition;
    private float elapsed;
    private bool captured;

    private void OnEnable()
    {
        if (!Application.isPlaying) return;
        rect = (RectTransform)transform;
        basePosition = rect.anchoredPosition;
        elapsed = 0f;
        captured = true;
    }

    private void Update()
    {
        if (!captured) return;
        if (!floatEnabled)
        {
            rect.anchoredPosition = basePosition;
            elapsed = 0f;
            return;
        }
        float period = Mathf.Max(0.01f, floatPeriod);
        elapsed = (elapsed + Time.unscaledDeltaTime) % period;
        float height = (1f - Mathf.Cos(elapsed / period * Mathf.PI * 2f)) * 0.5f;
        rect.anchoredPosition = basePosition + Vector2.up * (height * Mathf.Max(0f, floatDistance));
    }

    private void OnDisable()
    {
        if (captured && rect != null) rect.anchoredPosition = basePosition;
        captured = false;
    }
}
