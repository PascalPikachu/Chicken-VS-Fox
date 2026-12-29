using System;
using UnityEngine;

public enum GameLanguage { Chinese = 0, English = 1 }

[CreateAssetMenu(menuName = "Breakout/中英文文案表", fileName = "GameLocalization")]
public sealed class GameLocalization : ScriptableObject
{
    [Serializable]
    public class Entry
    {
        [Tooltip("固定编号。修改翻译时请保留此编号。")]
        public string key;
        [TextArea(1, 5)] public string chinese;
        [TextArea(1, 5)] public string english;
    }

    public const string PreferenceKey = "Breakout.Language";
    public Entry[] entries = new Entry[0];
    private static GameLocalization instance;
    private static bool loaded;
    private static GameLanguage current;
    public static event Action LanguageChanged;

    public static GameLocalization Table
    {
        get { if (instance == null) instance = Resources.Load<GameLocalization>("GameLocalization"); return instance; }
    }
    public static GameLanguage CurrentLanguage
    {
        get
        {
            if (!loaded)
            {
                current = (GameLanguage)Mathf.Clamp(PlayerPrefs.GetInt(PreferenceKey, 0), 0, 1);
                loaded = true;
            }
            return current;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        loaded = false;
        instance = null;
        LanguageChanged = null;
    }

    public static void SetLanguage(GameLanguage language)
    {
        current = language == GameLanguage.English ? GameLanguage.English : GameLanguage.Chinese;
        loaded = true;
        PlayerPrefs.SetInt(PreferenceKey, (int)current);
        PlayerPrefs.Save();
        LanguageChanged?.Invoke();
    }

    public static string GetText(string key, string fallback = "")
    {
        return GetText(key, Application.isPlaying ? CurrentLanguage : GameLanguage.Chinese, fallback);
    }

    public static string GetText(string key, GameLanguage language, string fallback = "")
    {
        GameLocalization table = Table;
        if (table != null && table.entries != null)
            foreach (Entry entry in table.entries)
                if (entry != null && entry.key == key)
                {
                    string value = language == GameLanguage.English ? entry.english : entry.chinese;
                    if (!string.IsNullOrEmpty(value)) return value;
                    if (!string.IsNullOrEmpty(entry.chinese)) return entry.chinese;
                    break;
                }
        return fallback ?? "";
    }

    public static string ArtifactPrefix(string gameplayKey)
    {
        switch (gameplayKey)
        {
            case "火焰煎蛋": return "artifact.fire";
            case "雪球鸡蛋": return "artifact.snow";
            case "铁蛋": return "artifact.iron";
            case "雷电鸡蛋": return "artifact.lightning";
            case "太阳蛋": return "artifact.sun";
            case "宝宝蛋": return "artifact.baby";
            case "分裂鸡蛋": return "artifact.split";
            default: return "artifact." + gameplayKey;
        }
    }

    private void OnValidate() { LanguageChanged?.Invoke(); }
}
