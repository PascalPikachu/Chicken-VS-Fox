using UnityEngine;
using UnityEngine.UI;

[ExecuteAlways]
public class MobileBounceVisualLibrary : MonoBehaviour
{
    [SerializeField, HideInInspector] private bool referenceScalesInitialized;

    private static readonly string[] TemplateNames =
    {
        "Player", "Egg", "Fire Egg", "Snow Egg", "Iron Egg", "Thunder Egg", "Sun Egg", "Baby Egg", "Split Egg", "Split Egg Left", "Split Egg Right", "Split Egg Burst", "Thunder Arc", "Sunlight Beam", "Enemy Projectile",
        "Normal Enemy", "Shooter Enemy", "Dash Enemy", "Digging Fox", "Tank Enemy", "Boss", "Boss Landing Effect", "Chest", "Health Potion",
        "Dark Grid Cell", "Light Grid Cell", "Burning Flame", "Snow Egg Shard", "Iron Hit Effect", "Health Gain Icon",
        "Enemy Health Bar", "Chest Health Bar", "Boss Health Bar", "Turn Progress Slider", "Boss Turn Marker", "Player Heart", "Player Heart 75", "Player Heart 50", "Player Heart 25", "Player Heart Lost", "Game Background"
    };

    private void OnEnable()
    {
        EnsureTemplates();
    }

    private void OnValidate()
    {
        EnsureTemplates();
        SyncImagePreviewRenderers();
    }

    private void Update()
    {
        if (!Application.isPlaying)
            SyncImagePreviewRenderers();
    }

