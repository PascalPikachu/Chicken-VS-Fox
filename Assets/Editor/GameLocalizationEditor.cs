#if UNITY_EDITOR
using UnityEditor;

public static class GameLocalizationEditor
{
    [MenuItem("Tools/Breakout/编辑中英文文案")]
    public static void SelectTable()
    {
        Selection.activeObject = GameLocalization.Table;
        EditorGUIUtility.PingObject(GameLocalization.Table);
    }
}
#endif
