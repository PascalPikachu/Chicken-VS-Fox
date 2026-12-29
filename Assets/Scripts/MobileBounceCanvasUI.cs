using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

[ExecuteAlways]
public partial class MobileBounceCanvasUI : MonoBehaviour
{
    [Serializable]
    public class CompanionStates
    {
        [Header("三选一卡片 独立外观")]
        public Transform cardTemplate;
        public Color cardColor = Color.white;
        [Header("跟随小鸡 独立外观")]
        public Transform companionTemplate;
        public Sprite companionSprite;
        public Color companionColor = Color.white;
        [HideInInspector] public bool useCompanionTemplateScale = false;
        [Tooltip("跟随小鸡的基础宽高，乘以游戏控制器的 Selected Egg Display Size。素材库缩放仅用于预览，不影响此尺寸。")]
        public Vector2 companionSize = Vector2.one;
        [Tooltip("在游戏控制器的左右脚底基准位置上追加偏移。Y 非零会使该种小鸡偏离公共水平线。")]
        public Vector3 companionOffset = Vector3.zero;
        [Tooltip("默认关闭，使用 Mobile Bounce Game 的统一待机幅度和速度；打开才使用下面的单独参数。")]
        public bool overrideCompanionIdle = false;
        [Tooltip("单独待机幅度，只有 Override Companion Idle 开启时生效。0 表示不伸缩。")]
        [Min(0f)] public float floatAmplitude = 0.08f;
        [Tooltip("每秒呼吸次数，只有 Override Companion Idle 开启时生效。0 表示静止。")]
        [Min(0f)] public float floatFrequency = 0.8f;
        [Header("发射鸡蛋 独立外观")]
        public Transform projectileTemplate;
        public Sprite projectileSprite;
        public Color projectileColor = Color.white;
        public Vector2 projectileVisualScale = Vector2.one;
        [Tooltip("这些参数只控制外观，伤害、速度和碰撞仍由游戏玩法参数控制。")]
        public Vector3 projectileVisualOffset = Vector3.zero;
    }

    [Serializable]
    public class ArtifactCardDefinition : CompanionStates
    {
        [Tooltip("旧版名称字段，可改名；功能关联已由独立的内部编号维护。界面优先显示 Display Name。")]
        public string artifactName;
        [SerializeField, HideInInspector] public string gameplayKey;
        public string GameplayKey => string.IsNullOrEmpty(gameplayKey) ? artifactName : gameplayKey;
        public string displayName;
        [TextArea(2, 4)] public string description;
        public Sprite icon;
    }

    [Serializable]
    public class ReservedChickDefinition : CompanionStates
    {
        [Tooltip("场景 Visual Asset Library 中的小鸡外观模板，修改该节点的 Sprite、颜色、缩放和子节点。暂不参与游戏流程。")]
        public Transform visualTemplate;
        [Tooltip("预留小鸡名称，仅供后续制作。")]
        public string displayName;
        [TextArea(2, 4)] public string description;
        [Tooltip("三选一卡片图标的预留素材。")]
        public Sprite icon;
        [Tooltip("可选的小鸡外观预制体，当前不会自动生成。")]
        public GameObject companionPrefab;

        public ReservedChickDefinition(string name)
        {
            displayName = name;
        }
    }

    [Header("Canvas 总体")]
    public Canvas canvas;
    public CanvasScaler canvasScaler;
    [Tooltip("关闭时，Scene 视图会隐藏运行时 Canvas，避免挡住 Visual Asset Library；进入 Play 模式仍会自动显示。需要编辑 UI 时可临时打开。")]
    public bool showInEditMode;
    [Tooltip("编辑器未运行时显示神器三选一预览，方便调整面板、按钮、图标和文字。")]
    public bool showArtifactChoiceInEditMode = true;
    [Tooltip("编辑器未运行时显示游戏胜利界面，方便调整胜利文字 UI。优先级高于其他编辑预览。")]
    public bool showVictoryScreenInEditMode;
    [Tooltip("编辑器未运行时显示游戏失败界面，方便调整失败文字和图片 UI。")]
    public bool showDefeatScreenInEditMode;

    [Header("开始界面 UI")]
    public GameObject startScreenPanel;
    public Image startScreenBackground;
    public Sprite startScreenBackgroundSprite;
    public Image startScreenLogo;
    public Sprite startScreenLogoSprite;
    public Text startScreenLogoText;
    public Button startButton;
    public Text startButtonText;
    public Button languageButton;
    public Text languageButtonText;

    [Header("玩家生命 UI")]
    public RectTransform playerHealthRoot;
    public Image[] heartImages = new Image[5];
    public Image[] heartBackgroundImages = new Image[5];
    [Tooltip("从 Visual Asset Library 的 Player Heart 读取的颜色；彩色图片请将图书馆对象颜色设为白色。")]
    public Color playerHeartColor = Color.white;
    [Tooltip("每颗星星下面固定显示的空背景素材；未填写时使用素材库的 Player Heart Lost。")]
    public Sprite playerHeartBackgroundSprite;
    public Color playerHeartBackgroundColor = new Color(0.2f, 0.04f, 0.06f, 0.75f);
    [Tooltip("星星血条在 Canvas 参考分辨率中的横坐标，向右为正。")]
    public float playerHealthX = 28f;
    [Tooltip("星星血条在 Canvas 参考分辨率中的纵坐标，向上为正。")]
    public float playerHealthY = 32f;
    [Header("玩家爱心扣血 Juice")]
    public bool healthJuiceEnabled = true;
    [Min(0f)] public float healthDrainDuration = 0.35f;
    [Min(0f)] public float heartShakeAmplitude = 2f;
    [Min(0f)] public float heartShakeFrequency = 24f;
    [Min(0f)] public float heartShakeDuration = 0.2f;
    private Coroutine healthAnimation;
    private bool healthInitialized;
    private float displayedHealth;
    private float targetHealth;
    private readonly Dictionary<RectTransform, Vector2> shakingHeartPositions = new Dictionary<RectTransform, Vector2>();

    [Header("回合 Slider UI")]
    public RectTransform turnSliderRoot;
    public Slider turnSlider;
    public Image turnSliderBackground;
    public RectTransform turnSliderFillArea;
    public Image turnSliderFill;
    public RectTransform turnSliderHandleArea;
    public Image turnSliderHandle;
    public RectTransform bossTurnMarkerRoot;
    public Image bossTurnMarker;
    public Sprite bossTurnMarkerSprite;
    public Color bossTurnMarkerColor = new Color(1f, 0.12f, 0.12f, 1f);
    [Min(0)] public int bossTurnMarkerValue = 40;

    [Header("游戏胜利 / 失败 UI")]
    [Tooltip("胜利界面的根节点。可在里面自由添加背景图、标题、按钮和其他 UI。")]
    public GameObject gameVictoryPanel;
    [Tooltip("失败界面的根节点。可在里面自由添加背景图、标题、按钮和其他 UI。")]
    public GameObject gameDefeatPanel;
    [Tooltip("胜利界面中的文字，可直接替换字体、内容、颜色和位置。")]
    public Text victoryText;
    [Tooltip("失败界面中的文字，可直接替换字体、内容、颜色和位置。")]
    public Text defeatText;
    [Header("兼容旧引用")]
    [Tooltip("兼容旧脚本的结束文字引用；新的编辑请使用上面的胜利/失败根节点。")]
    public Text gameOverText;

    [Header("神器三选一 UI")]
    public GameObject artifactChoicePanel;
    public Text artifactTitle;
    public Button[] artifactChoiceButtons = new Button[3];
    public Image[] artifactChoiceIcons = new Image[3];
    public Text[] artifactChoiceNames = new Text[3];
    public Text[] artifactChoiceDescriptions = new Text[3];
    public Text[] artifactChoiceLabels = new Text[3];
    public Button artifactCloseButton;
    public Button artifactTestButton;
    public Font artifactFont;
    [Tooltip("开启后，运行时保留你在 Inspector 中设置的 Canvas UI 位置、大小、颜色、字体和样式。")]
    public bool preserveArtifactEditorValues = true;
    public ArtifactCardDefinition[] artifactDefinitions = new ArtifactCardDefinition[0];

    [Header("小鸡预留栏位 暂不参与游戏候选池")]
    [Tooltip("独立预留配置；不会出现在鸟巢三选一或开发者神器列表中。")]
    public ReservedChickDefinition reservedChick1 = new ReservedChickDefinition("预留小鸡 1");
    public ReservedChickDefinition reservedChick2 = new ReservedChickDefinition("预留小鸡 2");
    public ReservedChickDefinition reservedChick3 = new ReservedChickDefinition("预留小鸡 3");
    public ReservedChickDefinition reservedChick4 = new ReservedChickDefinition("预留小鸡 4");
    public ReservedChickDefinition reservedChick5 = new ReservedChickDefinition("预留小鸡 5");

    private Sprite fullHeartSprite;
    private Sprite heart75Sprite;
    private Sprite heart50Sprite;
    private Sprite heart25Sprite;
    private Sprite lostHeartSprite;
    private Action<string> choiceCallback;
    private List<string> visibleArtifactKeys;

