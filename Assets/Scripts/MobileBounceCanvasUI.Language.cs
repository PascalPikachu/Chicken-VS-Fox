using UnityEngine;
using UnityEngine.UI;

public partial class MobileBounceCanvasUI
{
    [Header("中英文语言选择")]
    public GameLocalization localizationTable;
    public GameObject languageSelectionPanel;
    public Button chineseLanguageButton;
    public Button englishLanguageButton;
    public Button languageCloseButton;
    public Text languagePanelTitle;
    [SerializeField, HideInInspector] private bool languageButtonPositionInitialized;
    public bool IsLanguageSelectionOpen => languageSelectionPanel != null && languageSelectionPanel.activeInHierarchy;

    private static void LocalizeLabel(Text text, string key, string fallback)
    {
        if (text == null) return;
        GameLocalizedText localized = text.GetComponent<GameLocalizedText>();
        if (localized == null) localized = text.gameObject.AddComponent<GameLocalizedText>();
        localized.SetKey(key, fallback);
    }

    private void SetArtifactLabel(Text text, ArtifactCardDefinition definition, bool description)
    {
        if (definition == null) return;
        LocalizeLabel(text, GameLocalization.ArtifactPrefix(definition.GameplayKey) +
            (description ? ".description" : ".name"), description ? definition.description : definition.displayName);
        if (text != null)
        {
            GameLocalizedText localized = text.GetComponent<GameLocalizedText>();
            localized.fitEnglishToRect = true;
            localized.Apply();
        }
    }

    private Font LanguageUIFont()
    {
        Transform hint = startScreenPanel != null ? startScreenPanel.transform.Find("Click Anywhere Hint") : null;
        Text hintText = hint != null ? hint.GetComponent<Text>() : null;
        return hintText != null && hintText.font != null ? hintText.font :
            languageButtonText != null && languageButtonText.font != null ? languageButtonText.font :
            artifactFont != null ? artifactFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
    }

    [ContextMenu("创建或刷新语言选择界面")]
    public void EnsureLanguageUI()
    {
        if (canvas == null || startScreenPanel == null) return;
        if (localizationTable == null) localizationTable = GameLocalization.Table;
        Font font = LanguageUIFont();
        if (languageButton == null)
            languageButton = CreateLanguageButton("Language Button", startScreenPanel.transform,
                new Vector2(76f, 32f), Vector2.zero, "ui.language", "语言", font);
        languageButtonText = languageButton.GetComponentInChildren<Text>(true);
        if (!languageButtonPositionInitialized)
        {
            RectTransform rect = languageButton.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one;
            rect.anchoredPosition = new Vector2(-16f, -16f);
            rect.sizeDelta = new Vector2(76f, 32f);
            languageButtonPositionInitialized = true;
        }
        languageButton.gameObject.SetActive(true);
        languageButton.transform.SetAsLastSibling();
        if (languageButtonText != null)
        {
            RectTransform labelRect = languageButtonText.rectTransform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = labelRect.offsetMax = Vector2.zero;
            languageButtonText.fontSize = 16;
        }
        LocalizeLabel(languageButtonText, "ui.language", "语言");
        languageButton.onClick.RemoveAllListeners();
        languageButton.onClick.AddListener(OpenLanguageSelection);
        if (languageButton.GetComponent<UIButtonJuice>() == null) languageButton.gameObject.AddComponent<UIButtonJuice>();

        if (languageSelectionPanel == null)
        {
            RectTransform overlay = NewLanguageRect("Language Selection Panel", canvas.transform, Vector2.zero, Vector2.zero);
            overlay.anchorMin = Vector2.zero;
            overlay.anchorMax = Vector2.one;
            overlay.offsetMin = overlay.offsetMax = Vector2.zero;
            languageSelectionPanel = overlay.gameObject;
            Image shade = overlay.gameObject.AddComponent<Image>();
            shade.color = new Color(0f, 0f, 0f, .65f);
            RectTransform card = NewLanguageRect("Window", overlay, new Vector2(280f, 242f), Vector2.zero);
            Image background = card.gameObject.AddComponent<Image>();
            background.color = new Color(.24f, .19f, .10f, 1f);
            RectTransform titleRect = NewLanguageRect("Title", card, new Vector2(246f, 40f), new Vector2(0f, 82f));
            languagePanelTitle = CreateLanguageText(titleRect, font, 21);
            chineseLanguageButton = CreateLanguageButton("Chinese", card, new Vector2(224f, 44f),
                new Vector2(0f, 27f), "ui.language.chinese", "中文", font);
            englishLanguageButton = CreateLanguageButton("English", card, new Vector2(224f, 44f),
                new Vector2(0f, -27f), "ui.language.english", "English", font);
            languageCloseButton = CreateLanguageButton("Close", card, new Vector2(112f, 32f),
                new Vector2(0f, -88f), "ui.close", "关闭", font);
            languageSelectionPanel.SetActive(false);
        }
        LocalizeLabel(languagePanelTitle, "ui.language.title", "选择语言");
        BindLanguageButton(chineseLanguageButton, GameLanguage.Chinese);
        BindLanguageButton(englishLanguageButton, GameLanguage.English);
        if (languageCloseButton != null)
        {
            languageCloseButton.onClick.RemoveAllListeners();
            languageCloseButton.onClick.AddListener(CloseLanguageSelection);
        }
        StartScreenClickAnywhere start = startScreenPanel.GetComponent<StartScreenClickAnywhere>();
        if (start != null) start.IsStartBlocked = () => IsLanguageSelectionOpen;
        LocalizeLabel(startButtonText, "ui.start", "开始游戏");
        Transform hintTransform = startScreenPanel.transform.Find("Click Anywhere Hint");
        if (hintTransform != null) LocalizeLabel(hintTransform.GetComponent<Text>(), "ui.start.hint", "点击任意位置开始游戏");
        LocalizeLabel(victoryText, "ui.win", "游戏胜利");
        LocalizeLabel(defeatText, "ui.lose", "游戏结束");
        if (artifactCloseButton != null) LocalizeLabel(artifactCloseButton.GetComponentInChildren<Text>(true), "ui.close", "关闭");
        RefreshLanguageSelection();
    }