    private void EnsureTemplates()
    {
        if (Application.isPlaying)
            return;

        Transform oldBrickTemplate = transform.Find("Brick");
        if (oldBrickTemplate != null && transform.Find("Normal Enemy") == null)
            oldBrickTemplate.name = "Normal Enemy";

        Transform oldHealthBar = transform.Find("Health Bar");
        if (oldHealthBar != null && transform.Find("Enemy Health Bar") == null)
            oldHealthBar.name = "Enemy Health Bar";

        for (int i = 0; i < TemplateNames.Length; i++)
        {
            if (transform.Find(TemplateNames[i]) != null)
                continue;

            GameObject template = new GameObject(TemplateNames[i]);
            template.transform.SetParent(transform, false);
            template.transform.localPosition = new Vector3((i % 5) * 1.6f, -(i / 5) * 1.5f, 0f);
            MobileBounceGame game = FindFirstObjectByType<MobileBounceGame>();
            template.transform.localScale = game != null
                ? game.GetVisualTemplateScale(TemplateNames[i])
                : GetFallbackScale(TemplateNames[i]);
            SpriteRenderer renderer = template.AddComponent<SpriteRenderer>();
            renderer.sprite = CreateSpriteFor(TemplateNames[i]);
            renderer.color = GetColorFor(TemplateNames[i]);
            renderer.sortingOrder = 200;
        }

        if (!referenceScalesInitialized)
        {
            MobileBounceGame game = FindFirstObjectByType<MobileBounceGame>();
            for (int i = 0; i < TemplateNames.Length; i++)
            {
                Transform template = transform.Find(TemplateNames[i]);
                if (template == null)
                    continue;

                template.localScale = game != null
                    ? game.GetVisualTemplateScale(TemplateNames[i])
                    : GetFallbackScale(TemplateNames[i]);
            }

            referenceScalesInitialized = true;
        }

        string[] healthBarTemplateNames = { "Enemy Health Bar", "Chest Health Bar", "Boss Health Bar" };
        for (int i = 0; i < healthBarTemplateNames.Length; i++)
        {
            Transform healthBar = transform.Find(healthBarTemplateNames[i]);
            if (healthBar == null)
                continue;

            SpriteRenderer rootRenderer = healthBar.GetComponent<SpriteRenderer>();
            Transform background = healthBar.Find("Background");
            if (background == null)
            {
                GameObject backgroundObject = new GameObject("Background");
                backgroundObject.transform.SetParent(healthBar, false);
                background = backgroundObject.transform;
                SpriteRenderer backgroundRenderer = backgroundObject.AddComponent<SpriteRenderer>();
                backgroundRenderer.sprite = rootRenderer != null && rootRenderer.sprite != null ? rootRenderer.sprite : CreateSquareSprite();
                backgroundRenderer.color = rootRenderer != null ? rootRenderer.color : new Color(0.12f, 0.04f, 0.05f, 0.95f);
                backgroundRenderer.sortingOrder = 0;
            }

            // Keep the old root renderer disabled for compatibility instead of
            // destroying it during OnValidate, which Unity does not allow safely.
            if (rootRenderer != null)
                rootRenderer.enabled = false;

            SpriteRenderer backgroundSprite = background.GetComponent<SpriteRenderer>();
            if (backgroundSprite == null)
                backgroundSprite = background.gameObject.AddComponent<SpriteRenderer>();
            if (backgroundSprite.sprite == null)
                backgroundSprite.sprite = CreateSquareSprite();
            backgroundSprite.sortingOrder = 0;

            Transform fill = healthBar.Find("Fill");
            if (fill == null)
            {
                GameObject fillObject = new GameObject("Fill");
                fillObject.transform.SetParent(healthBar, false);
                fill = fillObject.transform;
                SpriteRenderer fillRenderer = fillObject.AddComponent<SpriteRenderer>();
                fillRenderer.sprite = CreateSquareSprite();
                fillRenderer.color = healthBar.name == "Chest Health Bar"
                    ? new Color(0.2f, 1f, 0.25f, 0.95f)
                    : new Color(1f, 0.12f, 0.12f, 0.95f);
                fillRenderer.sortingOrder = 1;
            }

            SpriteRenderer fillSprite = fill.GetComponent<SpriteRenderer>();
            if (fillSprite == null)
                fillSprite = fill.gameObject.AddComponent<SpriteRenderer>();
            bool createdDefaultFill = fillSprite.sprite == null;
            if (createdDefaultFill)
                fillSprite.sprite = CreateSquareSprite();
            if (createdDefaultFill)
                fillSprite.color = healthBar.name == "Chest Health Bar"
                    ? new Color(0.2f, 1f, 0.25f, 0.95f)
                    : new Color(1f, 0.12f, 0.12f, 0.95f);
            fillSprite.sortingOrder = 1;

            background.localPosition = Vector3.zero;
            background.localScale = Vector3.one;
            fill.localPosition = new Vector3(0f, 0f, -0.01f);
            fill.localScale = Vector3.one;
        }

        Transform turnSlider = transform.Find("Turn Progress Slider");
        if (turnSlider != null)
        {
            SpriteRenderer sliderRootRenderer = turnSlider.GetComponent<SpriteRenderer>();
            if (sliderRootRenderer != null)
                sliderRootRenderer.enabled = false;

            EnsureTurnSliderPart(turnSlider, "Background", new Vector3(0f, 0f, 0f), new Vector3(7.2f, 0.16f, 1f), new Color(0.12f, 0.04f, 0.05f, 0.95f), 0);
            EnsureTurnSliderPart(turnSlider, "Fill", new Vector3(0f, 0f, -0.01f), new Vector3(7.2f, 0.10f, 1f), new Color(0.25f, 0.85f, 1f, 0.95f), 1);
            EnsureTurnSliderPart(turnSlider, "Handle", new Vector3(0f, 0f, -0.02f), new Vector3(0.28f, 0.28f, 1f), Color.white, 2);
        }

        EnsureDefaultHeartSprite("Player Heart", 1f, new Color(1f, 0.25f, 0.35f, 1f));
        EnsureDefaultHeartSprite("Player Heart 75", 0.75f, new Color(1f, 0.25f, 0.35f, 1f));
        EnsureDefaultHeartSprite("Player Heart 50", 0.5f, new Color(1f, 0.25f, 0.35f, 1f));
        EnsureDefaultHeartSprite("Player Heart 25", 0.25f, new Color(1f, 0.25f, 0.35f, 1f));
        EnsureDefaultHeartSprite("Player Heart Lost", 0f, new Color(0.2f, 0.04f, 0.06f, 0.75f));

    }

