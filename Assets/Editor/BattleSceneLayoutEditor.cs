#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;

public static class BattleSceneLayoutEditor
{
    [MenuItem("Tools/Breakout/编辑战斗场景布局")]
    public static void FocusLayout()
    {
        if (Application.isPlaying) { Debug.LogWarning("请先停止运行，再调整并保存场景布局。"); return; }
        BattleSceneLayout layout = Object.FindFirstObjectByType<BattleSceneLayout>();
        if (layout == null) { Debug.LogWarning("等待素材库初始化完成后再打开布局。"); return; }
        Selection.activeGameObject = layout.gameObject;
        SceneView.lastActiveSceneView?.Frame(new Bounds(layout.grid != null ? layout.grid.position : Vector3.zero,
            new Vector3(14f, 22f, 1f)), false);
        EditorGUIUtility.PingObject(layout.gameObject);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(layout.gameObject.scene);
    }
}
#endif
