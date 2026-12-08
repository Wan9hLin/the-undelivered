// Anim02 review helpers (Edit mode, through UnityMCP execute_code):
//   Anim02Review.Arm("Worth", folder, "8.6,9.2,...")   in memory only: the editor start point S10, the ending to preview,
//                                                      and the bridge's capture list / audio log; then press Play.
//                                                      Never save the scene afterwards (Anim02GameBuild.Reload()).
//   Anim02Review.Contact(folder, "Worth*.png", out)    one sheet from the Game view stills the bridge wrote
using System;
using System.Globalization;
using System.IO;
using ImPossible.PostOffice.H5;
using UnityEditor;
using UnityEngine;

public static class Anim02Review
{
    public static string Arm(string ending, string folder, string times)
    {
        if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "busy";
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (scene.path != Anim02GameBuild.SCENE) return "open " + Anim02GameBuild.SCENE + " first";
        if (scene.isDirty) return "the scene has unsaved changes";
        Type chapterType = null;
        foreach (var a in AppDomain.CurrentDomain.GetAssemblies()) { foreach (var t in a.GetTypes()) if (t.Name == "PostOfficeChapterOneController") chapterType = t; }
        if (chapterType == null) return "no PostOfficeChapterOneController type";
        var chapter = UnityEngine.Object.FindFirstObjectByType(chapterType, FindObjectsInactive.Include);
        var field = chapterType.GetField("editorPlayStart"); if (chapter == null || field == null) return "no chapter controller or editorPlayStart";
        field.SetValue(chapter, Enum.Parse(field.FieldType, "S10"));
        var s10 = UnityEngine.Object.FindFirstObjectByType<PostOfficeS10Controller>(FindObjectsInactive.Include);
        var cf = typeof(PostOfficeS10Controller).GetField("config", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
        var config = cf != null ? cf.GetValue(s10) : null; if (config == null) return "no S10 config";
        var ef = config.GetType().GetField("editorPreviewEnding");
        ef.SetValue(config, string.Equals(ending, "Later", StringComparison.OrdinalIgnoreCase) ? PostOfficeS10EndingVariant.Later : PostOfficeS10EndingVariant.WorthDeliver);
        var bridge = UnityEngine.Object.FindFirstObjectByType<Anim02Bridge>(FindObjectsInactive.Include); if (bridge == null) return "no Anim02Bridge";
        Directory.CreateDirectory(folder);
        var parts = times.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries); var at = new float[parts.Length];
        for (int i = 0; i < parts.Length; i++) at[i] = float.Parse(parts[i].Trim(), CultureInfo.InvariantCulture);
        bridge.captureFolder = folder; bridge.captureAt = at; bridge.logAudio = true;
        return "armed: start S10, ending " + ef.GetValue(config) + ", " + at.Length + " stills into " + folder + " (in memory only)";
    }

    public static string Contact(string folder, string pattern, string outPath, int cols = 4, int cellW = 400)
    {
        var files = Directory.GetFiles(folder, pattern); Array.Sort(files, StringComparer.Ordinal);
        if (files.Length == 0) return "no files " + pattern + " in " + folder;
        int cellH = cellW * 9 / 16, rows = (files.Length + cols - 1) / cols;
        var sheet = new Texture2D(cols * cellW, rows * cellH, TextureFormat.RGB24, false);
        var black = new Color[sheet.width * sheet.height]; for (int i = 0; i < black.Length; i++) black[i] = Color.black; sheet.SetPixels(black);
        var rt = RenderTexture.GetTemporary(cellW, cellH, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var cell = new Texture2D(cellW, cellH, TextureFormat.RGB24, false);
        for (int n = 0; n < files.Length; n++)
        {
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false); tex.LoadImage(File.ReadAllBytes(files[n]));
            Graphics.Blit(tex, rt); RenderTexture.active = rt; cell.ReadPixels(new Rect(0, 0, cellW, cellH), 0, 0); RenderTexture.active = null;
            sheet.SetPixels((n % cols) * cellW, (rows - 1 - n / cols) * cellH, cellW, cellH, cell.GetPixels());
            UnityEngine.Object.DestroyImmediate(tex);
        }
        sheet.Apply(); Directory.CreateDirectory(Path.GetDirectoryName(outPath)); File.WriteAllBytes(outPath, sheet.EncodeToPNG());
        RenderTexture.ReleaseTemporary(rt); UnityEngine.Object.DestroyImmediate(cell); UnityEngine.Object.DestroyImmediate(sheet);
        return "wrote " + outPath + " (" + files.Length + " stills, " + cols + " x " + rows + ")";
    }
}
