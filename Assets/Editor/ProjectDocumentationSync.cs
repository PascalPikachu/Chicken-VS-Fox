using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class ProjectDocumentationSync
{
    private static double nextCheck;
    static ProjectDocumentationSync() { EditorApplication.update += Tick; }
    private static void Tick()
    {
        if (EditorApplication.isCompiling || EditorApplication.isPlayingOrWillChangePlaymode ||
            EditorApplication.timeSinceStartup < nextCheck) return;
        nextCheck = EditorApplication.timeSinceStartup + 2;
        Sync();
    }
    [MenuItem("Tools/Breakout/同步项目说明文档")]
    public static void Sync()
    {
        string root = Path.GetDirectoryName(Application.dataPath);
        string outsideRoot = Path.Combine(root, "AAA_操作文档");
        string insideRoot = Path.Combine(Application.dataPath, "AAA_操作文档");
        Directory.CreateDirectory(outsideRoot);
        Directory.CreateDirectory(insideRoot);
        var files = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string folder in new[] { outsideRoot, insideRoot })
            foreach (string path in Directory.GetFiles(folder, "*", SearchOption.AllDirectories))
            {
                string extension = Path.GetExtension(path).ToLowerInvariant();
                if (extension == ".md" || extension == ".txt" || extension == ".pdf" || extension == ".docx")
                    files.Add(path.Substring(folder.Length + 1));
            }
        bool refresh = false;
        foreach (string file in files)
        {
            try
            {
                string outside = Path.Combine(outsideRoot, file);
                string inside = Path.Combine(insideRoot, file);
                string key = "Breakout.DocSync.FolderV2." + root + "." + file;
                byte[] a = File.Exists(outside) ? File.ReadAllBytes(outside) : null;
                byte[] b = File.Exists(inside) ? File.ReadAllBytes(inside) : null;
                if (a == null && b == null) continue;
                string ha = Hash(a), hb = Hash(b), previous = EditorPrefs.GetString(key, "");
                if (ha == hb) { EditorPrefs.SetString(key, ha); continue; }
                if (a != null && b != null && previous != ha && previous != hb)
                {
                    Debug.LogWarning("文档两边均有未同步修改，请手动合并后保持两份内容一致：" + file);
                    continue;
                }
                bool copyOutside = a != null && (b == null || hb == previous);
                string target = copyOutside ? inside : outside;
                Directory.CreateDirectory(Path.GetDirectoryName(target));
                File.WriteAllBytes(target, copyOutside ? a : b);
                EditorPrefs.SetString(key, copyOutside ? ha : hb);
                refresh |= copyOutside;
            }
            catch (Exception e) { Debug.LogWarning("文档同步失败：" + file + " / " + e.Message); }
        }
        if (refresh) AssetDatabase.Refresh();
    }
    private static string Hash(byte[] value)
    {
        if (value == null) return "";
        using (var sha = SHA256.Create())
            return Convert.ToBase64String(sha.ComputeHash(value));
    }
}
