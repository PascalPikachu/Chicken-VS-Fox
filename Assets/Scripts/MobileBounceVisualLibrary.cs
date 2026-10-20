using UnityEngine;
using UnityEngine.UI;

[ExecuteAlways]
public class MobileBounceVisualLibrary : MonoBehaviour
{
    [Header("小鸡与鸡蛋对应表 点击引用定位素材")]
    public CompanionArtRow[] companionArtRows = new CompanionArtRow[12];
    [System.Serializable]
    public class BattleArtEntry
    {
        public string usage;
        [Tooltip("展开此引用或点击定位对象，在 Sprite Renderer 中替换 Sprite 和颜色。")]
        public SpriteRenderer source;
        [Tooltip("世界单位视觉偏移。动态物体相对于游戏计算的位置，不移动碰撞箱。")]
        public Vector3 visualOffset;
        [Tooltip("外观尺寸倍率；1 保持原尺寸。与素材库预览排版位置无关。")]
        public Vector2 sizeMultiplier = Vector2.one;
    }
    [Header("战斗场景全部素材 点击引用定位后替换 Sprite")]
    public BattleArtEntry[] battleArt;
    [Tooltip("点击定位：背景图片/尺寸/位置、栅栏图片/尺寸/碰撞厚度均在此控制器中。")]
    public MobileBounceGame battleSceneSettings;
    [SerializeField, HideInInspector] private bool referenceScalesInitialized;

    private static readonly string[] TemplateNames =
    {
        "Player", "Egg", "Fire Egg", "Snow Egg", "Iron Egg", "Thunder Egg", "Sun Egg", "Baby Egg", "Split Egg", "Split Egg Left", "Split Egg Right", "Split Egg Burst", "Thunder Arc", "Sunlight Beam", "Enemy Projectile",
        "Normal Enemy", "Shooter Enemy", "Dash Enemy", "Digging Fox", "Tank Enemy", "Boss", "Boss Landing Effect", "Chest", "Health Potion",
        "Dark Grid Cell", "Light Grid Cell", "Burning Flame", "Snow Egg Shard", "Iron Hit Effect", "Health Gain Icon",
        "Enemy Health Bar", "Chest Health Bar", "Boss Health Bar", "Turn Progress Slider", "Boss Turn Marker", "Player Heart", "Player Heart 75", "Player Heart 50", "Player Heart 25", "Player Heart Lost", "Game Background",
        "Reserved Chick 1", "Reserved Chick 2", "Reserved Chick 3", "Reserved Chick 4", "Reserved Chick 5", "Left Fence", "Right Fence", "Top Fence"
    };

    private void OnEnable()
    {
        EnsureTemplates();
    }

    public BattleArtEntry GetBattleArt(SpriteRenderer source)
    {
        if (source == null || battleArt == null) return null;
        foreach (BattleArtEntry entry in battleArt)
            if (entry != null && entry.source == source) return entry;
        return null;
    }

    public BattleArtEntry GetBattleArt(string templateName)
    {
        Transform template = transform.Find(templateName);
        return template != null ? GetBattleArt(template.GetComponent<SpriteRenderer>()) : null;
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
            if (TemplateNames[i].StartsWith("Reserved Chick "))
            {
                int slot = int.Parse(TemplateNames[i].Substring("Reserved Chick ".Length)) - 1;
                template.transform.localPosition = new Vector3(slot * 1.6f, -13.5f, 0f);
            }
            MobileBounceGame game = FindFirstObjectByType<MobileBounceGame>();
            template.transform.localScale = game != null
                ? game.GetVisualTemplateScale(TemplateNames[i])
                : GetFallbackScale(TemplateNames[i]);
            SpriteRenderer renderer = template.AddComponent<SpriteRenderer>();
            renderer.sprite = CreateSpriteFor(TemplateNames[i]);
            renderer.color = GetColorFor(TemplateNames[i]);
            renderer.sortingOrder = 200;
        }

