using UnityEngine;

// Applies library settings to a visual child; the gameplay root and colliders do not move.
[DefaultExecutionOrder(50)]
public class BattleArtworkAdjustment : MonoBehaviour
{
    public MobileBounceVisualLibrary.BattleArtEntry settings;
    private SpriteRenderer source;
    private SpriteRenderer display;

    public void ApplyTo(Transform artwork)
    {
        if (settings == null || artwork == null) return;
        Vector3 parentScale = transform.lossyScale;
        Vector3 offset = settings.visualOffset;
        artwork.localPosition += new Vector3(offset.x / Mathf.Max(0.001f, Mathf.Abs(parentScale.x)),
            offset.y / Mathf.Max(0.001f, Mathf.Abs(parentScale.y)), offset.z);
        Vector3 scale = artwork.localScale;
        artwork.localScale = new Vector3(scale.x * Mathf.Max(0.001f, settings.sizeMultiplier.x),
            scale.y * Mathf.Max(0.001f, settings.sizeMultiplier.y), scale.z);
    }

    private void LateUpdate()
    {
        if (settings == null || GetComponent<CreatureIdleFloat>() != null) return;
        if (display == null && settings.visualOffset == Vector3.zero && settings.sizeMultiplier == Vector2.one) return;
        if (source == null) source = GetComponent<SpriteRenderer>();
        if (source == null) return;
        if (display == null)
        {
            GameObject child = new GameObject("Library Artwork Adjustment");
            child.transform.SetParent(transform, false);
            display = child.AddComponent<SpriteRenderer>();
        }
        source.forceRenderingOff = true;
        display.sprite = source.sprite;
        display.color = source.color;
        display.enabled = source.enabled;
        display.sharedMaterial = source.sharedMaterial;
        display.sortingLayerID = source.sortingLayerID;
        display.sortingOrder = source.sortingOrder;
        display.flipX = source.flipX;
        display.flipY = source.flipY;
        display.drawMode = source.drawMode;
        display.size = source.size;
        display.tileMode = source.tileMode;
        display.transform.localPosition = Vector3.zero;
        display.transform.localScale = Vector3.one;
        ApplyTo(display.transform);
    }
}
