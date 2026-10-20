using System.Collections.Generic;
using UnityEngine;

// Independent alpha-masked overlays run after artwork synchronization.
[DefaultExecutionOrder(1200)]
public sealed class FoxHitTint : MonoBehaviour
{
    private MobileBounceGame owner;
    private float remaining;
    private Material material;
    private readonly Dictionary<SpriteRenderer, SpriteRenderer> overlays = new Dictionary<SpriteRenderer, SpriteRenderer>();
    private readonly List<SpriteRenderer> sources = new List<SpriteRenderer>();

    public void Play(MobileBounceGame game)
    {
        owner = game;
        if (game == null || game.IsFoxBurning(gameObject)) { Clear(); return; }
        remaining = Mathf.Max(0f, game.foxHitFlashDuration);
        enabled = true;
    }

    private void LateUpdate()
    {
        if (owner == null || owner.IsFoxBurning(gameObject) || remaining <= 0f) { Clear(); return; }
        if (material == null)
        {
            Shader shader = Resources.Load<Shader>("FoxHitOverlay");
            if (shader == null) { Clear(); return; }
            material = new Material(shader);
        }
        foreach (SpriteRenderer overlay in overlays.Values)
            if (overlay != null) overlay.enabled = false;
        sources.Clear();
        GetComponentsInChildren<SpriteRenderer>(true, sources);
        float duration = Mathf.Max(.001f, owner.foxHitFlashDuration);
        float fade = Mathf.Clamp01(remaining / (duration * .5f));
        foreach (SpriteRenderer source in sources)
        {
            if (source == null || !source.enabled || source.forceRenderingOff ||
                !source.gameObject.activeInHierarchy || source.sprite == null || source.color.a <= 0f) continue;
            bool excluded = false;
            for (Transform part = source.transform; part != null && part != transform; part = part.parent)
                if (part.name == "Fox Hit Overlay" || part.name.Contains("Health Bar") ||
                    part.name.Contains("Burning Flame") || part.name.Contains("Hit Effect")) excluded = true;
            if (excluded) continue;
            if (!overlays.TryGetValue(source, out SpriteRenderer overlay) || overlay == null)
            {
                GameObject child = new GameObject("Fox Hit Overlay");
                child.layer = source.gameObject.layer;
                child.transform.SetParent(source.transform, false);
                overlay = child.AddComponent<SpriteRenderer>();
                overlays[source] = overlay;
            }
            overlay.sprite = source.sprite;
            overlay.sharedMaterial = material;
            overlay.flipX = source.flipX;
            overlay.flipY = source.flipY;
            overlay.drawMode = source.drawMode;
            overlay.size = source.size;
            overlay.tileMode = source.tileMode;
            overlay.maskInteraction = source.maskInteraction;
            overlay.sortingLayerID = source.sortingLayerID;
            overlay.sortingOrder = source.sortingOrder + 1;
            Color color = owner.foxHitFlashColor;
            color.a = source.color.a * Mathf.Clamp01(owner.foxHitFlashStrength) * fade;
            overlay.color = color;
            overlay.enabled = true;
        }
        remaining = Mathf.Max(0f, remaining - Time.unscaledDeltaTime);
    }

    public void Clear()
    {
        remaining = 0f;
        foreach (SpriteRenderer overlay in overlays.Values)
            if (overlay != null) overlay.enabled = false;
    }
    private void OnDisable() { Clear(); }
    private void OnDestroy() { if (material != null) Destroy(material); }
}
