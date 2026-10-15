using System.Collections;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
[RequireComponent(typeof(Slider))]
public class UISliderJuice : MonoBehaviour
{
    public bool juiceEnabled = true;
    [Min(0f)] public float moveDuration = 0.25f;
    [Min(0f)] public float handleBounceDuration = 0.18f;
    [Range(0f, 0.5f)] public float handleBounceAmount = 0.12f;

    private Slider slider;
    private Coroutine animation;
    private RectTransform handle;
    private Vector3 handleBaseScale;
    private bool initialized;
    private int targetValue;

    public void SetProgress(int value)
    {
        if (slider == null) slider = GetComponent<Slider>();
        value = Mathf.Clamp(value, 0, 40);
        if (initialized && value == targetValue) return;
        bool first = !initialized;
        targetValue = value;
        initialized = true;
        CancelAnimation();
        handle = slider.handleRect;
        if (handle != null) handleBaseScale = handle.localScale;
        if (first || !Application.isPlaying || !juiceEnabled || !isActiveAndEnabled
            || value <= slider.value)
        {
            SnapToTarget();
            return;
        }
        animation = StartCoroutine(AnimateProgress());
    }

    private IEnumerator AnimateProgress()
    {
        float start = slider.value;
        slider.wholeNumbers = false; // Fractional values are visual interpolation only.
        float elapsed = 0f;
        while (elapsed < moveDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / moveDuration);
            slider.SetValueWithoutNotify(Mathf.Lerp(start, targetValue, t * t * (3f - 2f * t)));
            yield return null;
        }
        SnapToTarget();
        elapsed = 0f;
        while (handle != null && elapsed < handleBounceDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / handleBounceDuration);
            float pulse = Mathf.Sin(t * Mathf.PI) * handleBounceAmount;
            handle.localScale = handleBaseScale * (1f + pulse);
            yield return null;
        }
        if (handle != null) handle.localScale = handleBaseScale;
        animation = null;
    }

    private void SnapToTarget()
    {
        if (slider == null) return;
        slider.wholeNumbers = true;
        slider.SetValueWithoutNotify(targetValue);
    }

    private void CancelAnimation()
    {
        if (animation != null) StopCoroutine(animation);
        animation = null;
        if (handle != null) handle.localScale = handleBaseScale;
    }

    private void Update()
    {
        if (!juiceEnabled && animation != null)
        {
            CancelAnimation();
            SnapToTarget();
        }
    }

    private void OnDisable()
    {
        CancelAnimation();
        if (initialized) SnapToTarget();
    }
}