    private void LateUpdate()
    {
        if (Application.isPlaying && IsLanguageSelectionOpen) RefreshLanguageSelection();
        if (artifactChoicePanel == null || !artifactChoicePanel.activeInHierarchy || visibleArtifactKeys == null) return;
        // Refresh from the actual definitions/templates, not cached fallback sprites.
        for (int i = 0; i < visibleArtifactKeys.Count && i < artifactChoiceButtons.Length; i++)
        {
            ArtifactCardDefinition definition = GetArtifactDefinition(visibleArtifactKeys[i]);
            if (i < artifactChoiceNames.Length && artifactChoiceNames[i] != null)
                SetArtifactLabel(artifactChoiceNames[i], definition, false);
            if (i < artifactChoiceLabels.Length && artifactChoiceLabels[i] != null)
                SetArtifactLabel(artifactChoiceLabels[i], definition, false);
            if (i < artifactChoiceDescriptions.Length && artifactChoiceDescriptions[i] != null)
                SetArtifactLabel(artifactChoiceDescriptions[i], definition, true);
            if (i < artifactChoiceIcons.Length && artifactChoiceIcons[i] != null)
            {
                Image icon = artifactChoiceIcons[i];
                SpriteRenderer card = definition.cardTemplate != null
                    ? definition.cardTemplate.GetComponentInChildren<SpriteRenderer>(true) : null;
                icon.sprite = card != null ? card.sprite : definition.icon;
                icon.color = definition.cardColor * (card != null ? card.color : Color.white);
                // Keep the chosen icon hidden while its detached copy is flying.
                if (choiceCallback != null || !Application.isPlaying) icon.enabled = icon.sprite != null;
            }
        }
    }
    private Action closeCallback;
    private Action testMenuCallback;
    private Action startCallback;
    private readonly List<GameObject> dynamicArtifactTestButtons = new List<GameObject>();

    private void OnEnable()
    {
        if (!Application.isPlaying)
        {
            if (preserveArtifactEditorValues && canvas != null)
                BindExistingCanvasLayout();
            else
                EnsureCanvasLayout();
        }
        ApplyCanvasEditorVisibility();
        EnsureArtifactChoiceHoverJuice();
        EnsureLanguageUI();
    }

    private void OnValidate()
    {
        if (!Application.isPlaying)
        {
            if (preserveArtifactEditorValues && canvas != null)
                BindExistingCanvasLayout();
            else
                EnsureCanvasLayout();
            LoadLibrarySprites();
            SetHealth(5f, 5f);
            ShowArtifactChoiceEditorPreview();
        }
        ApplyCanvasEditorVisibility();
    }

    private void ApplyCanvasEditorVisibility()
    {
        if (canvas == null)
            return;

        bool showStartScreenPreview = !Application.isPlaying && startScreenPanel != null && startScreenPanel.activeSelf;
        canvas.enabled = Application.isPlaying || showInEditMode || showArtifactChoiceInEditMode || showVictoryScreenInEditMode || showDefeatScreenInEditMode || showStartScreenPreview;
    }

    public void Initialize()
    {
        EnsureCanvasLayout();
        ConfigureClickAnywhereStart();
        EnsureLanguageUI();
        EnsureArtifactDefinitions();
        LoadLibrarySprites();
        SetBossTurnMarker(bossTurnMarkerValue);
        HideArtifactPanel();
        SetGameOverMessage(false, false);
    }

    public void ShowStartScreen(Action onStart)
    {
        startCallback = onStart;
        if (startScreenPanel == null)
            return;

        startScreenPanel.SetActive(true);
        ConfigureClickAnywhereStart();
        startScreenPanel.GetComponent<StartScreenClickAnywhere>().Bind(() => startCallback?.Invoke());
        if (startButton != null)
        {
            startButton.onClick.RemoveAllListeners();
            startButton.onClick.AddListener(() => startCallback?.Invoke());
        }
        if (languageButton != null)
        {
            languageButton.onClick.RemoveAllListeners();
            languageButton.onClick.AddListener(OpenLanguageSelection);
        }
    }

    public void HideStartScreen()
    {
        CloseLanguageSelection();
        if (startScreenPanel != null)
            startScreenPanel.SetActive(false);
        startCallback = null;
    }

    public void ConfigureClickAnywhereStart()
    {
        if (startScreenPanel == null) return;
        EnsureLanguageUI();
        foreach (Button button in startScreenPanel.GetComponentsInChildren<Button>(true))
            if (button != languageButton) button.gameObject.SetActive(false);
        if (startScreenPanel.GetComponent<StartScreenClickAnywhere>() == null)
            startScreenPanel.AddComponent<StartScreenClickAnywhere>();
        Transform existing = startScreenPanel.transform.Find("Click Anywhere Hint");
        if (existing != null)
        {
            if (existing.GetComponent<UIHintFloatJuice>() == null)
                existing.gameObject.AddComponent<UIHintFloatJuice>();
            return;
        }
        GameObject hint = new GameObject("Click Anywhere Hint", typeof(RectTransform), typeof(Text));
        RectTransform rect = (RectTransform)hint.transform;
        rect.SetParent(startScreenPanel.transform, false);
        rect.anchorMin = new Vector2(0f, 0f);
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = new Vector2(0f, 35f);
        rect.sizeDelta = new Vector2(-20f, 40f);
        Text text = hint.GetComponent<Text>();
        text.text = "点击任意位置开始游戏";
        text.font = startButtonText != null && startButtonText.font != null
            ? startButtonText.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = 20;
        text.color = Color.white;
        text.alignment = TextAnchor.MiddleCenter;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.raycastTarget = false;
        hint.AddComponent<UIHintFloatJuice>();
    }

    public void SetTestMenuCallback(Action callback)
    {
        testMenuCallback = callback;
        if (artifactTestButton == null)
            return;
        artifactTestButton.onClick.RemoveAllListeners();
        artifactTestButton.onClick.AddListener(() => testMenuCallback?.Invoke());
    }

    public void SetHealth(float currentHealth, float maxHealth)
    {
        currentHealth = Mathf.Clamp(currentHealth, 0f, Mathf.Max(0f, maxHealth));
        bool damage = healthInitialized && currentHealth < targetHealth;
        targetHealth = currentHealth;
        if (healthAnimation != null) StopCoroutine(healthAnimation);
        healthAnimation = null;
        RestoreHeartPositions();
        if (Application.isPlaying && healthJuiceEnabled && damage && isActiveAndEnabled)
            healthAnimation = StartCoroutine(AnimateHealthLoss(currentHealth, maxHealth));
        else
        {
            displayedHealth = currentHealth;
            ApplyHealthVisual(currentHealth, maxHealth);
        }
        healthInitialized = Application.isPlaying;
    }

    private System.Collections.IEnumerator AnimateHealthLoss(float currentHealth, float maxHealth)
    {
        float from = displayedHealth;
        float perHeart = Mathf.Max(0.01f, maxHealth / Mathf.Max(1, heartImages.Length));
        for (int i = 0; i < heartImages.Length; i++)
        {
            if (heartImages[i] == null || Mathf.Clamp01((from - i * perHeart) / perHeart)
                <= Mathf.Clamp01((currentHealth - i * perHeart) / perHeart)) continue;
            RectTransform rect = heartImages[i].rectTransform.parent as RectTransform;
            if (rect == null || rect == playerHealthRoot) rect = heartImages[i].rectTransform;
            if (!shakingHeartPositions.ContainsKey(rect)) shakingHeartPositions.Add(rect, rect.anchoredPosition);
        }
        float time = 0f;
        float duration = Mathf.Max(healthDrainDuration, heartShakeDuration);
        while (time < duration && healthJuiceEnabled)
        {
            time += Time.unscaledDeltaTime;
            float t = healthDrainDuration <= 0f ? 1f : Mathf.Clamp01(time / healthDrainDuration);
            float eased = 1f - Mathf.Pow(1f - t, 3f);
            displayedHealth = Mathf.Lerp(from, currentHealth, eased);
            ApplyHealthVisual(displayedHealth, maxHealth);
            float decay = heartShakeDuration <= 0f ? 0f : 1f - Mathf.Clamp01(time / heartShakeDuration);
            Vector2 shake = new Vector2(Mathf.Sin(time * heartShakeFrequency * Mathf.PI * 2f),
                Mathf.Sin(time * heartShakeFrequency * Mathf.PI * 2.7f) * 0.4f) * heartShakeAmplitude * decay;
            foreach (var pair in shakingHeartPositions) if (pair.Key != null) pair.Key.anchoredPosition = pair.Value + shake;
            yield return null;
        }
        displayedHealth = currentHealth;
        ApplyHealthVisual(currentHealth, maxHealth);
        RestoreHeartPositions();
        healthAnimation = null;
    }

    private void RestoreHeartPositions()
    {
        foreach (var pair in shakingHeartPositions) if (pair.Key != null) pair.Key.anchoredPosition = pair.Value;
        shakingHeartPositions.Clear();
    }

    private void OnDisable()
    {
        if (healthAnimation != null) StopCoroutine(healthAnimation);
        healthAnimation = null;
        RestoreHeartPositions();
        healthInitialized = false;
    }