    private void EnsureDefaultHeartSprite(string templateName, float fillRatio, Color defaultColor)
    {
        Transform template = transform.Find(templateName);
        if (template == null)
            return;

        SpriteRenderer renderer = template.GetComponent<SpriteRenderer>();
        if (renderer == null)
            renderer = template.gameObject.AddComponent<SpriteRenderer>();
        if (renderer.sprite == null || string.IsNullOrEmpty(renderer.sprite.name))
        {
            renderer.sprite = CreateHeartSprite(fillRatio);
            renderer.color = defaultColor;
        }
    }

    private void EnsureTurnSliderPart(Transform slider, string partName, Vector3 position, Vector3 scale, Color color, int sortingOrder)
    {
        Transform part = slider.Find(partName);
        if (part == null)
        {
            GameObject partObject = new GameObject(partName);
            partObject.transform.SetParent(slider, false);
            part = partObject.transform;
            part.localPosition = position;
            part.localScale = scale;
            SpriteRenderer renderer = partObject.AddComponent<SpriteRenderer>();
            renderer.sprite = CreateSquareSprite();
            renderer.color = color;
            renderer.sortingOrder = sortingOrder;
        }
        else
        {
            SpriteRenderer renderer = part.GetComponent<SpriteRenderer>();
            if (renderer == null)
                renderer = part.gameObject.AddComponent<SpriteRenderer>();
            if (renderer.sprite == null)
                renderer.sprite = CreateSquareSprite();
            renderer.sortingOrder = sortingOrder;
        }
    }

    private void SyncImagePreviewRenderers()
    {
        Image[] images = GetComponentsInChildren<Image>(true);
        for (int i = 0; i < images.Length; i++)
        {
            Image image = images[i];
            if (image == null || image.gameObject == gameObject || image.sprite == null)
                continue;

            SpriteRenderer preview = image.GetComponent<SpriteRenderer>();
            if (preview == null)
                preview = image.gameObject.AddComponent<SpriteRenderer>();

            preview.sprite = image.sprite;
            preview.color = image.color;
            preview.enabled = image.enabled;
            preview.sortingOrder = 201;
        }
    }

    private Vector3 GetFallbackScale(string name)
    {
        const float cellSize = 10f / 7f;
        float brickSize = cellSize * 0.72f;
        if (name == "Player") return new Vector3(1.35f, 0.32f, 1f);
        if (name == "Egg" || name == "Fire Egg" || name == "Snow Egg" || name == "Iron Egg" || name == "Thunder Egg" || name == "Sun Egg" || name == "Baby Egg" || name == "Split Egg" || name == "Split Egg Left" || name == "Split Egg Right") return Vector3.one * 0.32f;
        if (name == "Split Egg Burst") return Vector3.one * 0.22f;
        if (name == "Thunder Arc") return new Vector3(1f, 0.12f, 1f);
        if (name == "Sunlight Beam") return new Vector3(1f, 0.15f, 1f);
        if (name == "Iron Hit Effect") return Vector3.one * 0.18f;
        if (name == "Enemy Projectile") return Vector3.one * 0.24f;
        if (name == "Burning Flame") return Vector3.one * 1.35f;
        if (name == "Snow Egg Shard") return Vector3.one * 0.32f;
        if (name == "Dark Grid Cell" || name == "Light Grid Cell") return Vector3.one * cellSize;
        if (name == "Brick" || name == "Normal Enemy" || name == "Shooter Enemy" || name == "Dash Enemy" || name == "Digging Fox" || name == "Tank Enemy" || name == "Chest" || name == "Health Potion")
            return Vector3.one * brickSize;
        if (name == "Boss") return new Vector3(cellSize * 3f * 0.92f, cellSize * 0.92f, 1f);
        if (name == "Boss Landing Effect") return Vector3.one * (cellSize * 1.5f);
        if (name == "Enemy Health Bar" || name == "Chest Health Bar") return new Vector3(0.82f, 0.07f, 1f);
        if (name == "Boss Health Bar") return new Vector3(1.5f, 0.07f, 1f);
        if (name == "Turn Progress Slider") return Vector3.one;
        if (name == "Boss Turn Marker") return Vector3.one * 0.28f;
        if (name == "Player Heart" || name == "Player Heart 75" || name == "Player Heart 50" || name == "Player Heart 25" || name == "Player Heart Lost") return Vector3.one * 0.28f;
        if (name == "Game Background") return new Vector3(6f, 11f, 1f);
        return Vector3.one;
    }

