using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[DisallowMultipleComponent]
[RequireComponent(typeof(Button))]
public class UIButtonJuice : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
    IPointerDownHandler, IPointerUpHandler, ISubmitHandler
{
    [Header("按钮 Juice")]
    public bool juiceEnabled = true;
    [Tooltip("只播放悬停放大和移开恢复，不播放按压或点击回弹。")]
    public bool hoverOnly;
    [Min(0.01f)] public float hoverScale = 1.04f;
    [Min(0.01f)] public float pressedScale = 0.95f;
    [Min(0f)] public float hoverDuration = 0.12f;
    [Min(0f)] public float pressDuration = 0.07f;
    [Min(0f)] public float releaseDuration = 0.18f;
    [Tooltip("松开时的回弹强度，0 为无回弹。")]
    [Min(0f)] public float reboundStrength = 1.2f;

    private Button button;
    private Vector3 baseScale;
    private bool captured;
    private bool hovering;
    private bool pressed;
    private Coroutine animation;

    private void OnEnable()
    {
        if (!Application.isPlaying) return;
        button = GetComponent<Button>();
        baseScale = transform.localScale;
        captured = true;
        hovering = pressed = false;
    }

    private bool CanAnimate => Application.isPlaying && captured && juiceEnabled
        && button != null && button.IsInteractable();

    public void OnPointerEnter(PointerEventData eventData)
    {
        hovering = true;
        if (!pressed && CanAnimate) Animate(hoverScale, hoverDuration, false);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        hovering = false;
        if (!pressed && CanAnimate) Animate(1f, hoverDuration, false);
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (hoverOnly) return;
        if (eventData.button != PointerEventData.InputButton.Left || !CanAnimate) return;
        pressed = true;
        Animate(pressedScale, pressDuration, false);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (hoverOnly) return;
        if (eventData.button != PointerEventData.InputButton.Left) return;
        pressed = false;
        if (CanAnimate) Animate(hovering ? hoverScale : 1f, releaseDuration, true);
    }

    public void OnSubmit(BaseEventData eventData)
    {
        if (hoverOnly) return;
        if (CanAnimate) Animate(1f, releaseDuration, true);
    }

    private void Animate(float multiplier, float duration, bool rebound)
    {
        if (animation != null) StopCoroutine(animation);
        animation = StartCoroutine(Tween(baseScale * multiplier, duration, rebound));
    }

    private IEnumerator Tween(Vector3 target, float duration, bool rebound)
    {
        Vector3 start = transform.localScale;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float eased;
            if (rebound)
            {
                float u = t - 1f;
                eased = 1f + (reboundStrength + 1f) * u * u * u + reboundStrength * u * u;
            }
            else eased = t * t * (3f - 2f * t);
            transform.localScale = Vector3.LerpUnclamped(start, target, eased);
            yield return null;
        }
        transform.localScale = target;
        animation = null;
    }

    private void Update()
    {
        if (captured && (!juiceEnabled || button == null || !button.IsInteractable())) ResetVisual();
    }

    private void ResetVisual()
    {
        if (animation != null) StopCoroutine(animation);
        animation = null;
        if (captured) transform.localScale = baseScale;
        pressed = hovering = false;
    }

    private void OnDisable()
    {
        ResetVisual();
        captured = false;
    }
}
