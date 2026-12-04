using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Tools -> Dark Fantasy: генерирует PNG-текстуры интерфейса в стиле Dark Fantasy
// (обсидиановая подложка, состаренная бронза, готические уголки) в Assets/UI/DarkFantasy,
// а также пересобирает UI-панель главного меню БЕЗ касания 3D-фона, света и камеры.
public static class GenerateDarkFantasyUI
{
    const string OutputFolder = "Assets/UI/DarkFantasy";

    // Палитра Dark Fantasy: уголь #0D0C0E, состаренное золото #C8A25C, светлое золото #E5C585.
    static readonly Color Gold = new Color(200f / 255f, 162f / 255f, 92f / 255f);
    static readonly Color GoldBright = new Color(229f / 255f, 197f / 255f, 133f / 255f);

    [MenuItem("Tools/Dark Fantasy/Generate UI Textures")]
    public static void GenerateAll()
    {
        EnsureFolder("Assets/UI");
        EnsureFolder(OutputFolder);

        SaveTexture("ButtonFrame", PaintButtonFrame(192, 96), 192, 96, new Vector4(24f, 24f, 24f, 24f));
        SaveTexture("ButtonHoverGlow", PaintHoverGlow(192, 96), 192, 96, new Vector4(40f, 20f, 40f, 20f));
        SaveTexture("DividerOrnament", PaintDivider(512, 48), 512, 48, new Vector4(220f, 8f, 220f, 8f));

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[DarkFantasy] UI-текстуры сгенерированы в " + OutputFolder);
    }

    // Доступ для MainMenuSceneBuilder.UI.cs.
    public static Sprite LoadSprite(string name)
    {
        return AssetDatabase.LoadAssetAtPath<Sprite>(OutputFolder + "/" + name + ".png");
    }

