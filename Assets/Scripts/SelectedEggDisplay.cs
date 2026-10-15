using UnityEngine;

// Presentation only: no collider, health, attack or inventory behavior.
public class SelectedEggDisplay : MonoBehaviour
{
    [Tooltip("关闭后可直接在这个运行时小鸡的 Transform 中调试 Scale，代码不再覆盖。永久设置请修改素材库中的小鸡。")]
    public bool useConfiguredScale = true;
    private MobileBounceGame owner;
    private Transform target;
    private Sprite chosenSprite;
    private SpriteRenderer image;
    private int slotIndex;
    private MobileBounceCanvasUI.CompanionStates appearance;
    private float idlePhase;
    public bool ArrivalPending { get; set; }
    public Bounds VisualBounds => image != null ? image.bounds : new Bounds(transform.position, Vector3.one);

    public void Initialize(MobileBounceGame game, Transform hen, Sprite sprite, int index,
        MobileBounceCanvasUI.CompanionStates settings = null)
    {
        owner = game;
        target = hen;
        chosenSprite = sprite;
        slotIndex = index;
        appearance = settings;
        image = GetComponent<SpriteRenderer>();
        if (image == null)
            image = gameObject.AddComponent<SpriteRenderer>();
        LateUpdate();
    }

    private void LateUpdate()
    {
        if (owner == null || target == null || image == null)
            return;
        SpriteRenderer template = appearance != null && appearance.companionTemplate != null
            ? appearance.companionTemplate.GetComponentInChildren<SpriteRenderer>(true) : null;
        image.sprite = owner.selectedEggDisplaySprite != null ? owner.selectedEggDisplaySprite
            : appearance != null && appearance.companionSprite != null ? appearance.companionSprite
            : template != null ? template.sprite : chosenSprite;
        image.enabled = owner.showSelectedEggDisplay && image.sprite != null && !ArrivalPending;
        image.color = owner.selectedEggDisplayColor * (appearance != null ? appearance.companionColor : Color.white);
        if (template != null && appearance.companionSprite == null && owner.selectedEggDisplaySprite == null)
            image.color *= template.color;
        image.sortingOrder = owner.selectedEggDisplaySortingOrder;
        bool onRight = slotIndex % 2 == 0;
        int sideIndex = slotIndex / 2;
        // Mirroring across the Y axis turns a left-side chick toward the hen.
        image.flipX = (template != null && template.flipX) ^ (!onRight && owner.selectedEggDisplayFlipLeft);
        image.flipY = template != null && template.flipY;
        Vector3 offset = onRight ? owner.selectedEggDisplayOffset : owner.selectedEggDisplayLeftOffset;
        offset.x += GetSpacingOffset(onRight);
        if (appearance != null) offset += appearance.companionOffset;
        transform.position = target.position + offset;
        transform.rotation = Quaternion.identity;
        if (image.sprite != null && useConfiguredScale)
        {
            Vector2 bounds = image.sprite.bounds.size;
            Vector2 size = appearance != null ? appearance.companionSize : Vector2.one;
            Vector3 visualScale;
            // Library transforms are preview-only. Normalize the sprite to configured dimensions.
            visualScale = new Vector3(Mathf.Abs(size.x) / Mathf.Max(bounds.x, 0.001f),
                Mathf.Abs(size.y) / Mathf.Max(bounds.y, 0.001f), 1f);
            // Each left/right pair shares a size, progressively smaller farther from the hen.
            float reduction = sideIndex * Mathf.Max(0f, owner.selectedEggDisplaySizeDecreasePerPair);
            float minimum = Mathf.Max(0.01f, owner.selectedEggDisplayMinimumSize);
            visualScale.x *= Mathf.Max(minimum, owner.selectedEggDisplaySize.x - reduction);
            visualScale.y *= Mathf.Max(minimum, owner.selectedEggDisplaySize.y - reduction);
            // Breathing changes body height, rather than lifting the feet off the common ground.
            bool useIndividualIdle = appearance != null && appearance.overrideCompanionIdle;
            float frequency = Mathf.Max(0f, useIndividualIdle ? appearance.floatFrequency : owner.selectedEggFloatFrequency);
            float amplitude = Mathf.Max(0f, useIndividualIdle ? appearance.floatAmplitude : owner.selectedEggFloatAmplitude);
            float height = bounds.y * visualScale.y;
            bool animate = owner.selectedEggIdleEnabled && owner.CanAnimateCompanions
                && frequency > 0f && amplitude > 0f;
            if (animate) idlePhase = Mathf.Repeat(idlePhase + Time.deltaTime * Mathf.PI * 2f * frequency, Mathf.PI * 2f);
            float breathing = animate ? Mathf.Sin(idlePhase) * Mathf.Min(amplitude, height * 0.9f) : 0f;
            visualScale.y = Mathf.Max(height * 0.1f, height + breathing) / Mathf.Max(bounds.y, 0.001f);
            Vector3 parentScale = target.lossyScale;
            transform.localScale = new Vector3(visualScale.x / Mathf.Max(Mathf.Abs(parentScale.x), 0.001f),
                visualScale.y / Mathf.Max(Mathf.Abs(parentScale.y), 0.001f), 1f);
        }
        if (image.sprite != null)
        {
            Bounds spriteBounds = image.sprite.bounds;
            float bottom = image.flipY ? -spriteBounds.max.y : spriteBounds.min.y;
            Vector3 worldScale = transform.lossyScale;
            float renderedBottom = worldScale.y >= 0f ? bottom * worldScale.y
                : (image.flipY ? -spriteBounds.min.y : spriteBounds.max.y) * worldScale.y;
            // Offset Y is the foot/ground height, independent of sprite pivot and perspective size.
            transform.position = target.position + offset - Vector3.up * renderedBottom;
        }
    }