    private Sprite CreateSpriteFor(string name)
    {
        if (name == "Egg" || name == "Fire Egg" || name == "Snow Egg" || name == "Iron Egg" || name == "Thunder Egg" || name == "Sun Egg" || name == "Baby Egg" || name == "Split Egg" || name == "Split Egg Left" || name == "Split Egg Right" || name == "Enemy Projectile" || name == "Snow Egg Shard")
        {
            if (name == "Split Egg Left")
                return CreateHalfCircleSprite(true);
            if (name == "Split Egg Right")
                return CreateHalfCircleSprite(false);
            return CreateCircleSprite();
        }
        if (name == "Split Egg Burst")
            return CreateRingSprite();
        if (name == "Thunder Arc")
            return CreateSquareSprite();
        if (name == "Sunlight Beam")
            return CreateSquareSprite();
        if (name == "Turn Progress Slider")
            return CreateSquareSprite();
        if (name == "Boss Turn Marker")
            return CreateCircleSprite();
        if (name == "Player Heart") return CreateHeartSprite(1f);
        if (name == "Player Heart 75") return CreateHeartSprite(0.75f);
        if (name == "Player Heart 50") return CreateHeartSprite(0.5f);
        if (name == "Player Heart 25") return CreateHeartSprite(0.25f);
        if (name == "Player Heart Lost") return CreateEmptyHeartSprite();
        if (name == "Game Background")
            return CreateSquareSprite();
        if (name == "Burning Flame")
            return CreateFlameSprite();
        if (name == "Iron Hit Effect")
            return CreateTriangleSprite();
        return CreateSquareSprite();
    }