    private void ApplyHealthVisual(float currentHealth, float maxHealth)
    {
        if (heartImages == null || heartImages.Length == 0)
            return;

        float healthPerHeart = Mathf.Max(0.01f, maxHealth / heartImages.Length);
        for (int i = 0; i < heartImages.Length; i++)
        {
            Image background = heartBackgroundImages != null && i < heartBackgroundImages.Length ? heartBackgroundImages[i] : null;
            if (background != null)
            {
                if (!preserveArtifactEditorValues || background.sprite == null)
                    background.sprite = playerHeartBackgroundSprite != null ? playerHeartBackgroundSprite : lostHeartSprite;
                if (!preserveArtifactEditorValues)
                    background.color = playerHeartBackgroundColor;
                background.enabled = background.sprite != null;
                background.preserveAspect = true;
                background.raycastTarget = false;
            }

            Image image = heartImages[i];
            if (image == null)
                continue;

            float remaining = currentHealth - i * healthPerHeart;
            float fillAmount = Mathf.Clamp01(remaining / healthPerHeart);
            image.sprite = fullHeartSprite;
            image.type = Image.Type.Filled;
            image.fillMethod = Image.FillMethod.Horizontal;
            image.fillOrigin = 0;
            image.fillAmount = fillAmount;
            // 使用图书馆对象的颜色；当图书馆颜色为白色时，保持彩色素材原色。
            if (!preserveArtifactEditorValues)
                image.color = playerHeartColor;
            image.enabled = image.sprite != null && fillAmount > 0f;
            image.preserveAspect = true;
            image.raycastTarget = false;
        }
    }

    public void SetTurnProgress(int currentValue, int maxValue)
    {
        if (turnSlider == null)
            return;
        turnSlider.minValue = 0f;
        turnSlider.maxValue = 40f;
        if (Application.isPlaying)
        {
            UISliderJuice juice = turnSlider.GetComponent<UISliderJuice>();
            if (juice == null) juice = turnSlider.gameObject.AddComponent<UISliderJuice>();
            juice.SetProgress(currentValue);
        }
        else
        {
            turnSlider.wholeNumbers = true;
            turnSlider.SetValueWithoutNotify(Mathf.Clamp(currentValue, 0, 40));
        }
    }

    public void SetGameOverMessage(bool visible, bool won)
    {
        if (gameVictoryPanel != null)
            gameVictoryPanel.SetActive(visible && won);
        if (gameDefeatPanel != null)
            gameDefeatPanel.SetActive(visible && !won);

        if (victoryText != null)
            victoryText.gameObject.SetActive(visible && won);
        if (defeatText != null)
            defeatText.gameObject.SetActive(visible && !won);

        // 兼容旧场景或旧脚本引用：新的根节点存在时，旧文字不再单独漂浮。
        if (gameOverText != null && gameVictoryPanel == null && gameDefeatPanel == null)
        {
            LocalizeLabel(gameOverText, won ? "ui.win" : "ui.lose", won ? "游戏胜利" : "游戏结束");
            gameOverText.gameObject.SetActive(visible);
        }
    }

    public void SetBossTurnMarker(int bossTurn)
    {
        if (bossTurnMarker == null)
            return;

        // 运行时仍然保留编辑器中设置的锚点、位置、大小、旋转和颜色。
        // Boss 回合固定为 40，编辑器里把标记放在哪里就使用哪里，避免运行时跳回默认值。
        if (!preserveArtifactEditorValues)
        {
            float normalized = Mathf.Clamp01(bossTurn / 40f);
            RectTransform markerRect = bossTurnMarker.rectTransform;
            markerRect.anchorMin = markerRect.anchorMax = new Vector2(normalized, 0.5f);
            markerRect.pivot = new Vector2(0.5f, 0.5f);
            markerRect.anchoredPosition = Vector2.zero;
            bossTurnMarker.color = bossTurnMarkerColor;
        }
        bossTurnMarker.raycastTarget = false;
    }

    public void ShowArtifactChoices(List<string> choices, string title, Action<string> onChoice)
    {
        if (artifactChoicePanel == null)
            return;

        ClearDynamicArtifactTestButtons();
        choiceCallback = onChoice;
        closeCallback = null;
        visibleArtifactKeys = choices != null ? new List<string>(choices) : null;
        artifactChoicePanel.SetActive(true);
        RectTransform panelRect = artifactChoicePanel.GetComponent<RectTransform>();
        if (panelRect != null && !preserveArtifactEditorValues)
            panelRect.sizeDelta = new Vector2(310f, 360f);
        if (artifactCloseButton != null)
            artifactCloseButton.gameObject.SetActive(false);
        if (artifactTitle != null)
            LocalizeLabel(artifactTitle, "ui.artifact.title", title);

        for (int i = 0; i < artifactChoiceButtons.Length; i++)
        {
            int index = i;
            Button button = artifactChoiceButtons[i];
            if (button == null)
                continue;

            button.gameObject.SetActive(choices != null && i < choices.Count);
            button.onClick.RemoveAllListeners();
            if (choices != null && i < choices.Count)
            {
                string choice = choices[i];
                ArtifactCardDefinition definition = GetArtifactDefinition(choice);
                if (i < artifactChoiceNames.Length && artifactChoiceNames[i] != null)
                    SetArtifactLabel(artifactChoiceNames[i], definition, false);
                if (i < artifactChoiceDescriptions.Length && artifactChoiceDescriptions[i] != null)
                    SetArtifactLabel(artifactChoiceDescriptions[i], definition, true);
                if (i < artifactChoiceIcons.Length && artifactChoiceIcons[i] != null)
                {
                    SpriteRenderer card = definition.cardTemplate != null
                        ? definition.cardTemplate.GetComponentInChildren<SpriteRenderer>(true) : null;
                    artifactChoiceIcons[i].sprite = card != null ? card.sprite : definition.icon;
                    artifactChoiceIcons[i].color = definition.cardColor * (card != null ? card.color : Color.white);
                    artifactChoiceIcons[i].enabled = artifactChoiceIcons[i].sprite != null;
                }
                if (i < artifactChoiceLabels.Length && artifactChoiceLabels[i] != null)
                    SetArtifactLabel(artifactChoiceLabels[i], definition, false);
                button.onClick.AddListener(() => SelectChoiceWithAnimation(choice, index));
            }
        }
        PlayArtifactOpenAnimation();
    }

    private void EnsureArtifactTitleJuice()
    {
        if (artifactTitle == null || artifactTitle.GetComponent<UITitleLoopJuice>() != null) return;
        UITitleLoopJuice juice = artifactTitle.gameObject.AddComponent<UITitleLoopJuice>();
        juice.horizontalAmplitude = 2f;
        juice.horizontalPeriod = 4f;
        juice.compressedScale = 0.99f;
        juice.enlargedScale = 1.015f;
        juice.enlargeDuration = 2f;
        juice.rotationAmplitude = 0f;
    }

    private void EnsureArtifactChoiceHoverJuice()
    {
        if (artifactChoiceButtons == null) return;
        foreach (Button button in artifactChoiceButtons)
        {
            if (button == null) continue;
            UITitleLoopJuice idle = button.GetComponent<UITitleLoopJuice>();
            if (idle != null) idle.enabled = false;
            UIButtonJuice juice = button.GetComponent<UIButtonJuice>();
            if (juice == null)
            {
                juice = button.gameObject.AddComponent<UIButtonJuice>();
                juice.hoverScale = 1.04f;
                juice.hoverDuration = 0.3f;
                juice.releaseDuration = 0.3f;
            }
            juice.hoverOnly = true;
        }
    }

    private void PlayArtifactOpenAnimation()
    {
        EnsureArtifactTitleJuice();
        EnsureArtifactChoiceHoverJuice();
        if (!Application.isPlaying || artifactChoicePanel == null) return;
        UICenterExpandJuice juice = artifactChoicePanel.GetComponent<UICenterExpandJuice>();
        if (juice == null) juice = artifactChoicePanel.AddComponent<UICenterExpandJuice>();
        juice.Open();
    }

    private UIArtifactPickupFlight pendingPickupFlight;
    private bool selectionClickSoundPlayed;

    public bool ConsumeSelectionClickSound()
    {
        bool played = selectionClickSoundPlayed;
        selectionClickSoundPlayed = false;
        return played;
    }

    public void FlySelectedIconTo(SelectedEggDisplay companion, float duration, float height)
    {
        if (pendingPickupFlight == null) return;
        UIArtifactPickupFlight flight = pendingPickupFlight;
        pendingPickupFlight = null;
        flight.FlyTo(companion, duration, height);
    }

