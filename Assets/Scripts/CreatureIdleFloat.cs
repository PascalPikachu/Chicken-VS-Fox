using UnityEngine;

// Breathing animation anchored at the artwork's bottom; gameplay and colliders stay unchanged.
public class CreatureIdleFloat : MonoBehaviour
{
    private MobileBounceGame owner;
    private Transform artwork;
    private SpriteRenderer source;
    private SpriteRenderer display;
    private float phase;
    private float idleAmplitudeFactor = 1f;
    private float idleSpeedFactor = 1f;
    private float hitRemaining;
    private float aimScale = 1f;
    private float fireElapsed = -1f;
    private float fireStartScale = 1f;
    private bool aimFacingRight;
    private bool hasAimFacing;

    public void SetPlayerAimFacing(Vector2 aimDirection)
    {
        if (owner == null || !owner.IsPlayerVisual(gameObject) || !owner.playerAimFacingEnabled) return;
        if (aimDirection.sqrMagnitude < 0.001f) return;
        // Signed angle from upwards: positive to the right, negative to the left.
        float angle = Mathf.Atan2(aimDirection.x, aimDirection.y) * Mathf.Rad2Deg;
        float threshold = Mathf.Clamp(owner.playerAimFacingAngle, 0f, 89f);
        if (Mathf.Abs(angle) < threshold || Mathf.Abs(angle) < 0.001f) return;
        aimFacingRight = angle > 0f;
        hasAimFacing = true;
    }

    public void PlayPlayerFire()
    {
        if (owner == null || !owner.playerAimJuiceEnabled || !owner.IsPlayerVisual(gameObject)) return;
        fireStartScale = aimScale;
        fireElapsed = 0f;
    }

    private void ApplyPlayerAimJuice(float bottom)
    {
        if (!owner.IsPlayerVisual(gameObject)) return;
        if (!owner.playerAimJuiceEnabled || !owner.CanAnimateCompanions)
        {
            aimScale = 1f;
            fireElapsed = -1f;
            return;
        }
        float dt = Time.timeScale > 0f ? Time.unscaledDeltaTime : 0f;
        float sway = 0f;
        if (fireElapsed >= 0f)
        {
            fireElapsed += dt;
            float squashTime = Mathf.Max(0f, owner.playerFireSquashDuration);
            float reboundTime = Mathf.Max(0f, owner.playerFireReboundDuration);
            if (squashTime > 0f && fireElapsed < squashTime)
            {
                float t = fireElapsed / squashTime;
                aimScale = Mathf.Lerp(fireStartScale, owner.playerFireSquashScale, 1f - (1f - t) * (1f - t));
            }
            else if (reboundTime > 0f && fireElapsed < squashTime + reboundTime)
            {
                float t = (fireElapsed - squashTime) / reboundTime;
                float envelope = (1f - t) * (1f - t);
                aimScale = 1f + (owner.playerFireSquashScale - 1f) * envelope * Mathf.Cos(t * Mathf.PI * 3f)
                    + owner.playerFireReboundAmount * Mathf.Sin(t * Mathf.PI * 2f) * envelope;
                sway = Mathf.Sin((fireElapsed - squashTime) * owner.playerFireSwayFrequency * Mathf.PI * 2f)
                    * owner.playerFireSwayAmplitude * envelope;
            }
            else
            {
                aimScale = 1f;
                fireElapsed = -1f;
            }
        }
        else
        {
            float target = owner.IsPlayerAiming ? Mathf.Max(1f, owner.playerAimScale) : 1f;
            float duration = owner.playerAimEnlargeDuration;
            aimScale = duration <= 0f ? target : Mathf.MoveTowards(aimScale, target,
                Mathf.Max(0.01f, owner.playerAimScale - 1f) * dt / duration);
        }
        Vector3 scale = artwork.localScale;
        scale.x *= aimScale;
        scale.y *= aimScale;
        artwork.localScale = scale;
        // Keep feet on the same baseline while scaling; sway is visual only.
        artwork.localPosition = new Vector3(sway / Mathf.Max(0.001f, Mathf.Abs(transform.lossyScale.x)),
            bottom * (1f - scale.y), 0f);
    }
    private readonly System.Collections.Generic.Dictionary<SpriteRenderer, Color> hitColors
        = new System.Collections.Generic.Dictionary<SpriteRenderer, Color>();

    public void PlayPlayerHit()
    {
        if (owner == null || !owner.playerHitJuiceEnabled || artwork == null) return;
        RestoreHitColors();
        foreach (SpriteRenderer renderer in artwork.GetComponentsInChildren<SpriteRenderer>(true))
            if (renderer != display) hitColors[renderer] = renderer.color;
        hitRemaining = owner.playerHitJuiceDuration;
    }

    private void RestoreHitColors()
    {
        foreach (var pair in hitColors) if (pair.Key != null) pair.Key.color = pair.Value;
        hitColors.Clear();
    }