    private Color GetColorFor(string name)
    {
        if (name == "Player") return new Color(0.25f, 0.85f, 1f);
        if (name == "Egg") return new Color(1f, 0.9f, 0.35f);
        if (name == "Fire Egg" || name == "Burning Flame") return new Color(1f, 0.28f, 0.04f);
        if (name == "Snow Egg" || name == "Snow Egg Shard") return new Color(0.55f, 0.9f, 1f);
        if (name == "Iron Egg") return new Color(0.55f, 0.58f, 0.64f);
        if (name == "Thunder Egg") return new Color(1f, 0.92f, 0.2f);
        if (name == "Sun Egg") return new Color(1f, 0.7f, 0.12f);
        if (name == "Baby Egg") return new Color(1f, 0.65f, 0.8f);
        if (name == "Split Egg") return new Color(1f, 0.45f, 0.75f);
        if (name == "Split Egg Left") return new Color(0.25f, 0.85f, 1f);
        if (name == "Split Egg Right") return new Color(1f, 0.72f, 0.18f);
        if (name == "Split Egg Burst") return new Color(1f, 0.55f, 0.82f, 0.95f);
        if (name == "Baby Egg") return new Color(1f, 0.65f, 0.8f);
        if (name == "Thunder Arc") return new Color(1f, 0.92f, 0.2f);
        if (name == "Sunlight Beam") return new Color(1f, 0.85f, 0.2f, 0.7f);
        if (name == "Iron Hit Effect") return new Color(0.88f, 0.92f, 1f, 1f);
        if (name == "Health Gain Icon") return new Color(0.2f, 1f, 0.35f);
        if (name == "Turn Progress Slider") return new Color(0.25f, 0.85f, 1f, 0.95f);
        if (name == "Boss Turn Marker") return new Color(1f, 0.12f, 0.12f, 1f);
        if (name == "Player Heart" || name == "Player Heart 75" || name == "Player Heart 50" || name == "Player Heart 25") return new Color(1f, 0.25f, 0.35f, 1f);
        if (name == "Player Heart Lost") return new Color(0.2f, 0.04f, 0.06f, 0.75f);
        if (name == "Game Background") return new Color(0.08f, 0.12f, 0.2f, 1f);
        if (name == "Enemy Projectile") return new Color(1f, 0.35f, 0.8f);
        if (name == "Brick" || name == "Normal Enemy") return new Color(0.95f, 0.35f, 0.45f);
        if (name == "Shooter Enemy") return new Color(0.65f, 0.35f, 1f);
        if (name == "Dash Enemy") return new Color(0.25f, 0.95f, 0.45f);
        if (name == "Digging Fox") return new Color(0.12f, 0.65f, 0.28f);
        if (name == "Tank Enemy") return new Color(0.12f, 0.35f, 0.75f);
        if (name == "Boss") return new Color(0.8f, 0.12f, 0.2f);
        if (name == "Boss Landing Effect") return new Color(0.75f, 0.75f, 0.78f, 0.75f);
        if (name == "Health Bar") return new Color(0.12f, 0.04f, 0.05f, 0.95f);
        if (name == "Chest") return new Color(1f, 0.65f, 0.12f);
        if (name == "Health Potion") return new Color(0.2f, 1f, 0.35f);
        if (name == "Dark Grid Cell") return new Color(0.16f, 0.17f, 0.2f);
        if (name == "Light Grid Cell") return new Color(0.25f, 0.26f, 0.3f);
        if (name.Contains("Chest")) return new Color(0.2f, 1f, 0.25f);
        if (name.Contains("Fill")) return new Color(1f, 0.12f, 0.12f);
        return new Color(0.12f, 0.04f, 0.05f);
    }

    private Sprite CreateSquareSprite()
    {
        Texture2D texture = new Texture2D(1, 1);
        texture.SetPixel(0, 0, Color.white);
        texture.Apply();
        return Sprite.Create(texture, new Rect(0f, 0f, 1f, 1f), Vector2.one * 0.5f, 1f);
    }

    private Sprite CreateCircleSprite()
    {
        const int size = 32;
        Texture2D texture = new Texture2D(size, size);
        Vector2 center = Vector2.one * (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float distance = Vector2.Distance(new Vector2(x, y), center);
            texture.SetPixel(x, y, distance <= size * 0.48f ? Color.white : Color.clear);
        }
        texture.Apply();
        return Sprite.Create(texture, new Rect(0f, 0f, size, size), Vector2.one * 0.5f, size);
    }