    private void SelectChoiceWithAnimation(string choice, int selectedIndex)
    {
        if (choiceCallback == null) return;
        Action<string> callback = choiceCallback;
        choiceCallback = null;
        selectionClickSoundPlayed = false;
        if (Application.isPlaying)
        {
            MobileBounceAudio sound = GetComponent<MobileBounceAudio>();
            if (sound != null)
            {
                sound.Play(MobileBounceAudio.SoundEffect.Click);
                selectionClickSoundPlayed = true;
            }
        }
        if (Application.isPlaying && canvas != null && selectedIndex >= 0 && selectedIndex < artifactChoiceIcons.Length)
        {
            Image icon = artifactChoiceIcons[selectedIndex];
            if (icon != null && icon.enabled && icon.sprite != null)
            {
                if (pendingPickupFlight != null) Destroy(pendingPickupFlight.gameObject);
                pendingPickupFlight = new GameObject("Selected Icon Flight").AddComponent<UIArtifactPickupFlight>();
                pendingPickupFlight.Capture(icon, canvas);
                icon.enabled = false;
            }
        }
        UICenterExpandJuice juice = artifactChoicePanel.GetComponent<UICenterExpandJuice>();
        if (Application.isPlaying && juice != null)
            juice.Close(() => callback.Invoke(choice));
        else callback.Invoke(choice);
    }

    public void ShowArtifactTestMenu(List<string> choices, Action<string> onChoice, Action onClose)
    {
        visibleArtifactKeys = null;
        if (artifactChoicePanel == null)
            return;

        ClearDynamicArtifactTestButtons();
        choiceCallback = onChoice;
        closeCallback = onClose;
        artifactChoicePanel.SetActive(true);
        if (artifactTitle != null)
            LocalizeLabel(artifactTitle, "ui.artifact.test", "测试神器");

        for (int i = 0; i < artifactChoiceButtons.Length; i++)
        {
            if (artifactChoiceButtons[i] != null)
                artifactChoiceButtons[i].gameObject.SetActive(false);
        }
        for (int i = 0; i < artifactChoiceIcons.Length; i++)
        {
            if (artifactChoiceIcons[i] != null)
                artifactChoiceIcons[i].gameObject.SetActive(false);
        }
        for (int i = 0; i < artifactChoiceDescriptions.Length; i++)
        {
            if (artifactChoiceDescriptions[i] != null)
                artifactChoiceDescriptions[i].gameObject.SetActive(false);
        }

        int count = choices != null ? choices.Count : 0;
        float panelHeight = Mathf.Clamp(92f + count * 46f, 220f, 620f);
        RectTransform panelRect = artifactChoicePanel.GetComponent<RectTransform>();
        if (panelRect != null)
            panelRect.sizeDelta = new Vector2(310f, panelHeight);

        for (int i = 0; i < count; i++)
        {
            string choice = choices[i];
            GameObject buttonObject = new GameObject("Test Artifact Button " + (i + 1));
            buttonObject.transform.SetParent(artifactChoicePanel.transform, false);
            dynamicArtifactTestButtons.Add(buttonObject);

            RectTransform buttonRect = buttonObject.AddComponent<RectTransform>();
            buttonRect.anchorMin = buttonRect.anchorMax = new Vector2(0.5f, 0.5f);
            buttonRect.pivot = new Vector2(0.5f, 0.5f);
            buttonRect.sizeDelta = new Vector2(280f, 38f);
            buttonRect.anchoredPosition = new Vector2(0f, panelHeight * 0.5f - 68f - i * 46f);

            Image buttonImage = buttonObject.AddComponent<Image>();
            buttonImage.color = new Color(0.15f, 0.35f, 0.65f, 1f);
            Button button = buttonObject.AddComponent<Button>();
            button.targetGraphic = buttonImage;
            button.onClick.AddListener(() => choiceCallback?.Invoke(choice));

            GameObject textObject = new GameObject("Name");
            textObject.transform.SetParent(buttonObject.transform, false);
            RectTransform textRect = textObject.AddComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;
            Text text = textObject.AddComponent<Text>();
            SetArtifactLabel(text, GetArtifactDefinition(choice), false);
            text.alignment = TextAnchor.MiddleCenter;
            text.fontSize = 18;
            text.color = Color.white;
            text.raycastTarget = false;
            text.font = artifactFont != null
                ? artifactFont
                : artifactTitle != null && artifactTitle.font != null
                    ? artifactTitle.font
                    : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            FindFirstObjectByType<GameFontLibrary>()?.RegisterDynamicText(text, "ArtifactTestName");
        }

        if (artifactCloseButton != null)
        {
            artifactCloseButton.gameObject.SetActive(true);
            RectTransform closeRect = artifactCloseButton.GetComponent<RectTransform>();
            if (closeRect != null)
                closeRect.anchoredPosition = new Vector2(0f, -panelHeight * 0.5f + 28f);
            artifactCloseButton.onClick.RemoveAllListeners();
            artifactCloseButton.onClick.AddListener(() => closeCallback?.Invoke());
        }
    }

    public void HideArtifactPanel()
    {
        selectionClickSoundPlayed = false;
        visibleArtifactKeys = null;
        ClearDynamicArtifactTestButtons();
        if (artifactChoicePanel != null)
            artifactChoicePanel.SetActive(false);
        if (artifactCloseButton != null)
            artifactCloseButton.gameObject.SetActive(false);
        choiceCallback = null;
        closeCallback = null;
    }

    private void ShowArtifactChoiceEditorPreview()
    {
        if (Application.isPlaying)
            return;

        if (showVictoryScreenInEditMode)
        {
            HideArtifactPanel();
            if (startScreenPanel != null)
                startScreenPanel.SetActive(false);
            SetGameOverMessage(true, true);
            return;
        }

        if (showDefeatScreenInEditMode)
        {
            HideArtifactPanel();
            if (startScreenPanel != null)
                startScreenPanel.SetActive(false);
            SetGameOverMessage(true, false);
            return;
        }

        SetGameOverMessage(false, false);

        if (!showArtifactChoiceInEditMode)
        {
            HideArtifactPanel();
            if (startScreenPanel != null)
                startScreenPanel.SetActive(true);
            return;
        }

        if (artifactChoicePanel == null)
            return;
        if (startScreenPanel != null)
            startScreenPanel.SetActive(false);
        ShowArtifactChoices(new List<string> { "火焰煎蛋", "铁蛋", "宝宝蛋" }, "选择一件神器", null);
    }

    private void ClearDynamicArtifactTestButtons()
    {
        for (int i = dynamicArtifactTestButtons.Count - 1; i >= 0; i--)
        {
            GameObject buttonObject = dynamicArtifactTestButtons[i];
            if (buttonObject != null)
            {
                if (Application.isPlaying)
                    Destroy(buttonObject);
                else
                    DestroyImmediate(buttonObject);
            }
        }
        dynamicArtifactTestButtons.Clear();
    }

    private void LoadLibrarySprites()
    {
        MobileBounceVisualLibrary library = FindFirstObjectByType<MobileBounceVisualLibrary>();
        Sprite configuredHeartSprite = heartImages != null && heartImages.Length > 0 && heartImages[0] != null
            ? heartImages[0].sprite
            : null;
        fullHeartSprite = preserveArtifactEditorValues && configuredHeartSprite != null
            ? configuredHeartSprite
            : FindLibrarySprite(library, "Player Heart");
        heart75Sprite = FindLibrarySprite(library, "Player Heart 75");
        heart50Sprite = FindLibrarySprite(library, "Player Heart 50");
        heart25Sprite = FindLibrarySprite(library, "Player Heart 25");
        lostHeartSprite = FindLibrarySprite(library, "Player Heart Lost");
        Transform fullHeartTemplate = library != null ? library.transform.Find("Player Heart") : null;
        SpriteRenderer fullHeartRenderer = fullHeartTemplate != null ? fullHeartTemplate.GetComponent<SpriteRenderer>() : null;
        if (fullHeartRenderer != null)
            playerHeartColor = fullHeartRenderer.color;
        if (playerHeartBackgroundSprite == null)
            playerHeartBackgroundSprite = lostHeartSprite;

        Transform slider = library != null ? library.transform.Find("Turn Progress Slider") : null;
        if (turnSliderBackground != null && (!preserveArtifactEditorValues || turnSliderBackground.sprite == null))
            turnSliderBackground.sprite = FindLibrarySprite(slider != null ? slider.Find("Background") : null);
        if (turnSliderFill != null && (!preserveArtifactEditorValues || turnSliderFill.sprite == null))
            turnSliderFill.sprite = FindLibrarySprite(slider != null ? slider.Find("Fill") : null);
        if (turnSliderHandle != null && (!preserveArtifactEditorValues || turnSliderHandle.sprite == null))
            turnSliderHandle.sprite = FindLibrarySprite(slider != null ? slider.Find("Handle") : null);
        if (bossTurnMarker != null && preserveArtifactEditorValues && bossTurnMarker.sprite != null)
            bossTurnMarkerSprite = bossTurnMarker.sprite;
        else if (bossTurnMarkerSprite == null)
            bossTurnMarkerSprite = FindLibrarySprite(library, "Boss Turn Marker");
        if (bossTurnMarker != null && bossTurnMarkerSprite != null && (!preserveArtifactEditorValues || bossTurnMarker.sprite == null))
            bossTurnMarker.sprite = bossTurnMarkerSprite;
    }

    private Sprite FindLibrarySprite(MobileBounceVisualLibrary library, string templateName)
    {
        return FindLibrarySprite(library != null ? library.transform.Find(templateName) : null);
    }