    public void Initialize(MobileBounceGame game)
    {
        owner = game;
        source = GetComponent<SpriteRenderer>();
        GameObject visual = new GameObject("Creature Floating Artwork");
        artwork = visual.transform;
        artwork.SetParent(transform, false);
        // Only existing art children are moved: colliders and health widgets are added later.
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            Transform child = transform.GetChild(i);
            if (child != artwork)
                child.SetParent(artwork, false);
        }
        display = visual.AddComponent<SpriteRenderer>();
        if (source != null)
            source.forceRenderingOff = true;
        phase = Random.Range(0f, Mathf.PI * 2f);
        LateUpdate();
    }

    private void LateUpdate()
    {
        if (owner == null || artwork == null || source == null)
            return;
        // Preserve existing hit, digging, color and sorting code which uses the root renderer.
        source.forceRenderingOff = true;
        display.sprite = source.sprite;
        display.color = source.color;
        display.enabled = source.enabled;
        display.sharedMaterial = source.sharedMaterial;
        display.sortingLayerID = source.sortingLayerID;
        display.sortingOrder = source.sortingOrder;
        display.drawMode = source.drawMode;
        display.size = source.size;
        display.tileMode = source.tileMode;
        display.flipX = source.flipX;
        display.flipY = source.flipY;
        // Measure the undeformed art, including custom child sprites and noncentral pivots.
        artwork.localScale = Vector3.one;
        artwork.localPosition = Vector3.zero;
        float bottom = float.PositiveInfinity;
        float top = float.NegativeInfinity;
        foreach (SpriteRenderer renderer in artwork.GetComponentsInChildren<SpriteRenderer>())
        {
            if (!renderer.enabled || renderer.sprite == null)
                continue;
            Bounds bounds = renderer.localBounds;
            for (int x = 0; x < 2; x++)
            for (int y = 0; y < 2; y++)
            {
                Vector3 corner = new Vector3(x == 0 ? bounds.min.x : bounds.max.x,
                    y == 0 ? bounds.min.y : bounds.max.y, bounds.center.z);
                float localY = artwork.InverseTransformPoint(renderer.transform.TransformPoint(corner)).y;
                bottom = Mathf.Min(bottom, localY);
                top = Mathf.Max(top, localY);
            }
        }
        if (float.IsInfinity(bottom) || top - bottom < 0.001f)
            return;
        bool canIdle = owner.CanFloatCreature(gameObject);
        bool lowHealth = owner.IsFoxLowHealth(gameObject);
        float amplitudeFactor = lowHealth ? Mathf.Clamp01(owner.foxLowHealthIdleAmplitudeMultiplier) : 1f;
        float speedFactor = lowHealth ? Mathf.Clamp01(owner.foxLowHealthIdleSpeedMultiplier) : 1f;
        // Smooth changes and integrate phase so crossing the threshold never jumps the pose.
        float blend = 1f - Mathf.Exp(-12f * Time.deltaTime);
        idleAmplitudeFactor = Mathf.Lerp(idleAmplitudeFactor, amplitudeFactor, blend);
        idleSpeedFactor = Mathf.Lerp(idleSpeedFactor, speedFactor, blend);
        if (canIdle)
            phase = Mathf.Repeat(phase + Time.deltaTime * Mathf.PI * 2f
                * owner.creatureFloatFrequency * idleSpeedFactor, Mathf.PI * 2f);
        float heightChange = canIdle ? Mathf.Sin(phase) * owner.creatureFloatAmplitude * idleAmplitudeFactor : 0f;
        float scaleY = Mathf.Max(Mathf.Abs(transform.lossyScale.y), 0.001f);
        float stretch = Mathf.Max(0.1f, 1f + heightChange / (scaleY * (top - bottom)));
        artwork.localScale = new Vector3(1f, stretch, 1f);
        // bottom * stretch + compensation = bottom, so the feet do not bob.
        artwork.localPosition = new Vector3(0f, bottom * (1f - stretch), 0f);
        ApplyPlayerAimJuice(bottom);
        if (owner.IsPlayerVisual(gameObject) && owner.playerAimFacingEnabled && hasAimFacing)
        {
            Vector3 facingScale = artwork.localScale;
            facingScale.x = Mathf.Abs(facingScale.x) *
                (aimFacingRight == owner.playerArtworkFacesRight ? 1f : -1f);
            artwork.localScale = facingScale;
        }
        if (hitRemaining > 0f && owner.playerHitJuiceEnabled)
        {
            hitRemaining = Mathf.Max(0f, hitRemaining - Time.unscaledDeltaTime);
            float duration = Mathf.Max(0.001f, owner.playerHitJuiceDuration);
            float t = 1f - Mathf.Clamp01(hitRemaining / duration);
            float flash = owner.playerHitFlashStrength * (1f - t);
            Color color = Color.Lerp(source.color, owner.playerHitFlashColor, flash);
            color.a = source.color.a; display.color = color;
            foreach (var pair in hitColors)
                if (pair.Key != null)
                {
                    color = Color.Lerp(pair.Value, owner.playerHitFlashColor, flash);
                    color.a = pair.Value.a; pair.Key.color = color;
                }
            float time = duration - hitRemaining;
            Vector3 offset = new Vector3(Mathf.Sin(time * owner.playerHitShakeFrequency * Mathf.PI * 2f),
                Mathf.Sin(time * owner.playerHitShakeFrequency * Mathf.PI * 2.5f) * 0.35f, 0f)
                * owner.playerHitShakeAmplitude * (1f - t);
            Vector3 s = transform.lossyScale;
            artwork.localPosition += new Vector3(offset.x / Mathf.Max(Mathf.Abs(s.x), 0.001f),
                offset.y / Mathf.Max(Mathf.Abs(s.y), 0.001f), 0f);
            if (hitRemaining == 0f) RestoreHitColors();
        }
        else if (hitColors.Count > 0)
        {
            hitRemaining = 0f;
            RestoreHitColors();
        }
        GetComponent<BattleArtworkAdjustment>()?.ApplyTo(artwork);
    }

    private void OnDisable() { RestoreHitColors(); hitRemaining = 0f; }
}