    private float GetSpacingOffset(bool onRight)
    {
        if (slotIndex < 2) return 0f;
        SelectedEggDisplay[] siblings = target.GetComponentsInChildren<SelectedEggDisplay>(true);
        float position = 0f;
        SelectedEggDisplay previous = null;
        for (int index = onRight ? 0 : 1; index <= slotIndex; index += 2)
        {
            SelectedEggDisplay current = null;
            foreach (SelectedEggDisplay sibling in siblings)
                if (sibling.target == target && sibling.slotIndex == index)
                {
                    current = sibling;
                    break;
                }
            if (current == null) continue;
            if (previous != null)
            {
                Vector2 previousEdges = previous.GetHorizontalEdges();
                Vector2 currentEdges = current.GetHorizontalEdges();
                float gap = Mathf.Max(0f, owner.selectedEggDisplaySpacing);
                position += onRight ? previousEdges.y + gap - currentEdges.x
                    : previousEdges.x - gap - currentEdges.y;
            }
            previous = current;
        }
        return position;
    }

    // Compute from configuration, rather than last frame's transforms, to avoid layout lag.
    private Vector2 GetHorizontalEdges()
    {
        SpriteRenderer template = appearance != null && appearance.companionTemplate != null
            ? appearance.companionTemplate.GetComponentInChildren<SpriteRenderer>(true) : null;
        Sprite sprite = owner.selectedEggDisplaySprite != null ? owner.selectedEggDisplaySprite
            : appearance != null && appearance.companionSprite != null ? appearance.companionSprite
            : template != null ? template.sprite : chosenSprite;
        if (sprite == null) return Vector2.zero;
        Bounds bounds = sprite.bounds;
        float scale = transform.lossyScale.x;
        if (useConfiguredScale)
        {
            float width = appearance != null ? Mathf.Abs(appearance.companionSize.x) : 1f;
            float reduction = (slotIndex / 2) * Mathf.Max(0f, owner.selectedEggDisplaySizeDecreasePerPair);
            scale = width * Mathf.Max(Mathf.Max(0.01f, owner.selectedEggDisplayMinimumSize),
                owner.selectedEggDisplaySize.x - reduction) / Mathf.Max(bounds.size.x, 0.001f);
        }
        bool flip = (template != null && template.flipX)
            ^ (slotIndex % 2 != 0 && owner.selectedEggDisplayFlipLeft);
        float a = (flip ? -bounds.max.x : bounds.min.x) * scale;
        float b = (flip ? -bounds.min.x : bounds.max.x) * scale;
        return new Vector2(Mathf.Min(a, b), Mathf.Max(a, b));
    }
}