    private Sprite FindLibrarySprite(Transform target)
    {
        SpriteRenderer renderer = target != null ? target.GetComponent<SpriteRenderer>() : null;
        return renderer != null ? renderer.sprite : null;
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

    private void EnsureCanvasLayout()
    {
        if (Application.isPlaying && preserveArtifactEditorValues)
        {
            BindExistingCanvasLayout();
            return;
        }

        EnsureEventSystem();
        EnsureArtifactDefinitions();

        if (canvas == null)
        {
            GameObject canvasObject = GameObject.Find("UI Canvas");
            if (canvasObject == null)
                canvasObject = new GameObject("UI Canvas");
            canvas = canvasObject.GetComponent<Canvas>();
            if (canvas == null)
                canvas = canvasObject.AddComponent<Canvas>();
        }

        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;
        RectTransform canvasRect = canvas.GetComponent<RectTransform>();
        if (canvasRect != null)
        {
            canvasRect.anchorMin = Vector2.zero;
            canvasRect.anchorMax = Vector2.one;
            canvasRect.anchoredPosition = Vector2.zero;
            canvasRect.sizeDelta = Vector2.zero;
            canvasRect.localScale = Vector3.one;
        }
        canvasScaler = canvas.GetComponent<CanvasScaler>();
        if (canvasScaler == null)
            canvasScaler = canvas.gameObject.AddComponent<CanvasScaler>();
        canvasScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        canvasScaler.referenceResolution = new Vector2(360f, 640f);
        canvasScaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        canvasScaler.matchWidthOrHeight = 0.5f;
        canvasScaler.referencePixelsPerUnit = 100f;
        canvasScaler.dynamicPixelsPerUnit = 1f;
        if (canvas.GetComponent<GraphicRaycaster>() == null)
            canvas.gameObject.AddComponent<GraphicRaycaster>();

        playerHealthRoot = EnsureRectTransform("Player Health Hearts", canvas.transform, new Vector2(28f, 32f), new Vector2(150f, 32f), TextAnchor.LowerLeft);
        playerHealthRoot.pivot = new Vector2(0f, 0.5f);
        playerHealthRoot.anchoredPosition = new Vector2(playerHealthX, playerHealthY);
        EnsureHearts();

        Transform existingTurnSlider = canvas.transform.Find("Turn Progress Slider");
        turnSliderRoot = EnsureRectTransform("Turn Progress Slider", canvas.transform, new Vector2(0f, -34f), new Vector2(260f, 18f), TextAnchor.UpperCenter);
        if (!preserveArtifactEditorValues || existingTurnSlider == null)
        {
            turnSliderRoot.anchorMin = turnSliderRoot.anchorMax = new Vector2(0.5f, 1f);
            turnSliderRoot.pivot = new Vector2(0.5f, 0.5f);
            turnSliderRoot.anchoredPosition = new Vector2(0f, -34f);
            turnSliderRoot.sizeDelta = new Vector2(260f, 26f);
        }
        EnsureSlider();

        Transform existingBossMarker = turnSliderRoot.Find("Boss Turn Marker");
        bossTurnMarkerRoot = EnsureRectTransform("Boss Turn Marker", turnSliderRoot, Vector2.zero, new Vector2(18f, 18f), TextAnchor.MiddleCenter);
        if (!preserveArtifactEditorValues || existingBossMarker == null)
        {
            bossTurnMarkerRoot.anchorMin = bossTurnMarkerRoot.anchorMax = new Vector2(1f, 0.5f);
            bossTurnMarkerRoot.pivot = new Vector2(0.5f, 0.5f);
            bossTurnMarkerRoot.anchoredPosition = Vector2.zero;
            bossTurnMarkerRoot.sizeDelta = new Vector2(18f, 18f);
        }
        bossTurnMarker = bossTurnMarkerRoot.GetComponent<Image>();
        if (bossTurnMarker == null)
            bossTurnMarker = bossTurnMarkerRoot.gameObject.AddComponent<Image>();
        if (bossTurnMarkerSprite == null)
            bossTurnMarkerSprite = CreateCircleSprite();
        bossTurnMarker.sprite = bossTurnMarkerSprite;
        bossTurnMarker.preserveAspect = true;
        bossTurnMarker.raycastTarget = false;
        if (!preserveArtifactEditorValues)
            bossTurnMarker.color = bossTurnMarkerColor;
        SetBossTurnMarker(bossTurnMarkerValue);

        Transform existingGameOver = canvas.transform.Find("Game Victory Panel/Victory Text");
        if (existingGameOver == null)
            existingGameOver = canvas.transform.Find("Game Victory Panel/Game Over Text");
        RectTransform gameOverRect = existingGameOver != null
            ? existingGameOver.GetComponent<RectTransform>()
            : EnsureRectTransform("Game Over Text", canvas.transform, new Vector2(0f, 0f), new Vector2(360f, 70f), TextAnchor.MiddleCenter);
        gameOverText = gameOverRect.GetComponent<Text>();
        if (gameOverText == null)
            gameOverText = gameOverRect.gameObject.AddComponent<Text>();
        gameOverText.alignment = TextAnchor.MiddleCenter;
        gameOverText.fontSize = 58;
        gameOverText.color = Color.white;
        gameOverText.raycastTarget = false;
        gameOverText.gameObject.SetActive(false);

        EnsureGameEndPanels(canvas.transform, gameOverRect);

        RectTransform panel = EnsureRectTransform("Artifact Choice Panel", canvas.transform, Vector2.zero, new Vector2(310f, 360f), TextAnchor.MiddleCenter);
        artifactChoicePanel = panel.gameObject;
        EnsurePanel(panel);

        EnsureStartScreen();

        RemoveArtifactTestButton();
    }

    private void BindExistingCanvasLayout()
    {
        GameObject canvasObject = GameObject.Find("UI Canvas");
        if (canvasObject == null)
            return;

        canvas = canvasObject.GetComponent<Canvas>();
        canvasScaler = canvasObject.GetComponent<CanvasScaler>();
        Transform canvasTransform = canvasObject.transform;

        playerHealthRoot = FindRect(canvasTransform, "Player Health Hearts");
        if (playerHealthRoot != null)
        {
            EnsureArray(ref heartImages, 5);
            EnsureArray(ref heartBackgroundImages, 5);
            for (int i = 0; i < 5; i++)
            {
                Transform heart = playerHealthRoot.Find("Heart " + (i + 1));
                if (heart == null)
                    continue;
                heartBackgroundImages[i] = heart.GetComponent<Image>();
                Transform fill = heart.Find("Fill");
                heartImages[i] = fill != null ? fill.GetComponent<Image>() : null;
            }
        }

        turnSliderRoot = FindRect(canvasTransform, "Turn Progress Slider");
        if (turnSliderRoot != null)
        {
            turnSlider = turnSliderRoot.GetComponent<Slider>();
            turnSliderBackground = FindImage(turnSliderRoot, "Background");
            turnSliderFillArea = FindRect(turnSliderRoot, "Fill Area");
            turnSliderFill = turnSliderFillArea != null ? FindImage(turnSliderFillArea, "Fill") : FindImage(turnSliderRoot, "Fill");
            turnSliderHandleArea = FindRect(turnSliderRoot, "Handle Slide Area");
            turnSliderHandle = turnSliderHandleArea != null ? FindImage(turnSliderHandleArea, "Handle") : FindImage(turnSliderRoot, "Handle");
            bossTurnMarkerRoot = FindRect(turnSliderRoot, "Boss Turn Marker");
            bossTurnMarker = bossTurnMarkerRoot != null ? bossTurnMarkerRoot.GetComponent<Image>() : null;
        }

        RectTransform panel = FindRect(canvasTransform, "Artifact Choice Panel");
        artifactChoicePanel = panel != null ? panel.gameObject : null;
        if (panel != null)
        {
            artifactTitle = FindComponent<Text>(panel, "Title");
            EnsureArtifactTitleJuice();
            EnsureArray(ref artifactChoiceButtons, 3);
            EnsureArray(ref artifactChoiceIcons, 3);
            EnsureArray(ref artifactChoiceNames, 3);
            EnsureArray(ref artifactChoiceDescriptions, 3);
            EnsureArray(ref artifactChoiceLabels, 3);
            for (int i = 0; i < 3; i++)
            {
                Transform choice = panel.Find("Choice " + (i + 1));
                if (choice == null)
                    continue;
                artifactChoiceButtons[i] = choice.GetComponent<Button>();
                artifactChoiceIcons[i] = FindComponent<Image>(choice, "Icon");
                artifactChoiceNames[i] = FindComponent<Text>(choice, "Name");
                artifactChoiceDescriptions[i] = FindComponent<Text>(choice, "Description");
                artifactChoiceLabels[i] = artifactChoiceNames[i];
            }
            artifactCloseButton = FindComponent<Button>(panel, "Close");
        }

        gameVictoryPanel = FindChild(canvasTransform, "Game Victory Panel")?.gameObject;
        gameDefeatPanel = FindChild(canvasTransform, "Game Defeat Panel")?.gameObject;
        victoryText = FindComponent<Text>(canvasTransform, "Game Victory Panel/Victory Text");
        if (victoryText == null)
            victoryText = FindComponent<Text>(canvasTransform, "Game Victory Panel/Game Over Text");
        defeatText = FindComponent<Text>(canvasTransform, "Game Defeat Panel/Defeat Text");
        gameOverText = victoryText != null ? victoryText : FindComponent<Text>(canvasTransform, "Game Over Text");
        EnsureGameEndPanels(canvasTransform, gameOverText != null ? gameOverText.GetComponent<RectTransform>() : null);
        startScreenPanel = FindChild(canvasTransform, "Start Screen")?.gameObject;
        RemoveArtifactTestButton();
    }

    private void RemoveArtifactTestButton()
    {
        if (canvas == null)
            return;

        Transform testButton = canvas.transform.Find("Artifact Test Button");
        if (testButton != null)
        {
            if (Application.isPlaying)
                Destroy(testButton.gameObject);
            else
                DestroyImmediate(testButton.gameObject);
        }

        artifactTestButton = null;
    }

    private RectTransform FindRect(Transform parent, string path)
    {
        Transform target = parent != null ? parent.Find(path) : null;
        return target != null ? target.GetComponent<RectTransform>() : null;
    }

    private Image FindImage(Transform parent, string path)
    {
        return FindComponent<Image>(parent, path);
    }

    private T FindComponent<T>(Transform parent, string path) where T : Component
    {
        Transform target = parent != null ? parent.Find(path) : null;
        return target != null ? target.GetComponent<T>() : null;
    }

    private Transform FindChild(Transform parent, string path)
    {
        return parent != null ? parent.Find(path) : null;
    }

    private void EnsureArray<T>(ref T[] values, int length)
    {
        if (values == null || values.Length != length)
            values = new T[length];
    }

    private void EnsureEventSystem()
    {
        EventSystem eventSystem = FindFirstObjectByType<EventSystem>();
        if (eventSystem == null)
        {
            GameObject eventSystemObject = new GameObject("EventSystem");
            eventSystem = eventSystemObject.AddComponent<EventSystem>();
        }

        // 项目使用新 Input System；没有这个模块时，Canvas Button 会显示但无法点击。
        StandaloneInputModule legacyModule = eventSystem.GetComponent<StandaloneInputModule>();
        if (legacyModule != null)
            DestroyImmediate(legacyModule);
        if (eventSystem.GetComponent<InputSystemUIInputModule>() == null)
            eventSystem.gameObject.AddComponent<InputSystemUIInputModule>();
    }

    private void EnsureGameEndPanels(Transform canvasTransform, RectTransform legacyGameOverRect)
    {
        RectTransform victoryRect = EnsureRectTransform("Game Victory Panel", canvasTransform, Vector2.zero, new Vector2(360f, 640f), TextAnchor.MiddleCenter);
        RectTransform defeatRect = EnsureRectTransform("Game Defeat Panel", canvasTransform, Vector2.zero, new Vector2(360f, 640f), TextAnchor.MiddleCenter);
        gameVictoryPanel = victoryRect.gameObject;
        gameDefeatPanel = defeatRect.gameObject;

        if (legacyGameOverRect != null && legacyGameOverRect.transform.parent == canvasTransform)
        {
            legacyGameOverRect.SetParent(victoryRect, false);
            legacyGameOverRect.name = "Victory Text";
        }

        victoryText = victoryRect.GetComponentInChildren<Text>(true);
        if (victoryText == null)
        {
            RectTransform textRect = EnsureRectTransform("Victory Text", victoryRect, Vector2.zero, new Vector2(360f, 70f), TextAnchor.MiddleCenter);
            victoryText = textRect.gameObject.AddComponent<Text>();
            victoryText.alignment = TextAnchor.MiddleCenter;
            victoryText.fontSize = 58;
            victoryText.color = Color.white;
            victoryText.raycastTarget = false;
        }
        victoryText.text = string.IsNullOrEmpty(victoryText.text) ? "游戏胜利" : victoryText.text;
        gameOverText = victoryText;

        defeatText = FindComponent<Text>(defeatRect, "Defeat Text");
        if (defeatText == null)
        {
            RectTransform textRect = EnsureRectTransform("Defeat Text", defeatRect, Vector2.zero, new Vector2(360f, 70f), TextAnchor.MiddleCenter);
            defeatText = textRect.gameObject.AddComponent<Text>();
            defeatText.alignment = TextAnchor.MiddleCenter;
            defeatText.fontSize = 58;
            defeatText.color = Color.white;
            defeatText.raycastTarget = false;
        }
        defeatText.text = string.IsNullOrEmpty(defeatText.text) ? "游戏结束" : defeatText.text;
        gameVictoryPanel.SetActive(false);
        gameDefeatPanel.SetActive(false);
    }

    private RectTransform EnsureRectTransform(string objectName, Transform parent, Vector2 anchoredPosition, Vector2 size, TextAnchor anchor)
    {
        Transform existing = parent.Find(objectName);
        GameObject objectToUse = existing != null ? existing.gameObject : new GameObject(objectName);
        objectToUse.transform.SetParent(parent, false);
        RectTransform rect = objectToUse.GetComponent<RectTransform>();
        if (rect == null)
            rect = objectToUse.AddComponent<RectTransform>();
        if (existing == null)
        {
            rect.anchorMin = rect.anchorMax = AnchorFor(anchor);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = size;
        }
        return rect;
    }

    private Vector2 AnchorFor(TextAnchor anchor)
    {
        switch (anchor)
        {
            case TextAnchor.LowerLeft: return new Vector2(0f, 0f);
            case TextAnchor.UpperCenter: return new Vector2(0.5f, 1f);
            default: return new Vector2(0.5f, 0.5f);
        }
    }

    private void EnsureHearts()
    {
        if (heartImages == null || heartImages.Length != 5)
            heartImages = new Image[5];
        if (heartBackgroundImages == null || heartBackgroundImages.Length != 5)
            heartBackgroundImages = new Image[5];

        for (int i = 0; i < 5; i++)
        {
            Transform child = playerHealthRoot.Find("Heart " + (i + 1));
            GameObject heartObject = child != null ? child.gameObject : new GameObject("Heart " + (i + 1));
            heartObject.transform.SetParent(playerHealthRoot, false);
            RectTransform rect = heartObject.GetComponent<RectTransform>();
            if (rect == null)
                rect = heartObject.AddComponent<RectTransform>();
            if (child == null)
            {
                rect.anchorMin = rect.anchorMax = new Vector2(0f, 0.5f);
                rect.pivot = new Vector2(0f, 0.5f);
                rect.anchoredPosition = new Vector2(i * 26f, 0f);
                rect.sizeDelta = new Vector2(22f, 22f);
            }
            Image image = heartObject.GetComponent<Image>();
            if (image == null)
                image = heartObject.AddComponent<Image>();
            image.color = playerHeartBackgroundColor;
            image.raycastTarget = false;
            heartBackgroundImages[i] = image;

            Image fill = EnsureImage("Fill", heartObject.transform, Vector2.zero, new Vector2(22f, 22f));
            RectTransform fillRect = fill.rectTransform;
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;
            fillRect.pivot = new Vector2(0.5f, 0.5f);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = 0;
            fill.fillAmount = 1f;
            fill.preserveAspect = true;
            fill.color = playerHeartColor;
            fill.raycastTarget = false;
            heartImages[i] = fill;
        }
    }

    private void EnsureSlider()
    {
        turnSlider = turnSliderRoot.GetComponent<Slider>();
        if (turnSlider == null)
            turnSlider = turnSliderRoot.gameObject.AddComponent<Slider>();
        turnSlider.direction = Slider.Direction.LeftToRight;
        turnSlider.wholeNumbers = true;
        turnSlider.minValue = 0f;
        turnSlider.maxValue = 40f;

        turnSliderBackground = EnsureImage("Background", turnSliderRoot, Vector2.zero, Vector2.zero);
        RectTransform backgroundRect = turnSliderBackground.rectTransform;
        backgroundRect.anchorMin = Vector2.zero;
        backgroundRect.anchorMax = Vector2.one;
        backgroundRect.pivot = new Vector2(0.5f, 0.5f);
        backgroundRect.offsetMin = new Vector2(0f, 0f);
        backgroundRect.offsetMax = new Vector2(0f, 0f);

        turnSliderFillArea = EnsureRectTransform("Fill Area", turnSliderRoot, Vector2.zero, Vector2.zero, TextAnchor.MiddleCenter);
        turnSliderFillArea.anchorMin = new Vector2(0f, 0.5f);
        turnSliderFillArea.anchorMax = new Vector2(1f, 0.5f);
        turnSliderFillArea.pivot = new Vector2(0f, 0.5f);
        turnSliderFillArea.anchoredPosition = Vector2.zero;
        turnSliderFillArea.offsetMin = new Vector2(8f, -7f);
        turnSliderFillArea.offsetMax = new Vector2(-8f, 7f);

        Transform oldFill = turnSliderRoot.Find("Fill");
        if (oldFill != null)
            oldFill.SetParent(turnSliderFillArea, false);
        turnSliderFill = EnsureImage("Fill", turnSliderFillArea, Vector2.zero, Vector2.zero);
        RectTransform fillRect = turnSliderFill.rectTransform;
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.pivot = new Vector2(0f, 0.5f);
        fillRect.anchoredPosition = Vector2.zero;
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;
        turnSliderFill.type = Image.Type.Filled;
        turnSliderFill.fillMethod = Image.FillMethod.Horizontal;
        turnSliderFill.fillOrigin = 0;
        turnSliderFill.fillAmount = 0f;

        turnSliderHandleArea = EnsureRectTransform("Handle Slide Area", turnSliderRoot, Vector2.zero, Vector2.zero, TextAnchor.MiddleCenter);
        turnSliderHandleArea.anchorMin = new Vector2(0f, 0.5f);
        turnSliderHandleArea.anchorMax = new Vector2(1f, 0.5f);
        turnSliderHandleArea.pivot = new Vector2(0.5f, 0.5f);
        turnSliderHandleArea.anchoredPosition = Vector2.zero;
        turnSliderHandleArea.offsetMin = new Vector2(8f, 0f);
        turnSliderHandleArea.offsetMax = new Vector2(-8f, 0f);

        Transform oldHandle = turnSliderRoot.Find("Handle");
        if (oldHandle != null)
            oldHandle.SetParent(turnSliderHandleArea, false);
        turnSliderHandle = EnsureImage("Handle", turnSliderHandleArea, Vector2.zero, new Vector2(22f, 22f));
        RectTransform handleRect = turnSliderHandle.rectTransform;
        // Slider 会根据 value 自动把 Handle 的水平锚点从 0 推到 1。
        // 初始锚点必须在最左端，否则 value=0 时会视觉上停在中间。
        handleRect.anchorMin = handleRect.anchorMax = new Vector2(0f, 0.5f);
        handleRect.pivot = new Vector2(0.5f, 0.5f);
        handleRect.anchoredPosition = Vector2.zero;
        handleRect.sizeDelta = new Vector2(22f, 22f);

        turnSliderBackground.color = new Color(0.12f, 0.04f, 0.05f, 0.95f);
        turnSliderFill.color = new Color(0.25f, 0.85f, 1f, 0.95f);
        turnSliderHandle.color = Color.white;
        turnSlider.fillRect = fillRect;
        turnSlider.handleRect = handleRect;
        turnSlider.targetGraphic = turnSliderHandle;
    }

    private Image EnsureImage(string objectName, Transform parent, Vector2 position, Vector2 size)
    {
        Transform child = parent.Find(objectName);
        GameObject imageObject = child != null ? child.gameObject : new GameObject(objectName);
        imageObject.transform.SetParent(parent, false);
        RectTransform rect = imageObject.GetComponent<RectTransform>();
        if (rect == null)
            rect = imageObject.AddComponent<RectTransform>();
        if (child == null)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }
        Image image = imageObject.GetComponent<Image>();
        if (image == null)
            image = imageObject.AddComponent<Image>();
        return image;
    }

