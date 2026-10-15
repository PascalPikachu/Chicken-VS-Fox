using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public sealed class UIArtifactPickupFlight : MonoBehaviour
{
    private RectTransform rect, canvasRect;
    private Canvas canvas;
    private Vector2 start, startSize;
    private SelectedEggDisplay companion;

    public void Capture(Image source, Canvas parentCanvas)
    {
        canvas = parentCanvas;
        canvasRect = canvas.GetComponent<RectTransform>();
        rect = gameObject.AddComponent<RectTransform>();
        rect.SetParent(canvasRect, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * 0.5f;
        Image image = gameObject.AddComponent<Image>();
        image.sprite = source.sprite;
        image.color = source.color;
        image.material = source.material;
        image.preserveAspect = true;
        image.raycastTarget = false;
        Camera uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        Vector2 screen = RectTransformUtility.WorldToScreenPoint(uiCamera,
            source.rectTransform.TransformPoint(source.rectTransform.rect.center));
        start = ScreenToCanvas(screen);
        Vector3[] corners = new Vector3[4];
        source.rectTransform.GetWorldCorners(corners);
        Vector2 a = ScreenToCanvas(RectTransformUtility.WorldToScreenPoint(uiCamera, corners[0]));
        Vector2 b = ScreenToCanvas(RectTransformUtility.WorldToScreenPoint(uiCamera, corners[2]));
        startSize = new Vector2(Mathf.Abs(b.x - a.x), Mathf.Abs(b.y - a.y));
        rect.localPosition = start;
        rect.sizeDelta = startSize;
        rect.SetAsLastSibling();
    }

    private Vector2 ScreenToCanvas(Vector2 screen)
    {
        Camera camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, camera, out Vector2 local);
        return local;
    }

    public void FlyTo(SelectedEggDisplay target, float duration, float arcHeight)
    {
        companion = target;
        companion.ArrivalPending = true;
        StartCoroutine(Flight(Mathf.Max(0.01f, duration), Mathf.Max(0f, arcHeight)));
    }

    private IEnumerator Flight(float duration, float height)
    {
        float elapsed = 0f;
        while (elapsed < duration && companion != null)
        {
            Camera camera = Camera.main;
            if (camera == null) break;
            Bounds bounds = companion.VisualBounds;
            Vector2 destination = ScreenToCanvas(camera.WorldToScreenPoint(bounds.center));
            Vector2 bottom = ScreenToCanvas(camera.WorldToScreenPoint(bounds.min));
            Vector2 top = ScreenToCanvas(camera.WorldToScreenPoint(bounds.max));
            Vector2 endSize = new Vector2(Mathf.Abs(top.x - bottom.x), Mathf.Abs(top.y - bottom.y));
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            rect.localPosition = Vector2.Lerp(start, destination, t) + Vector2.up * (4f * height * t * (1f - t));
            rect.sizeDelta = Vector2.Lerp(startSize, endSize, t);
            yield return null;
        }
        if (companion != null) companion.ArrivalPending = false;
        Destroy(gameObject);
    }

    private void OnDestroy() { if (companion != null) companion.ArrivalPending = false; }
}
