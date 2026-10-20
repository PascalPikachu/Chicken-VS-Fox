using UnityEngine;

[ExecuteAlways]
public class EnemyHealthBarArt : MonoBehaviour
{
    [Header("血条美术：留空时使用下面同名子节点的 Sprite")]
    public Sprite backgroundSprite;
    public Sprite fillSprite;
    public Sprite damageSprite;
    public Color backgroundTint = Color.white;
    public Color fillTint = Color.white;
    public Color damageTint = new Color(1f, .7f, .2f, 1f);
    [Header("世界尺寸与位置")]
    [Min(.01f)] public float widthMultiplier = 1f;
    [Min(.001f)] public float height = .07f;
    public Vector3 positionOffset;
    [Header("扣血残留层")]
    public bool showDamageTrail = true;
    [Min(0f)] public float damageDelay = .1f;
    [Min(0f)] public float damageDuration = .25f;

    private Transform fill;
    private Transform trail;
    private bool initialized;
    private float trailingRatio = 1f;
    private float previousRatio = 1f;
    private float wait;
    private float damageStartRatio = 1f;
    private float damageElapsed;

    public void Initialize()
    {
        EnsureArt();
        fill = transform.Find("Fill");
        trail = transform.Find("Damage Fill");
        trailingRatio = previousRatio = Mathf.Clamp01(fill.localScale.x);
        damageStartRatio = trailingRatio;
        damageElapsed = wait = 0f;
        initialized = true;
    }

    private void OnEnable() { if (!Application.isPlaying) EnsureArt(); }
    private void OnValidate() { if (!Application.isPlaying) EnsureArt(); }

    private void EnsureArt()
    {
        SpriteRenderer background = GetPart("Background");
        SpriteRenderer foreground = GetPart("Fill");
        SpriteRenderer damage = GetPart("Damage Fill");
        if (backgroundSprite != null) { background.sprite = backgroundSprite; background.color = backgroundTint; }
        if (fillSprite != null) { foreground.sprite = fillSprite; foreground.color = fillTint; }
        if (damageSprite != null) damage.sprite = damageSprite;
        else if (damage.sprite == null) damage.sprite = foreground.sprite;
        damage.color = damageTint;
        damage.enabled = showDamageTrail;
        // Unit-size sliced rendering keeps imported sprite PPU from changing bar dimensions.
        foreach (SpriteRenderer renderer in new[] { background, foreground, damage })
        {
            renderer.drawMode = SpriteDrawMode.Sliced;
            renderer.size = Vector2.one;
        }
        background.sortingOrder = 0;
        damage.sortingOrder = 1;
        foreground.sortingOrder = 2;
    }

    private SpriteRenderer GetPart(string name)
    {
        Transform part = transform.Find(name);
        if (part == null)
        {
            part = new GameObject(name).transform;
            part.SetParent(transform, false);
        }
        SpriteRenderer renderer = part.GetComponent<SpriteRenderer>();
        return renderer != null ? renderer : part.gameObject.AddComponent<SpriteRenderer>();
    }

    private void LateUpdate()
    {
        if (!Application.isPlaying || !initialized || fill == null || trail == null) return;
        float ratio = Mathf.Clamp01(fill.localScale.x);
        if (ratio < previousRatio)
        {
            wait = damageDelay;
            damageStartRatio = Mathf.Max(trailingRatio, previousRatio);
            trailingRatio = damageStartRatio;
            damageElapsed = 0f;
        }
        if (ratio > previousRatio) trailingRatio = ratio;
        previousRatio = ratio;
        if (wait > 0f) wait -= Time.deltaTime;
        else
        {
            damageElapsed += Time.deltaTime;
            float progress = damageDuration <= 0f ? 1f : Mathf.Clamp01(damageElapsed / damageDuration);
            float eased = 1f - (1f - progress) * (1f - progress);
            trailingRatio = Mathf.Lerp(damageStartRatio, ratio, eased);
        }
        trailingRatio = Mathf.Max(ratio, trailingRatio);
        trail.localScale = new Vector3(trailingRatio, 1f, 1f);
        trail.localPosition = new Vector3(-(1f - trailingRatio) * .5f, 0f, -.005f);
        trail.GetComponent<SpriteRenderer>().enabled = showDamageTrail;
    }
}
