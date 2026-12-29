using UnityEngine;
using UnityEngine.UI;

[ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(Text))]
public sealed class GameLocalizedText : MonoBehaviour
{
    [Tooltip("对应 GameLocalization 文案表的 Key。")]
    public string key;
    [TextArea] public string fallback;
    [Tooltip("英文较长时，在文本框内自动缩小字号。中文保持原样。")]
    public bool fitEnglishToRect;
    [Min(1)] public int minimumEnglishFontSize = 8;
    private bool fitting;
    private bool originalBestFit;
    private int originalMin, originalMax;

    private void OnEnable() { GameLocalization.LanguageChanged += Apply; Apply(); }
    private void OnDisable() { GameLocalization.LanguageChanged -= Apply; }
    private void OnValidate() { Apply(); }

    public void SetKey(string newKey, string fallbackText)
    {
        key = newKey;
        fallback = fallbackText;
        Apply();
    }

    public void Apply()
    {
        Text text = GetComponent<Text>();
        if (text != null && !string.IsNullOrEmpty(key))
        {
            text.text = GameLocalization.GetText(key, fallback);
            if (fitEnglishToRect && Application.isPlaying && GameLocalization.CurrentLanguage == GameLanguage.English)
            {
                if (!fitting)
                {
                    originalBestFit = text.resizeTextForBestFit;
                    originalMin = text.resizeTextMinSize;
                    originalMax = text.resizeTextMaxSize;
                    fitting = true;
                }
                text.resizeTextForBestFit = true;
                text.resizeTextMaxSize = text.fontSize;
                text.resizeTextMinSize = Mathf.Clamp(minimumEnglishFontSize, 1, Mathf.Max(1, text.fontSize));
            }
            else if (fitting)
            {
                text.resizeTextForBestFit = originalBestFit;
                text.resizeTextMinSize = originalMin;
                text.resizeTextMaxSize = originalMax;
                fitting = false;
            }
        }
    }
}
