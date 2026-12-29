using System;
using UnityEngine;
using UnityEngine.UI;

[ExecuteAlways]
public sealed class GameFontLibrary : MonoBehaviour
{
    [Serializable]
    public class Entry
    {
        public string usage;
        public Text target;
        [Tooltip("运行时生成的文字用途，通常无需修改。")]
        public string dynamicKey;
        public Font font;
        [Min(1)] public int fontSize = 24;
        [TextArea] public string content;
        [Tooltip("动态的小鸡名称、简介等请勿开启，避免覆盖游戏内容；静态提示可开启。")]
        public bool overrideContent;
        public TextMesh preview;
        [SerializeField, HideInInspector] internal bool styleInitialized;
        [SerializeField, HideInInspector] internal Font lastFont;
        [SerializeField, HideInInspector] internal int lastSize;
    }

    [Header("字体文件引用清单 修改具体文字请使用下方 Entries")]
    public Font[] fontFiles;
    [Header("文字用途 字体 内容与字号")]
    public Entry[] entries = new Entry[0];
    private readonly System.Collections.Generic.Dictionary<Text, string> dynamicTexts = new System.Collections.Generic.Dictionary<Text, string>();
    private bool runtimeStyleApplied;

    public void RegisterDynamicText(Text text, string key) { if (text != null) dynamicTexts[text] = key; }

    private void LateUpdate() { Apply(); }
    public void Apply()
    {
        bool forceLibrary = Application.isPlaying && !runtimeStyleApplied;
        foreach (Entry entry in entries)
        {
            if (entry == null) continue;
            SynchronizeStyle(entry, forceLibrary);
            int size = Mathf.Max(1, entry.fontSize);
            if (entry.target != null)
            {
                if (entry.font != null && entry.target.font != entry.font) entry.target.font = entry.font;
                if (entry.target.fontSize != size) entry.target.fontSize = size;
                if (entry.overrideContent && entry.target.GetComponent<GameLocalizedText>() == null
                    && entry.target.text != entry.content) entry.target.text = entry.content;
            }
            if (!string.IsNullOrEmpty(entry.dynamicKey))
                foreach (var pair in dynamicTexts)
                    if (pair.Key != null && pair.Value == entry.dynamicKey)
                    {
                        if (entry.font != null) pair.Key.font = entry.font;
                        pair.Key.fontSize = size;
                    }
            if (entry.preview == null) continue;
            string sample = entry.overrideContent ? entry.content :
                entry.target != null && !string.IsNullOrEmpty(entry.target.text) ? entry.target.text : entry.content;
            entry.preview.text = entry.usage + "  [" + size + "]\n" + sample;
            entry.preview.fontSize = size;
            if (entry.font != null) entry.preview.font = entry.font;
            MeshRenderer renderer = entry.preview.GetComponent<MeshRenderer>();
            if (renderer != null)
            {
                renderer.enabled = !Application.isPlaying;
                if (entry.font != null) renderer.sharedMaterial = entry.font.material;
            }
        }
        if (Application.isPlaying) runtimeStyleApplied = true;
    }

    private void SynchronizeStyle(Entry entry, bool forceLibrary)
    {
        Font font = entry.font;
        int size = Mathf.Max(1, entry.fontSize);
        if (!forceLibrary)
        {
            if (!entry.styleInitialized)
            {
                // Preserve existing Canvas edits when upgrading older scenes.
                if (entry.target != null)
                {
                    font = entry.target.font;
                    size = entry.target.fontSize;
                }
            }
            else
            {
                // Changes in Entries win if multiple places were edited together.
                if (font == entry.lastFont)
                {
                    if (entry.target != null && entry.target.font != entry.lastFont)
                        font = entry.target.font;
                    else if (entry.preview != null && entry.preview.font != entry.lastFont)
                        font = entry.preview.font;
                }
                if (size == entry.lastSize)
                {
                    if (entry.target != null && entry.target.fontSize != entry.lastSize)
                        size = entry.target.fontSize;
                    else if (entry.preview != null && entry.preview.fontSize != entry.lastSize)
                        size = entry.preview.fontSize;
                }
            }
        }
        size = Mathf.Max(1, size);
        bool changed = !entry.styleInitialized || entry.font != font || entry.fontSize != size
            || entry.lastFont != font || entry.lastSize != size;
        entry.font = entry.lastFont = font;
        entry.fontSize = entry.lastSize = size;
        entry.styleInitialized = true;
#if UNITY_EDITOR
        if (changed && !Application.isPlaying)
        {
            UnityEditor.EditorUtility.SetDirty(this);
            if (entry.target != null) UnityEditor.EditorUtility.SetDirty(entry.target);
            if (entry.preview != null) UnityEditor.EditorUtility.SetDirty(entry.preview);
            if (gameObject.scene.IsValid())
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
        }
#endif
    }
}