    // Пересобирает ТОЛЬКО UI-канвас в существующей сцене MainMenu.
    // 3D-объекты, освещение, пост-процессинг и камера остаются нетронутыми.
    [MenuItem("Tools/Dark Fantasy/Rebuild Main Menu UI")]
    public static void RebuildMenuUI()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("[DarkFantasy] Остановите Play Mode перед пересборкой UI.");
            return;
        }

        const string scenePath = "Assets/Scenes/MainMenu.unity";
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != scenePath)
        {
            scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        }

        // Удаляем только старый канвас; EventSystem переиспользуется, 3D-фон не трогаем.
        GameObject oldCanvas = GameObject.Find("MainMenuCanvas");
        if (oldCanvas != null) Object.DestroyImmediate(oldCanvas);

        MainMenuSceneBuilder.BuildUI();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[DarkFantasy] UI главного меню пересобран в стиле Dark Fantasy (3D-фон не изменён).");
    }

    // ---------------------------------------------------------------- ButtonFrame

    // Тёмная полупрозрачная обсидиановая подложка с тонкой состаренной бронзово-золотой
    // рамкой, готическими заострёнными уголками и потёртостью по краям.
    static Color32[] PaintButtonFrame(int w, int h)
    {
        var px = new Color32[w * h];
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                // Расстояние до ближайшей кромки и диагональные координаты уголка.
                float ed = Mathf.Min(x + 0.5f, y + 0.5f, w - x - 0.5f, h - y - 0.5f);
                float cx = x < w * 0.5f ? x + 0.5f : w - x - 0.5f;
                float cy = y < h * 0.5f ? y + 0.5f : h - y - 0.5f;

                float grain = SmoothNoise(x / 7f, y / 7f, 1f);
                float dust = Hash(x, y, 5f);

                // Обсидиановая угольная подложка с лёгким зерном.
                float shade = 0.82f + grain * 0.34f;
                var col = new Color(
                    13f / 255f * shade, 12f / 255f * shade, 15f / 255f * shade, 1f);
                float alpha = 0.78f + grain * 0.12f;

                // Мягкая тень сразу под рамкой — глубина.
                if (ed > 5f && ed < 10f) col *= 0.78f;

                // Тонкая состаренная бронзово-золотая рамка.
                float ring = Band(ed, 1.6f, 3.9f);
                if (ring > 0f)
                {
                    float wear = 0.55f + 0.45f * SmoothNoise(x / 4f, y / 4f, 2f); // потёртость
                    float bevel = y < h * 0.5f ? 0.28f : -0.12f;                  // верхняя грань светлее
                    var gold = Color.Lerp(new Color(0.66f, 0.53f, 0.30f), GoldBright,
                        Mathf.Clamp01(bevel + dust * 0.15f));
                    gold = Color.Lerp(gold, new Color(184f / 255f, 147f / 255f, 77f / 255f), grain * 0.3f);
                    col = Color.Lerp(col, gold, ring);
                    alpha = Mathf.Lerp(alpha, 1f, ring) * Mathf.Lerp(1f, wear, ring);
                }

                // Внутренняя волосяная линия «двойной рамки».
                float hair = Band(ed, 8.6f, 9.5f);
                if (hair > 0f)
                {
                    float wear = 0.35f + 0.65f * SmoothNoise(x / 3f, y / 3f, 3f);
                    col = Color.Lerp(col, Color.Lerp(Gold * 0.8f, GoldBright, 0.25f), hair * 0.7f);
                    alpha = Mathf.Max(alpha, 0.38f * hair * wear);
                }

                // Готические заострённые уголки: клин-шип по диагонали от угла внутрь.
                if (cx <= 26f && cy <= 26f)
                {
                    float tip = Mathf.Clamp01((26f - cx) / 5f);   // сужение к острию
                    float root = Mathf.Clamp01((cx - 1.5f) / 3f); // рост от рамки
                    bool wedge = cy <= cx + 0.5f && cy >= cx * 0.32f;
                    if (wedge)
                    {
                        float fade = tip * root;
                        col = Color.Lerp(col, Color.Lerp(Gold, GoldBright, 0.5f), fade);
                        alpha = Mathf.Max(alpha, fade);
                        // Светлая жила вдоль оси клина.
                        if (Mathf.Abs(cy - cx * 0.66f) < 0.8f)
                        {
                            col = Color.Lerp(col, GoldBright, fade);
                            alpha = Mathf.Max(alpha, fade);
                        }
                    }
                }

                px[y * w + x] = new Color32(
                    (byte)(Mathf.Clamp01(col.r) * 255f),
                    (byte)(Mathf.Clamp01(col.g) * 255f),
                    (byte)(Mathf.Clamp01(col.b) * 255f),
                    (byte)(Mathf.Clamp01(alpha) * 255f));
            }
        }
        return px;
    }

    // ---------------------------------------------------------------- ButtonHoverGlow

    // Мягкое тёплое янтарно-золотое свечение изнутри при наведении, с лёгким
    // пепельно-багровым ядром у нижней кромки.
    static Color32[] PaintHoverGlow(int w, int h)
    {
        var px = new Color32[w * h];
        var ember = new Color(138f / 255f, 90f / 255f, 36f / 255f);
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float nx = (x + 0.5f) / w * 2f - 1f;
                float ny = (y + 0.5f) / h * 2f - 1f;
                float d = Mathf.Sqrt(nx * nx * 1.15f + ny * ny * 0.85f);
                float fall = Mathf.Pow(Mathf.Clamp01(1.15f - d), 2.1f);
                float a = fall * (0.88f + 0.12f * Hash(x, y, 9f));

                var col = Color.Lerp(ember, GoldBright, Mathf.Clamp01(fall * 1.15f));
                // Приглушённый багровый подтон снизу.
                if (ny > 0.45f) col = Color.Lerp(col, new Color(0.55f, 0.22f, 0.20f), (ny - 0.45f) * 0.25f);

                px[y * w + x] = new Color32(
                    (byte)(Mathf.Clamp01(col.r) * 255f),
                    (byte)(Mathf.Clamp01(col.g) * 255f),
                    (byte)(Mathf.Clamp01(col.b) * 255f),
                    (byte)(Mathf.Clamp01(a) * 255f));
            }
        }
        return px;
    }

    // ---------------------------------------------------------------- DividerOrnament

    // Тонкая горизонтальная линия с ромбом-орнаментом по центру и малыми ромбами по бокам.
    static Color32[] PaintDivider(int w, int h)
    {
        var px = new Color32[w * h];
        float midY = (h - 1) * 0.5f;
        float midX = (w - 1) * 0.5f;
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                var col = Gold;
                float alpha = 0f;

                // Линия по центру с потёртым тоном и затуханием на концах.
                if (Mathf.Abs(y - midY) <= 1.2f)
                {
                    float endFade = Mathf.Clamp01(x / 40f) * Mathf.Clamp01((w - 1 - x) / 40f);
                    float tone = SmoothNoise(x / 12f, 0f, 4f);
                    col = Color.Lerp(Gold, GoldBright, tone * 0.4f);
                    alpha = 0.85f * endFade * (0.75f + 0.25f * tone);
                }

                float dx = Mathf.Abs(x - midX);
                float dy = Mathf.Abs(y - midY);

                // Малые ромбы и точки по бокам от центра.
                float flank = (dx - 60f + dy) / 4.5f;
                if (flank <= 1f && dx > 40f)
                {
                    col = Color.Lerp(Gold, GoldBright, 0.3f);
                    alpha = Mathf.Max(alpha, 0.65f * (1f - flank));
                }
                float dot = Vector2.Distance(new Vector2(dx - 92f, dy), Vector2.zero);
                if (dot <= 1.8f)
                {
                    col = Gold;
                    alpha = Mathf.Max(alpha, 0.55f);
                }

                // Центральный ромб с тёмной ограновкой.
                float dia = (dx + dy) / 11f;
                if (dia <= 1f)
                {
                    col = Color.Lerp(GoldBright, new Color(1f, 0.93f, 0.78f), 1f - dia);
                    alpha = 0.95f;
                }
                else if (dia <= 1.28f)
                {
                    col = Gold * 0.55f;
                    alpha = 0.5f * (1f - (dia - 1f) / 0.28f);
                }

                px[y * w + x] = new Color32(
                    (byte)(Mathf.Clamp01(col.r) * 255f),
                    (byte)(Mathf.Clamp01(col.g) * 255f),
                    (byte)(Mathf.Clamp01(col.b) * 255f),
                    (byte)(Mathf.Clamp01(alpha) * 255f));
            }
        }
        return px;
    }

    // ---------------------------------------------------------------- Утилиты

    static void SaveTexture(string name, Color32[] pixels, int w, int h, Vector4 border)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.SetPixels32(pixels);
        tex.Apply();
        string path = OutputFolder + "/" + name + ".png";
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(path);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spriteBorder = border;               // 9-Slice
        importer.spritePixelsPerUnit = 100f;
        importer.mipmapEnabled = false;
        importer.filterMode = FilterMode.Trilinear;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.alphaIsTransparency = true;
        importer.SaveAndReimport();
    }

    static float Band(float v, float min, float max)
    {
        return Mathf.Clamp01(Mathf.Min(v - min, max - v));
    }

    static float Hash(float x, float y, float seed)
    {
        float v = Mathf.Sin(x * 127.1f + y * 311.7f + seed * 74.7f) * 43758.5453f;
        return v - Mathf.Floor(v);
    }

    static float SmoothNoise(float x, float y, float seed)
    {
        int ix = Mathf.FloorToInt(x);
        int iy = Mathf.FloorToInt(y);
        float fx = x - ix;
        float fy = y - iy;
        fx = fx * fx * (3f - 2f * fx);
        fy = fy * fy * (3f - 2f * fy);
        float a = Hash(ix, iy, seed);
        float b = Hash(ix + 1, iy, seed);
        float c = Hash(ix, iy + 1, seed);
        float d = Hash(ix + 1, iy + 1, seed);
        return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        int idx = path.LastIndexOf('/');
        string parent = path.Substring(0, idx);
        string folder = path.Substring(idx + 1);
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, folder);
    }
}
