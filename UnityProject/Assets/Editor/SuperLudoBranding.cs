using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

public sealed class SuperLudoBranding : IPreprocessBuildWithReport
{
    const string IconPath = "Assets/Generated/SuperLudoAppIcon.png";
    public int callbackOrder => -1000;

    [MenuItem("SUPER LUDO PRO/Apply Android App Icon")]
    static void ApplyIconMenu()
    {
        ApplyIcon();
        Debug.Log("SUPER LUDO PRO Android app icon applied.");
    }

    public void OnPreprocessBuild(BuildReport report)
    {
        if (report.summary.platform == BuildTarget.Android)
            ApplyIcon();
    }

    static void ApplyIcon()
    {
        string folder = Path.GetDirectoryName(IconPath);
        if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);
        File.WriteAllBytes(IconPath, CreateIcon(512).EncodeToPNG());
        AssetDatabase.ImportAsset(IconPath, ImportAssetOptions.ForceUpdate);
        TextureImporter importer = AssetImporter.GetAtPath(IconPath) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Default;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = false;
            importer.maxTextureSize = 512;
            importer.SaveAndReimport();
        }

        Texture2D icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
        if (icon == null) throw new BuildFailedException("Could not load generated SUPER LUDO PRO app icon.");
        int[] sizes = PlayerSettings.GetIconSizes(BuildTargetGroup.Android);
        Texture2D[] icons = new Texture2D[sizes.Length];
        for (int i = 0; i < icons.Length; i++) icons[i] = icon;
#pragma warning disable 618
        PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Android, icons);
#pragma warning restore 618
    }

    static Texture2D CreateIcon(int size)
    {
        Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color top = new Color(.035f, .10f, .34f);
        Color bottom = new Color(.015f, .025f, .12f);
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float v = y / (float)(size - 1);
            t.SetPixel(x, y, Color.Lerp(bottom, top, v));
        }

        Color gold = new Color(1f, .72f, .12f);
        Color red = new Color(.94f, .10f, .15f);
        Color green = new Color(.08f, .78f, .30f);
        Color blue = new Color(.08f, .42f, 1f);
        Color yellow = new Color(1f, .78f, .06f);
        FillRoundedRect(t, 16, 16, 480, 480, 62, gold);
        FillRoundedRect(t, 25, 25, 462, 462, 54, new Color(.025f, .07f, .23f));

        FillCircle(t, 112, 145, 57, red);
        FillCircle(t, 400, 145, 57, green);
        FillCircle(t, 112, 370, 57, blue);
        FillCircle(t, 400, 370, 57, yellow);

        FillTriangle(t, 180, 385, 255, 500, 330, 385, gold);
        FillTriangle(t, 205, 405, 255, 478, 305, 405, new Color(1f, .88f, .30f));
        FillCircle(t, 255, 474, 13, new Color(.10f, .70f, .42f));

        FillRoundedRect(t, 165, 165, 347, 347, 42, gold);
        FillRoundedRect(t, 176, 176, 336, 336, 34, new Color(.97f, .97f, .94f));
        FillCircle(t, 225, 225, 13, new Color(.04f, .06f, .12f));
        FillCircle(t, 297, 225, 13, new Color(.04f, .06f, .12f));
        FillCircle(t, 261, 261, 13, new Color(.04f, .06f, .12f));
        FillCircle(t, 225, 297, 13, new Color(.04f, .06f, .12f));
        FillCircle(t, 297, 297, 13, new Color(.04f, .06f, .12f));
        t.Apply(false, false);
        return t;
    }

    static void FillCircle(Texture2D t, int cx, int cy, int radius, Color color)
    {
        int r2 = radius * radius;
        for (int y = cy - radius; y <= cy + radius; y++)
        for (int x = cx - radius; x <= cx + radius; x++)
            if (x >= 0 && y >= 0 && x < t.width && y < t.height &&
                (x - cx) * (x - cx) + (y - cy) * (y - cy) <= r2)
                t.SetPixel(x, y, color);
    }

    static void FillRoundedRect(Texture2D t, int x0, int y0, int x1, int y1, int radius, Color color)
    {
        for (int y = y0; y <= y1; y++)
        for (int x = x0; x <= x1; x++)
        {
            int cx = Mathf.Clamp(x, x0 + radius, x1 - radius);
            int cy = Mathf.Clamp(y, y0 + radius, y1 - radius);
            int dx = x - cx, dy = y - cy;
            if (dx * dx + dy * dy <= radius * radius)
                t.SetPixel(x, y, color);
        }
    }

    static void FillTriangle(Texture2D t, int ax, int ay, int bx, int by, int cx, int cy, Color color)
    {
        int minX = Mathf.Min(ax, Mathf.Min(bx, cx)), maxX = Mathf.Max(ax, Mathf.Max(bx, cx));
        int minY = Mathf.Min(ay, Mathf.Min(by, cy)), maxY = Mathf.Max(ay, Mathf.Max(by, cy));
        float d = (by - cy) * (float)(ax - cx) + (cx - bx) * (float)(ay - cy);
        for (int y = minY; y <= maxY; y++)
        for (int x = minX; x <= maxX; x++)
        {
            float a = ((by - cy) * (float)(x - cx) + (cx - bx) * (float)(y - cy)) / d;
            float b = ((cy - ay) * (float)(x - cx) + (ax - cx) * (float)(y - cy)) / d;
            float c = 1f - a - b;
            if (a >= 0 && b >= 0 && c >= 0) t.SetPixel(x, y, color);
        }
    }
}