        // A reference index, not a second set of values that could overwrite authored artwork.
        var entries = new System.Collections.Generic.List<BattleArtEntry>();
        foreach (string templateName in TemplateNames)
        {
            Transform item = transform.Find(templateName);
            if (item == null) continue;
            foreach (SpriteRenderer spriteRenderer in item.GetComponentsInChildren<SpriteRenderer>(true))
                entries.Add(new BattleArtEntry { usage = templateName + (spriteRenderer.transform != item ? "/" + spriteRenderer.name : ""), source = spriteRenderer });
        }
        MobileBounceGame sceneGame = FindFirstObjectByType<MobileBounceGame>();
        if (sceneGame != null)
        {
            Transform layoutRoot = sceneGame.transform.Find("Battle Scene Layout");
            if (layoutRoot == null)
            {
                layoutRoot = new GameObject("Battle Scene Layout").transform;
                layoutRoot.SetParent(sceneGame.transform, false);
            }
            BattleSceneLayout layout = layoutRoot.GetComponent<BattleSceneLayout>();
            if (layout == null) layout = layoutRoot.gameObject.AddComponent<BattleSceneLayout>();
            layout.game = sceneGame;
        }
        foreach (Transform child in transform)
        {
            if (System.Array.IndexOf(TemplateNames, child.name) >= 0 || child.name.StartsWith("Art Row ") || child.name == "Font Library") continue;
            foreach (SpriteRenderer spriteRenderer in child.GetComponentsInChildren<SpriteRenderer>(true))
                entries.Add(new BattleArtEntry { usage = child.name + (spriteRenderer.transform != child ? "/" + spriteRenderer.name : ""), source = spriteRenderer });
        }
        battleSceneSettings = sceneGame;
        if (sceneGame != null && sceneGame.safetyLineObject != null)
            entries.Add(new BattleArtEntry { usage = "Safety Line / 安全线", source = sceneGame.safetyLineObject.GetComponent<SpriteRenderer>() });
        foreach (BattleArtEntry entry in entries)
        {
            BattleArtEntry previous = GetBattleArt(entry.source);
            if (previous == null) continue;
            entry.visualOffset = previous.visualOffset;
            entry.sizeMultiplier = previous.sizeMultiplier;
        }
        battleArt = entries.ToArray();