    private Sprite CreateEmptyHeartSprite()
    {
        const int size = 32;
        Texture2D texture = new Texture2D(size, size);
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            bool inside = IsHeartPixel(x, y, size);
            bool edge = false;
            if (inside)
            {
                for (int oy = -1; oy <= 1; oy++)
                for (int ox = -1; ox <= 1; ox++)
                {
                    if (ox == 0 && oy == 0)
                        continue;
                    if (!IsHeartPixel(x + ox, y + oy, size))
                        edge = true;
                }
            }
            texture.SetPixel(x, y, edge ? Color.white : Color.clear);
        }
        texture.Apply();
        return Sprite.Create(texture, new Rect(0f, 0f, size, size), Vector2.one * 0.5f, size);
    }

    private bool IsHeartPixel(int x, int y, int size)
    {
        if (x < 0 || x >= size || y < 0 || y >= size)
            return false;

        float nx = (x - (size - 1) * 0.5f) / (size * 0.5f);
        float ny = (y - (size - 1) * 0.48f) / (size * 0.5f);
        return Mathf.Pow(nx * nx + ny * ny - 0.45f, 3f) - nx * nx * ny * ny * ny <= 0f;
    }

    private Sprite CreateHeartSprite(float fillRatio)
    {
        const int size = 32;
        Texture2D texture = new Texture2D(size, size);
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float nx = (x - (size - 1) * 0.5f) / (size * 0.5f);
            float ny = (y - (size - 1) * 0.48f) / (size * 0.5f);
            float heart = Mathf.Pow(nx * nx + ny * ny - 0.45f, 3f) - nx * nx * ny * ny * ny;
            float normalizedX = x / (float)(size - 1);
            bool isFilled = normalizedX <= Mathf.Clamp01(fillRatio);
            texture.SetPixel(x, y, heart <= 0f && isFilled ? Color.white : Color.clear);
        }
        texture.Apply();
        return Sprite.Create(texture, new Rect(0f, 0f, size, size), Vector2.one * 0.5f, size);
    }

    private Sprite CreateHalfCircleSprite(bool leftHalf)
    {
        const int size = 48;
        Texture2D texture = new Texture2D(size, size);
        Vector2 center = Vector2.one * (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float distance = Vector2.Distance(new Vector2(x, y), center);
            bool insideCircle = distance <= size * 0.46f;
            bool insideHalf = leftHalf ? x <= center.x : x >= center.x;
            texture.SetPixel(x, y, insideCircle && insideHalf ? Color.white : Color.clear);
        }
        texture.Apply();
        return Sprite.Create(texture, new Rect(0f, 0f, size, size), Vector2.one * 0.5f, size);
    }

    private Sprite CreateRingSprite()
    {
        const int size = 48;
        Texture2D texture = new Texture2D(size, size);
        Vector2 center = Vector2.one * (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float distance = Vector2.Distance(new Vector2(x, y), center) / size;
            texture.SetPixel(x, y, distance > 0.36f && distance < 0.46f ? Color.white : Color.clear);
        }
        texture.Apply();
        return Sprite.Create(texture, new Rect(0f, 0f, size, size), Vector2.one * 0.5f, size);
    }

    private Sprite CreateFlameSprite()
    {
        const int size = 32;
        Texture2D texture = new Texture2D(size, size);
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float nx = (x - (size - 1) * 0.5f) / (size * 0.5f);
            float ny = (y - (size - 1) * 0.5f) / (size * 0.5f);
            float body = nx * nx / 0.7f + (ny + 0.08f) * (ny + 0.08f) / 0.85f;
            bool tip = ny > 0.05f && Mathf.Abs(nx) < (1f - ny) * 0.42f;
            texture.SetPixel(x, y, body <= 1f || tip ? Color.white : Color.clear);
        }
        texture.Apply();
        return Sprite.Create(texture, new Rect(0f, 0f, size, size), Vector2.one * 0.5f, size);
    }

    private Sprite CreateTriangleSprite()
    {
        const int size = 32;
        Texture2D texture = new Texture2D(size, size);
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float normalizedY = y / (float)(size - 1);
            float halfWidth = Mathf.Lerp(0.06f, 0.48f, normalizedY);
            float normalizedX = Mathf.Abs((x - (size - 1) * 0.5f) / (size - 1));
            texture.SetPixel(x, y, normalizedX <= halfWidth ? Color.white : Color.clear);
        }
        texture.Apply();
        return Sprite.Create(texture, new Rect(0f, 0f, size, size), Vector2.one * 0.5f, size);
    }
}
