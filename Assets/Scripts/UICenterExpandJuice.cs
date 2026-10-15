using System;
using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class UICenterExpandJuice : MonoBehaviour
{
    [InspectorName("启用中心展开动画")] public bool juiceEnabled = true;
    [InspectorName("展开与收回时间")]
    [Min(0f)] public float duration = 0.16f;
    private Vector3 baseScale;
    private bool captured, closing;
    private CanvasGroup group;
    private bool baseInteractable, baseBlocksRaycasts;
    private Coroutine tween;

    private void Capture()
    {
        if (captured) return;
        baseScale = transform.localScale;
        group = GetComponent<CanvasGroup>();
        if (group == null) group = gameObject.AddComponent<CanvasGroup>();
        baseInteractable = group.interactable;
        baseBlocksRaycasts = group.blocksRaycasts;
        captured = true;
    }

    public void Open()
    {
        Capture();
        if (tween != null) StopCoroutine(tween);
        closing = false;
        transform.localScale = juiceEnabled ? Vector3.zero : baseScale;
        tween = StartCoroutine(Animate(true, null));
    }

    public void Close(Action completed)
    {
        if (closing) return;
        Capture();
        if (tween != null) StopCoroutine(tween);
        closing = true;
        tween = StartCoroutine(Animate(false, completed));
    }

    private IEnumerator Animate(bool opening, Action completed)
    {
        group.interactable = false;
        group.blocksRaycasts = true;
        float seconds = juiceEnabled ? Mathf.Max(0f, duration) : 0f;
        Vector3 from = transform.localScale;
        Vector3 to = opening ? baseScale : Vector3.zero;
        float elapsed = 0f;
        while (elapsed < seconds)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / seconds));
            transform.localScale = Vector3.LerpUnclamped(from, to, t);
            yield return null;
        }
        transform.localScale = to;
        tween = null;
        if (opening) group.interactable = baseInteractable;
        completed?.Invoke();
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        tween = null;
        if (captured)
        {
            transform.localScale = baseScale;
            if (group != null)
            {
                group.interactable = baseInteractable;
                group.blocksRaycasts = baseBlocksRaycasts;
            }
        }
        captured = closing = false;
    }
}