        MobileBounceCanvasUI ui = FindFirstObjectByType<MobileBounceCanvasUI>();
        if (ui != null)
        {
            string[] keys = { "火焰煎蛋", "雪球鸡蛋", "铁蛋", "雷电鸡蛋", "太阳蛋", "宝宝蛋", "分裂鸡蛋" };
            string[] eggs = { "Fire Egg", "Snow Egg", "Iron Egg", "Thunder Egg", "Sun Egg", "Baby Egg", "Split Egg" };
            for (int i = 0; i < keys.Length; i++)
            {
                var definition = ui.GetArtifactDefinition(keys[i]);
                Transform card = EnsureStateTemplate("Companion " + eggs[i] + " Card", new Vector3((i % 5) * 1.6f, -15f - (i / 5) * 1.5f, 0f), definition.icon, Color.white);
                Transform companion = EnsureStateTemplate("Companion " + eggs[i], new Vector3((i % 5) * 1.6f, -18f - (i / 5) * 1.5f, 0f), definition.icon, Color.white);
                if (definition.cardTemplate == null) definition.cardTemplate = card;
                if (definition.companionTemplate == null) definition.companionTemplate = companion;
                if (definition.projectileTemplate == null) definition.projectileTemplate = transform.Find(eggs[i]);
                string[] effectNames = i == 0 ? new[] { "Burning Flame" } :
                    i == 1 ? new[] { "Snow Egg Shard" } :
                    i == 2 ? new[] { "Iron Hit Effect" } :
                    i == 3 ? new[] { "Thunder Arc" } :
                    i == 4 ? new[] { "Sunlight Beam" } :
                    i == 6 ? new[] { "Split Egg Left", "Split Egg Right", "Split Egg Burst" } : new string[0];
                EnsureArtRow(i, keys[i], false, definition.cardTemplate, definition.companionTemplate,
                    definition.projectileTemplate, effectNames);
            }
            var slots = new[] { ui.reservedChick1, ui.reservedChick2, ui.reservedChick3,
                ui.reservedChick4, ui.reservedChick5 };
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i] == null) continue;
                Transform chick = transform.Find("Reserved Chick " + (i + 1));
                if (slots[i].visualTemplate == null) slots[i].visualTemplate = chick;
                if (slots[i].companionTemplate == null) slots[i].companionTemplate = chick;
                Color color = GetColorFor("Reserved Chick " + (i + 1));
                Transform card = EnsureStateTemplate("Reserved Chick " + (i + 1) + " Card", new Vector3(i * 1.6f, -21f, 0f), slots[i].icon, color);
                Transform egg = EnsureStateTemplate("Reserved Chick " + (i + 1) + " Egg", new Vector3(i * 1.6f, -22.5f, 0f), CreateCircleSprite(), color);
                if (slots[i].cardTemplate == null) slots[i].cardTemplate = card;
                if (slots[i].projectileTemplate == null) slots[i].projectileTemplate = egg;
                EnsureArtRow(i + 7, "预留小鸡 " + (i + 1), true, slots[i].cardTemplate,
                    slots[i].companionTemplate, slots[i].projectileTemplate, new string[0]);
            }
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

            EnemyHealthBarArt healthBarArt = healthBar.GetComponent<EnemyHealthBarArt>();
            if (healthBarArt == null)
                healthBarArt = healthBar.gameObject.AddComponent<EnemyHealthBarArt>();
            healthBarArt.Initialize();

            Transform damageFill = healthBar.Find("Damage Fill");
            if (damageFill != null)
            {
                damageFill.localPosition = new Vector3(0f, 0f, -0.005f);
                damageFill.localScale = Vector3.one;
            }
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

        // Include parts created during this refresh (especially the damage trail) immediately.
        var completeEntries = new System.Collections.Generic.List<BattleArtEntry>(battleArt);
        foreach (Transform child in transform)
        {
            if (child.name.StartsWith("Art Row ") || child.name == "Font Library") continue;
            foreach (SpriteRenderer renderer in child.GetComponentsInChildren<SpriteRenderer>(true))
                if (GetBattleArt(renderer) == null)
                    completeEntries.Add(new BattleArtEntry { usage = child.name + "/" + renderer.name, source = renderer });
        }
        battleArt = completeEntries.ToArray();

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
        if (name == "Left Fence" || name == "Right Fence" || name == "Top Fence")
        {
            // A small vertical fence placeholder, replaceable through Sprite Renderer.
            // All fence sources are vertical; the top runtime artwork rotates 90 degrees.
            bool horizontal = false;
            Texture2D texture = new Texture2D(horizontal ? 128 : 32, horizontal ? 32 : 128);
            texture.filterMode = FilterMode.Point;
            for (int y = 0; y < 128; y++)
            for (int x = 0; x < 32; x++)
            {
                bool rail = (x >= 7 && x <= 12) || (x >= 20 && x <= 25);
                bool post = y % 32 < 7 && x >= 2 && x <= 29;
                texture.SetPixel(horizontal ? y : x, horizontal ? x : y, rail || post ? new Color(0.55f, 0.32f, 0.13f) : Color.clear);
            }
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), Vector2.one * 0.5f, 32);
        }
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

    private void EnsureArtRow(int index, string key, bool reserved, Transform card, Transform chick,
        Transform egg, string[] effectNames)
    {
        if (companionArtRows == null || companionArtRows.Length != 12)
            System.Array.Resize(ref companionArtRows, 12);
        CompanionArtRow row = companionArtRows[index];
        if (row == null)
        {
            GameObject marker = new GameObject("Art Row " + (index + 1) + " " + key);
            marker.transform.SetParent(transform, false);
            marker.transform.localPosition = new Vector3(10f, -index * 2f, 0f);
            row = marker.AddComponent<CompanionArtRow>();
            row.gameplayKey = key;
            row.reservedOnly = reserved;
            companionArtRows[index] = row;
            TextMesh label = marker.AddComponent<TextMesh>();
            label.text = key + (reserved ? " [Reserved]" : "") + "   Card / Chick / Egg / FX";
            label.characterSize = 0.12f;
            label.fontSize = 40;
            label.anchor = TextAnchor.MiddleLeft;
            label.color = Color.white;
            // Lay out only on first creation; later art edits and positions are preserved.
            Transform[] parts = { card, chick, egg };
            for (int i = 0; i < parts.Length; i++)
                if (parts[i] != null) parts[i].localPosition = new Vector3(10f + i * 1.6f, -index * 2f - 0.8f, 0f);
            for (int i = 0; i < effectNames.Length; i++)
            {
                Transform effect = transform.Find(effectNames[i]);
                if (effect != null) effect.localPosition = new Vector3(14.8f + i * 1.6f, -index * 2f - 0.8f, 0f);
            }
        }
        row.choiceCard = card;
        row.followingChick = chick;
        row.firedEgg = egg;
        row.effects = new Transform[effectNames.Length];
        for (int i = 0; i < effectNames.Length; i++) row.effects[i] = transform.Find(effectNames[i]);
    }

    private Transform EnsureStateTemplate(string name, Vector3 position, Sprite sprite, Color color)
    {
        Transform existing = transform.Find(name);
        if (existing != null) return existing;
        GameObject sample = new GameObject(name);
        sample.transform.SetParent(transform, false);
        sample.transform.localPosition = position;
        SpriteRenderer renderer = sample.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite != null ? sprite : CreateSquareSprite();
        renderer.color = color;
        renderer.sortingOrder = 200;
        return sample.transform;
    }

    private Color GetColorFor(string name)
    {
        if (name == "Reserved Chick 1") return new Color(1f, 0.65f, 0.2f);
        if (name == "Reserved Chick 2") return new Color(0.3f, 0.85f, 1f);
        if (name == "Reserved Chick 3") return new Color(0.75f, 0.45f, 1f);
        if (name == "Reserved Chick 4") return new Color(0.4f, 1f, 0.55f);
        if (name == "Reserved Chick 5") return new Color(1f, 0.45f, 0.7f);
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