    private void EnsurePanel(RectTransform panel)
    {
        Image panelImage = panel.GetComponent<Image>();
        if (panelImage == null)
            panelImage = panel.gameObject.AddComponent<Image>();
        if (!preserveArtifactEditorValues)
            panelImage.color = new Color(0.05f, 0.07f, 0.12f, 0.96f);

        RectTransform titleRect = EnsureRectTransform("Title", panel, new Vector2(0f, 135f), new Vector2(280f, 40f), TextAnchor.MiddleCenter);
        artifactTitle = titleRect.GetComponent<Text>();
        if (artifactTitle == null)
            artifactTitle = titleRect.gameObject.AddComponent<Text>();
        EnsureArtifactTitleJuice();
        if (!preserveArtifactEditorValues)
        {
            artifactTitle.alignment = TextAnchor.MiddleCenter;
            artifactTitle.fontSize = 24;
            artifactTitle.color = Color.white;
        }

        for (int i = 0; i < 3; i++)
        {
            Transform existingButton = panel.Find("Choice " + (i + 1));
            RectTransform buttonRect = EnsureRectTransform("Choice " + (i + 1), panel, new Vector2(0f, 78f - i * 78f), new Vector2(280f, 66f), TextAnchor.MiddleCenter);
            if (!preserveArtifactEditorValues || existingButton == null)
            {
                buttonRect.anchoredPosition = new Vector2(0f, 78f - i * 78f);
                buttonRect.sizeDelta = new Vector2(280f, 66f);
            }
            artifactChoiceButtons[i] = buttonRect.GetComponent<Button>();
            if (artifactChoiceButtons[i] == null)
                artifactChoiceButtons[i] = buttonRect.gameObject.AddComponent<Button>();
            Image buttonImage = buttonRect.GetComponent<Image>();
            bool createdButtonImage = buttonImage == null;
            if (buttonImage == null)
                buttonImage = buttonRect.gameObject.AddComponent<Image>();
            artifactChoiceButtons[i].interactable = true;
            artifactChoiceButtons[i].targetGraphic = buttonImage;
            if (!preserveArtifactEditorValues || createdButtonImage)
                buttonImage.color = new Color(0.15f, 0.35f, 0.65f, 1f);

            Transform existingIcon = buttonRect.Find("Icon");
            RectTransform iconRect = EnsureRectTransform("Icon", buttonRect, new Vector2(-110f, 0f), new Vector2(50f, 50f), TextAnchor.MiddleCenter);
            if (!preserveArtifactEditorValues || existingIcon == null)
            {
                iconRect.anchoredPosition = new Vector2(-110f, 0f);
                iconRect.sizeDelta = new Vector2(50f, 50f);
            }
            artifactChoiceIcons[i] = iconRect.GetComponent<Image>();
            if (artifactChoiceIcons[i] == null)
                artifactChoiceIcons[i] = iconRect.gameObject.AddComponent<Image>();
            artifactChoiceIcons[i].preserveAspect = true;
            artifactChoiceIcons[i].raycastTarget = false;

            Transform existingName = buttonRect.Find("Name");
            RectTransform nameRect = EnsureRectTransform("Name", buttonRect, new Vector2(20f, 17f), new Vector2(200f, 24f), TextAnchor.MiddleCenter);
            if (!preserveArtifactEditorValues || existingName == null)
            {
                nameRect.anchoredPosition = new Vector2(20f, 17f);
                nameRect.sizeDelta = new Vector2(200f, 24f);
            }
            artifactChoiceNames[i] = nameRect.GetComponent<Text>();
            if (artifactChoiceNames[i] == null)
                artifactChoiceNames[i] = nameRect.gameObject.AddComponent<Text>();
            if (!preserveArtifactEditorValues)
            {
                artifactChoiceNames[i].alignment = TextAnchor.MiddleLeft;
                artifactChoiceNames[i].fontSize = 19;
                artifactChoiceNames[i].fontStyle = FontStyle.Bold;
                artifactChoiceNames[i].color = Color.white;
            }
            artifactChoiceNames[i].raycastTarget = false;

            Transform existingDescription = buttonRect.Find("Description");
            RectTransform descriptionRect = EnsureRectTransform("Description", buttonRect, new Vector2(20f, -13f), new Vector2(200f, 32f), TextAnchor.MiddleCenter);
            if (!preserveArtifactEditorValues || existingDescription == null)
            {
                descriptionRect.anchoredPosition = new Vector2(20f, -13f);
                descriptionRect.sizeDelta = new Vector2(200f, 32f);
            }
            artifactChoiceDescriptions[i] = descriptionRect.GetComponent<Text>();
            if (artifactChoiceDescriptions[i] == null)
                artifactChoiceDescriptions[i] = descriptionRect.gameObject.AddComponent<Text>();
            if (!preserveArtifactEditorValues)
            {
                artifactChoiceDescriptions[i].alignment = TextAnchor.UpperLeft;
                artifactChoiceDescriptions[i].fontSize = 11;
                artifactChoiceDescriptions[i].color = new Color(0.88f, 0.94f, 1f, 1f);
                artifactChoiceDescriptions[i].horizontalOverflow = HorizontalWrapMode.Wrap;
                artifactChoiceDescriptions[i].verticalOverflow = VerticalWrapMode.Truncate;
            }
            artifactChoiceDescriptions[i].raycastTarget = false;

            // 保留旧的公开标签引用，方便已有 Inspector 配置继续工作。
            artifactChoiceLabels[i] = artifactChoiceNames[i];
        }

        ApplyArtifactFont();

        RectTransform closeRect = EnsureRectTransform("Close", panel, new Vector2(0f, -140f), new Vector2(150f, 40f), TextAnchor.MiddleCenter);
        artifactCloseButton = closeRect.GetComponent<Button>();
        if (artifactCloseButton == null)
            artifactCloseButton = closeRect.gameObject.AddComponent<Button>();
        Image closeImage = closeRect.GetComponent<Image>();
        bool createdCloseImage = closeImage == null;
        if (closeImage == null)
            closeImage = closeRect.gameObject.AddComponent<Image>();
        artifactCloseButton.interactable = true;
        artifactCloseButton.targetGraphic = closeImage;
        if (!preserveArtifactEditorValues || createdCloseImage)
            closeImage.color = new Color(0.3f, 0.3f, 0.35f, 1f);
        Text closeText = EnsureTextChild(closeRect, "关闭");
        if (!preserveArtifactEditorValues)
            closeText.fontSize = 18;
        closeText.raycastTarget = false;
    }