    private void BindLanguageButton(Button button, GameLanguage language)
    {
        if (button == null) return;
        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(() =>
        {
            GameLocalization.SetLanguage(language);
            RefreshLanguageSelection();
            CloseLanguageSelection();
        });
    }

    private void RefreshLanguageSelection()
    {
        Color selected = new Color(.35f, .55f, .25f, 1f);
        Color normal = new Color(.46f, .33f, .16f, 1f);
        GameLanguage language = Application.isPlaying ? GameLocalization.CurrentLanguage : GameLanguage.Chinese;
        SetLanguageButtonColor(chineseLanguageButton, language == GameLanguage.Chinese ? selected : normal);
        SetLanguageButtonColor(englishLanguageButton, language == GameLanguage.English ? selected : normal);
    }

    private static void SetLanguageButtonColor(Button button, Color color)
    {
        if (button == null || button.image == null) return;
        // Keyboard focus and pointer hover must not look like language selection.
        // Keep UIButtonJuice's scale animation, but disable the default color tween.
        button.transition = UnityEngine.UI.Selectable.Transition.None;
        button.image.CrossFadeColor(Color.white, 0f, true, true);
        button.image.color = color;
    }

    public void OpenLanguageSelection()
    {
        if (!Application.isPlaying) return;
        if (languageSelectionPanel == null) EnsureLanguageUI();
        if (languageSelectionPanel == null) return;
        languageSelectionPanel.transform.SetAsLastSibling();
        languageSelectionPanel.SetActive(true);
        startScreenPanel.GetComponent<StartScreenClickAnywhere>()?.SuppressStartClick();
        RefreshLanguageSelection();
    }

    public void CloseLanguageSelection()
    {
        if (languageSelectionPanel != null) languageSelectionPanel.SetActive(false);
        if (startScreenPanel != null) startScreenPanel.GetComponent<StartScreenClickAnywhere>()?.SuppressStartClick();
    }

    private static RectTransform NewLanguageRect(string name, Transform parent, Vector2 size, Vector2 position)
    {
        RectTransform rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
        return rect;
    }

    private static Text CreateLanguageText(RectTransform rect, Font font, int size)
    {
        Text text = rect.gameObject.AddComponent<Text>();
        text.font = font;
        text.fontSize = size;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.white;
        text.raycastTarget = false;
        return text;
    }

    private static Button CreateLanguageButton(string name, Transform parent, Vector2 size, Vector2 position,
        string key, string fallback, Font font)
    {
        RectTransform rect = NewLanguageRect(name, parent, size, position);
        Image image = rect.gameObject.AddComponent<Image>();
        image.color = new Color(.46f, .33f, .16f, 1f);
        Button button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        RectTransform label = NewLanguageRect("Text", rect, Vector2.zero, Vector2.zero);
        label.anchorMin = Vector2.zero;
        label.anchorMax = Vector2.one;
        label.offsetMin = label.offsetMax = Vector2.zero;
        LocalizeLabel(CreateLanguageText(label, font, 19), key, fallback);
        rect.gameObject.AddComponent<UIButtonJuice>();
        return button;
    }
}
