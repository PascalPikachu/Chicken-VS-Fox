using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class StartScreenClickAnywhere : MonoBehaviour
{
    [InspectorName("开始界面渐隐时间")]
    [Tooltip("点击后整个主界面渐隐，完成后才开始游戏；设为 0 立即开始。")]
    [Min(0f)] public float fadeDuration = 0.45f;
    private Action start;
    private int enabledFrame;
    private CanvasGroup fadeGroup;
    private float originalAlpha;
    private bool originalInteractable, originalBlocksRaycasts;
    private bool captured;
    public Func<bool> IsStartBlocked;
    private int suppressThroughFrame;
    private bool pressedOnUI;
    private readonly System.Collections.Generic.List<RaycastResult> pointerHits = new System.Collections.Generic.List<RaycastResult>();

    public void SuppressStartClick() { suppressThroughFrame = Time.frameCount + 2; }

    private bool PointerIsOverButton(Vector2 position)
    {
        if (EventSystem.current == null) return false;
        pointerHits.Clear();
        EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = position }, pointerHits);
        foreach (RaycastResult hit in pointerHits)
            if (hit.gameObject != null && hit.gameObject.GetComponentInParent<Button>() != null) return true;
        return false;
    }

    public void Bind(Action callback)
    {
        StopAllCoroutines();
        RestoreGroup();
        fadeGroup = GetComponent<CanvasGroup>();
        if (fadeGroup == null) fadeGroup = gameObject.AddComponent<CanvasGroup>();
        originalAlpha = fadeGroup.alpha;
        originalInteractable = fadeGroup.interactable;
        originalBlocksRaycasts = fadeGroup.blocksRaycasts;
        captured = true;
        start = callback;
        enabledFrame = Time.frameCount;
    }
    private void OnEnable() { enabledFrame = Time.frameCount; }
    private void Update()
    {
        if (!Application.isPlaying || Time.frameCount <= enabledFrame + 1 || start == null) return;
        bool pressed = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
        pressed |= Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame;
        bool touch = Touchscreen.current != null &&
            (Touchscreen.current.primaryTouch.press.isPressed || Touchscreen.current.primaryTouch.press.wasReleasedThisFrame);
        Vector2 position = touch ? Touchscreen.current.primaryTouch.position.ReadValue() :
            Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
        if (pressed) pressedOnUI = (IsStartBlocked?.Invoke() ?? false) || PointerIsOverButton(position);
        bool released = Mouse.current != null && Mouse.current.leftButton.wasReleasedThisFrame;
        released |= Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasReleasedThisFrame;
        if (!released) return;
        bool blocked = pressedOnUI || Time.frameCount <= suppressThroughFrame ||
            (IsStartBlocked?.Invoke() ?? false) || PointerIsOverButton(position);
        pressedOnUI = false;
        if (blocked) return;
        Action callback = start;
        start = null;
        StartCoroutine(FadeThenStart(callback));
    }

    private IEnumerator FadeThenStart(Action callback)
    {
        if (fadeGroup != null)
        {
            fadeGroup.interactable = false;
            fadeGroup.blocksRaycasts = true;
        }
        float duration = Mathf.Max(0f, fadeDuration);
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
            if (fadeGroup != null) fadeGroup.alpha = originalAlpha * (1f - t);
            yield return null;
        }
        if (fadeGroup != null) fadeGroup.alpha = 0f;
        callback?.Invoke();
    }

    private void RestoreGroup()
    {
        if (!captured || fadeGroup == null) return;
        fadeGroup.alpha = originalAlpha;
        fadeGroup.interactable = originalInteractable;
        fadeGroup.blocksRaycasts = originalBlocksRaycasts;
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        start = null;
        RestoreGroup();
    }
}