    private void EnsureStartScreen()
    {
        RectTransform panel = EnsureRectTransform("Start Screen", canvas.transform, Vector2.zero, Vector2.zero, TextAnchor.MiddleCenter);
        panel.anchorMin = Vector2.zero;
        panel.anchorMax = Vector2.one;
        panel.pivot = new Vector2(0.5f, 0.5f);
        panel.offsetMin = Vector2.zero;
        panel.offsetMax = Vector2.zero;
        startScreenPanel = panel.gameObject;

        startScreenBackground = EnsureImage("Background", panel, Vector2.zero, Vector2.zero);
        RectTransform backgroundRect = startScreenBackground.rectTransform;
        backgroundRect.anchorMin = Vector2.zero;
        backgroundRect.anchorMax = Vector2.one;
        backgroundRect.offsetMin = Vector2.zero;
        backgroundRect.offsetMax = Vector2.zero;
        startScreenBackground.sprite = startScreenBackgroundSprite;
        startScreenBackground.color = new Color(0.055f, 0.09f, 0.16f, 1f);
        startScreenBackground.raycastTarget = true;

        RectTransform logoRect = EnsureRectTransform("Logo", panel, new Vector2(0f, 115f), new Vector2(250f, 100f), TextAnchor.MiddleCenter);
        startScreenLogo = logoRect.GetComponent<Image>();
        if (startScreenLogo == null)
            startScreenLogo = logoRect.gameObject.AddComponent<Image>();
        startScreenLogo.sprite = startScreenLogoSprite;
        startScreenLogo.color = startScreenLogoSprite != null ? Color.white : new Color(1f, 1f, 1f, 0f);
        startScreenLogo.preserveAspect = true;
        startScreenLogo.raycastTarget = false;
        startScreenLogoText = EnsureTextChild(logoRect, "MOBILE BOUNCE");
        startScreenLogoText.fontSize = 30;
        startScreenLogoText.fontStyle = FontStyle.Bold;
        startScreenLogoText.color = Color.white;
        startScreenLogoText.raycastTarget = false;
        startScreenLogoText.gameObject.SetActive(startScreenLogoSprite == null);

        RectTransform startRect = EnsureRectTransform("Start Button", panel, new Vector2(0f, -20f), new Vector2(220f, 54f), TextAnchor.MiddleCenter);
        startButton = startRect.GetComponent<Button>();
        if (startButton == null)
            startButton = startRect.gameObject.AddComponent<Button>();
        Image startImage = startRect.GetComponent<Image>();
        if (startImage == null)
            startImage = startRect.gameObject.AddComponent<Image>();
        startButton.targetGraphic = startImage;
        startButton.interactable = true;
        startImage.color = new Color(0.12f, 0.42f, 0.75f, 1f);
        startButtonText = EnsureTextChild(startRect, "开始游戏");
        startButtonText.fontSize = 22;
        startButtonText.raycastTarget = false;

        RectTransform languageRect = EnsureRectTransform("Language Button", panel, new Vector2(0f, -92f), new Vector2(220f, 44f), TextAnchor.MiddleCenter);
        languageButton = languageRect.GetComponent<Button>();
        if (languageButton == null)
            languageButton = languageRect.gameObject.AddComponent<Button>();
        Image languageImage = languageRect.GetComponent<Image>();
        if (languageImage == null)
            languageImage = languageRect.gameObject.AddComponent<Image>();
        languageButton.targetGraphic = languageImage;
        languageButton.interactable = true;
        languageImage.color = new Color(0.2f, 0.25f, 0.34f, 1f);
        languageButtonText = EnsureTextChild(languageRect, "更换语言");
        languageButtonText.fontSize = 17;
        languageButtonText.raycastTarget = false;
    }

    private Text EnsureTextChild(RectTransform parent, string textValue)
    {
        bool created = parent.Find("Text") == null;
        RectTransform rect = EnsureRectTransform("Text", parent, Vector2.zero, parent.sizeDelta, TextAnchor.MiddleCenter);
        Text text = rect.GetComponent<Text>();
        if (text == null)
        {
            text = rect.gameObject.AddComponent<Text>();
            created = true;
        }
        if (created || string.IsNullOrEmpty(text.text))
            text.text = textValue;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.white;
        return text;
    }

    private void EnsureArtifactDefinitions()
    {
        if (artifactDefinitions != null && artifactDefinitions.Length > 0)
        {
            EnsureArtifactKeys();
            return;
        }

        artifactDefinitions = new[]
        {
            new ArtifactCardDefinition { artifactName = "火焰煎蛋", displayName = "火焰煎蛋", description = "命中后点燃狐狸，回合结束额外造成100%基础伤害。" },
            new ArtifactCardDefinition { artifactName = "雪球鸡蛋", displayName = "雪球鸡蛋", description = "每次反弹增加10%伤害，最高180%，达到后碎裂。" },
            new ArtifactCardDefinition { artifactName = "铁蛋", displayName = "铁蛋", description = "造成150%伤害并穿透狐狸，撞墙时仍会反弹。" },
            new ArtifactCardDefinition { artifactName = "雷电鸡蛋", displayName = "雷电鸡蛋", description = "命中造成50%伤害，随机连锁2格内1只狐狸。" },
            new ArtifactCardDefinition { artifactName = "太阳蛋", displayName = "太阳蛋", description = "命中造成50%伤害，25%概率生成日光光柱。" },
            new ArtifactCardDefinition { artifactName = "宝宝蛋", displayName = "宝宝蛋", description = "造成50%伤害，每经过一个波次伤害增加3%。" },
            new ArtifactCardDefinition { artifactName = "分裂鸡蛋", displayName = "分裂鸡蛋", description = "命中后分裂出2颗小分裂蛋，造成30%伤害。" }
        };
        EnsureArtifactKeys();
    }

    private void EnsureArtifactKeys()
    {
        string[] keys = { "火焰煎蛋", "雪球鸡蛋", "铁蛋", "雷电鸡蛋", "太阳蛋", "宝宝蛋", "分裂鸡蛋" };
        string[] templates = { "Fire Egg", "Snow Egg", "Iron Egg", "Thunder Egg", "Sun Egg", "Baby Egg", "Split Egg" };
        for (int i = 0; i < artifactDefinitions.Length; i++)
        {
            ArtifactCardDefinition d = artifactDefinitions[i];
            if (d == null || !string.IsNullOrEmpty(d.gameplayKey)) continue;
            for (int j = 0; j < keys.Length; j++)
                if (d.artifactName == keys[j]
                    || (d.cardTemplate != null && d.cardTemplate.name == "Companion " + templates[j] + " Card")
                    || (d.projectileTemplate != null && d.projectileTemplate.name == templates[j]))
                {
                    d.gameplayKey = keys[j];
                    break;
                }
            // Older seven-entry scenes retain the original fixed slot order.
            if (string.IsNullOrEmpty(d.gameplayKey) && artifactDefinitions.Length == keys.Length)
                d.gameplayKey = keys[i];
        }
    }

    public ArtifactCardDefinition GetArtifactDefinition(string artifactName)
    {
        EnsureArtifactDefinitions();
        for (int i = 0; i < artifactDefinitions.Length; i++)
        {
            ArtifactCardDefinition definition = artifactDefinitions[i];
            if (definition == null || (definition.GameplayKey != artifactName
                && definition.artifactName != artifactName && definition.displayName != artifactName))
                continue;
            if (string.IsNullOrEmpty(definition.displayName))
                definition.displayName = artifactName;
            if (definition.icon == null)
                definition.icon = FindLibrarySprite(FindFirstObjectByType<MobileBounceVisualLibrary>(), GetArtifactTemplateName(artifactName));
            return definition;
        }

        return new ArtifactCardDefinition
        {
            artifactName = artifactName,
            displayName = artifactName,
            description = "选择后获得该神器。",
            icon = FindLibrarySprite(FindFirstObjectByType<MobileBounceVisualLibrary>(), GetArtifactTemplateName(artifactName))
        };
    }

    private string GetArtifactTemplateName(string artifactName)
    {
        switch (artifactName)
        {
            case "火焰煎蛋": return "Fire Egg";
            case "雪球鸡蛋": return "Snow Egg";
            case "铁蛋": return "Iron Egg";
            case "雷电鸡蛋": return "Thunder Egg";
            case "太阳蛋": return "Sun Egg";
            case "宝宝蛋": return "Baby Egg";
            case "分裂鸡蛋": return "Split Egg";
            default: return "Egg";
        }
    }

    private void ApplyArtifactFont()
    {
        if (preserveArtifactEditorValues || artifactFont == null)
            return;
        if (artifactTitle != null)
            artifactTitle.font = artifactFont;
        for (int i = 0; i < artifactChoiceNames.Length; i++)
        {
            if (artifactChoiceNames[i] != null)
                artifactChoiceNames[i].font = artifactFont;
            if (artifactChoiceDescriptions[i] != null)
                artifactChoiceDescriptions[i].font = artifactFont;
        }
    }
}
