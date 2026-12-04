using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace FourSeals.EditorTools
{
    /// <summary>Меню "Four Seals > Build Prototype Scene": генерирует спрайты, меши, материалы, конфиг и собирает всю сцену.</summary>
    public static class FourSealsBuilder
    {
        const string Root = "Assets/FourSeals";
        const string Gen = Root + "/Generated";
        const string Cfg = Root + "/Config";
        const string ScenePath = Root + "/Scenes/FourSeals_Prototype.unity";

        // радиусы колец: внешнее, второе, третье, внутреннее
        public static readonly float[] RIn = { 2.15f, 1.55f, 0.95f, 0.35f };
        public static readonly float[] ROut = { 2.75f, 2.10f, 1.50f, 0.90f };
        public static readonly string[] RingNames = { "Ring1_Outer", "Ring2_Second", "Ring3_Third", "Ring4_Inner" };
        public const float RingThickness = 0.2f;

        // Результаты GenerateAssets() — переиспользуются сценой-прототипом и интеграцией в Level_1.
        public static Sprite[] RuneSprites;
        public static Sprite MarkerSprite;
        public static Sprite PixelSprite;
        public static RuneLibrary Library;
        public static PuzzleConfig Config;
        public static Material StoneRing;
        public static Material StoneWall;
        public static Material StoneClue;
        public static Material DoorMat;
        public static Material DoorwayMat;
        public static Mesh[] RingMeshes;
        public static Mesh HubMesh;

        [MenuItem("Four Seals/Build Prototype Scene")]
        public static void Build()
        {
            if (!EditorUtility.DisplayDialog("Four Seals",
                "Создать (пересоздать) сцену прототипа?\nФайл FourSeals_Prototype.unity будет перезаписан.", "Создать", "Отмена")) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            GenerateAssets();

            Sprite[] runeSprites = RuneSprites;
            Sprite markerSprite = MarkerSprite;
            Sprite pixelSprite = PixelSprite;
            RuneLibrary lib = Library;
            PuzzleConfig config = Config;
            Material stoneRing = StoneRing;
            Material stoneWall = StoneWall;
            Material stoneClue = StoneClue;
            Material doorMat = DoorMat;
            Material blackMat = DoorwayMat;
            Mesh[] ringMeshes = RingMeshes;
            Mesh hubMesh = HubMesh;

            // ---------- сцена ----------
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.12f, 0.12f, 0.16f);

            Camera cam = Camera.main;
            cam.transform.position = new Vector3(0f, 0f, -8f);
            cam.transform.rotation = Quaternion.identity;
            cam.fieldOfView = 50f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.02f, 0.02f, 0.03f);

            Light dl = UnityEngine.Object.FindObjectOfType<Light>();
            if (dl != null) { dl.transform.rotation = Quaternion.Euler(25f, 20f, 0f); dl.intensity = 0.6f; dl.color = new Color(1f, 0.9f, 0.75f); }

            GameObject torch = new GameObject("TorchLight");
            Light pl = torch.AddComponent<Light>();
            pl.type = LightType.Point; pl.range = 14f; pl.intensity = 3f; pl.color = new Color(1f, 0.7f, 0.4f);
            torch.transform.position = new Vector3(0f, 0.5f, -3.5f);

            // стена
            GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = "Wall";
            wall.transform.position = new Vector3(0f, 0f, 0.5f);
            wall.transform.localScale = new Vector3(18f, 10f, 0.5f);
            wall.GetComponent<Renderer>().sharedMaterial = stoneWall;
            UnityEngine.Object.DestroyImmediate(wall.GetComponent<Collider>());

            // механизм
            GameObject mech = new GameObject("FourSealsMechanism");
            RuneRing[] rings = new RuneRing[4];
            for (int i = 0; i < 4; i++)
                rings[i] = BuildRing(mech.transform, RingNames[i], i, ringMeshes[i], stoneRing, runeSprites, config.rings[i]);

            GameObject hub = new GameObject("Hub");
            hub.transform.SetParent(mech.transform, false);
            hub.AddComponent<MeshFilter>().sharedMesh = hubMesh;
            hub.AddComponent<MeshRenderer>().sharedMaterial = stoneRing;

            // неподвижный маркер сверху (НЕ дочерний ни у одного кольца)
            GameObject marker = new GameObject("SelectionMarker");
            marker.transform.SetParent(mech.transform, false);
            marker.transform.localPosition = new Vector3(0f, ROut[0] + 0.38f, -0.2f);
            marker.transform.localScale = Vector3.one * 0.45f;
            var msr = marker.AddComponent<SpriteRenderer>(); msr.sprite = markerSprite; msr.sortingOrder = 6;

            GameObject strip = new GameObject("SelectionStrip");
            strip.transform.SetParent(mech.transform, false);
            float stripH = ROut[0] - RIn[3];
            strip.transform.localPosition = new Vector3(0f, (ROut[0] + RIn[3]) * 0.5f, -0.2f);
            strip.transform.localScale = new Vector3(0.55f, stripH, 1f);
            var ssr = strip.AddComponent<SpriteRenderer>(); ssr.sprite = pixelSprite; ssr.color = new Color(1f, 0.85f, 0.5f, 0.10f); ssr.sortingOrder = 5;

            // логика
            GameObject sys = new GameObject("PuzzleSystem");
            RingDragController drag = sys.AddComponent<RingDragController>();
            drag.cam = cam; drag.mechanismRoot = mech.transform; drag.rings = rings;
            AudioSource audio = sys.AddComponent<AudioSource>();
            audio.playOnAwake = false; audio.spatialBlend = 0f;
            PuzzleManager pm = sys.AddComponent<PuzzleManager>();
            pm.config = config; pm.library = lib; pm.rings = rings; pm.drag = drag;
            pm.mechanismRoot = mech.transform; pm.audioSource = audio;

            // дверь
            GameObject doorway = GameObject.CreatePrimitive(PrimitiveType.Cube);
            doorway.name = "Doorway";
            doorway.transform.position = new Vector3(5.3f, -0.7f, 0.2f);
            doorway.transform.localScale = new Vector3(1.6f, 4.4f, 0.1f);
            doorway.GetComponent<Renderer>().sharedMaterial = blackMat;
            UnityEngine.Object.DestroyImmediate(doorway.GetComponent<Collider>());

            GameObject door = GameObject.CreatePrimitive(PrimitiveType.Cube);
            door.name = "Door";
            door.transform.position = new Vector3(5.3f, -0.7f, 0f);
            door.transform.localScale = new Vector3(1.8f, 4.6f, 0.3f);
            door.GetComponent<Renderer>().sharedMaterial = doorMat;
            UnityEngine.Object.DestroyImmediate(door.GetComponent<Collider>());
            DoorController dc = door.AddComponent<DoorController>();
            dc.puzzle = pm; dc.doorTransform = door.transform;

            // подсказки (объекты можно свободно переносить)
            MakeClue("Clue1_SymbolTable", new Vector3(-5.4f, 1.7f, 0f), new Vector3(1.3f, 1.6f, 0.25f), stoneClue, cam, lib,
                "Таблица символов",
                "Древняя каменная табличка. На ней высечены восемь знаков и их названия.",
                new[] { RuneId.Sun, RuneId.Moon, RuneId.Star, RuneId.Mountain, RuneId.River, RuneId.Eye, RuneId.Tree, RuneId.Gate });
            MakeClue("Clue2_SunMoon", new Vector3(-5.4f, -0.1f, 0f), new Vector3(1.6f, 0.8f, 0.2f), stoneClue, cam, lib,
                "Надпись на стене",
                "Дневной свет открывает путь, а лунная тень замыкает его.",
                new[] { RuneId.Sun, RuneId.Moon });
            MakeClue("Clue3_MountainStar", new Vector3(-5.4f, -1.5f, 0f), new Vector3(1.6f, 0.8f, 0.2f), stoneClue, cam, lib,
                "Древняя надпись",
                "После дневного света следует каменная вершина. За вершиной — небесная искра.",
                new[] { RuneId.Mountain, RuneId.Star });

            BuildUI(pm, lib);

            // EventSystem
            GameObject es = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
            var module = es.AddComponent<InputSystemUIInputModule>();
            module.AssignDefaultActions();
#else
            es.AddComponent<StandaloneInputModule>();
#endif

            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.Refresh();
            Debug.Log("[Four Seals] Готово. Сцена: " + ScenePath + ". Нажмите Play.");
        }

        /// <summary>
        /// Генерирует все ассеты мини-игры (руны, маркер, материалы, меши, конфиг, библиотеку).
        /// Сцену не трогает — можно вызывать из интегратора Level_1.
        /// </summary>
        public static void GenerateAssets()
        {
            MakeFolders();

            RuneSprites = new Sprite[RuneNames.Count];
            for (int i = 0; i < RuneNames.Count; i++)
            {
                RuneId id = (RuneId)i;
                Texture2D tex = DrawGlyph(GetGlyph(id), 128, new Color(0.88f, 0.82f, 0.66f));
                RuneSprites[i] = SaveSprite(Gen + "/Runes/Rune_" + id + ".png", tex, 128f);
            }
            MarkerSprite = SaveSprite(Gen + "/Runes/Marker.png",
                DrawGlyph((x, y) => InPoly(x, y, new[] { new Vector2(-0.8f, 0.8f), new Vector2(0.8f, 0.8f), new Vector2(0f, -0.8f) }), 128, new Color(1f, 0.78f, 0.25f)), 128f);
            PixelSprite = SaveSprite(Gen + "/Runes/Pixel.png", DrawGlyph((x, y) => true, 8, Color.white), 8f);

            bool created;
            Library = LoadOrCreate<RuneLibrary>(Cfg + "/RuneLibrary.asset", out created);
            Library.sprites = RuneSprites;
            EditorUtility.SetDirty(Library);

            Config = LoadOrCreate<PuzzleConfig>(Cfg + "/PuzzleConfig.asset", out created);
            if (created)
            {
                Config.solution = new[] { RuneId.Sun, RuneId.Mountain, RuneId.Star, RuneId.Moon };
                Config.rings = new[]
                {
                    Layout(RuneId.Eye, RuneId.Sun, RuneId.River, RuneId.Tree, RuneId.Moon, RuneId.Gate, RuneId.Star, RuneId.Mountain),
                    Layout(RuneId.Tree, RuneId.River, RuneId.Gate, RuneId.Eye, RuneId.Mountain, RuneId.Moon, RuneId.Sun, RuneId.Star),
                    Layout(RuneId.Moon, RuneId.Gate, RuneId.Mountain, RuneId.Sun, RuneId.River, RuneId.Tree, RuneId.Eye, RuneId.Star),
                    Layout(RuneId.Star, RuneId.Tree, RuneId.Eye, RuneId.River, RuneId.Sun, RuneId.Gate, RuneId.Mountain, RuneId.Moon)
                };
                EditorUtility.SetDirty(Config);
            }

            StoneRing = MakeMat("StoneRing", new Color(0.30f, 0.29f, 0.32f), 0.15f);
            StoneWall = MakeMat("StoneWall", new Color(0.13f, 0.12f, 0.13f), 0.05f);
            StoneClue = MakeMat("StoneClue", new Color(0.33f, 0.31f, 0.28f), 0.1f);
            DoorMat = MakeMat("DoorStone", new Color(0.22f, 0.20f, 0.18f), 0.1f);
            DoorwayMat = MakeMat("Doorway", new Color(0.02f, 0.02f, 0.02f), 0f);

            RingMeshes = new Mesh[4];
            for (int i = 0; i < 4; i++)
                RingMeshes[i] = SaveMesh(RingMeshBuilder.Create(RIn[i], ROut[i], RingThickness), Gen + "/Meshes/" + RingNames[i] + ".asset");
            HubMesh = SaveMesh(RingMeshBuilder.Create(0.01f, 0.30f, RingThickness), Gen + "/Meshes/Hub.asset");

            AssetDatabase.SaveAssets();
        }

        // ================= кольцо =================
        public static RuneRing BuildRing(Transform parent, string name, int index, Mesh mesh, Material mat, Sprite[] sprites, RingLayout layout)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RuneRing ring = go.AddComponent<RuneRing>();
            ring.innerRadius = RIn[index];
            ring.outerRadius = ROut[index];

            GameObject body = new GameObject("Body");
            body.transform.SetParent(go.transform, false);
            body.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer mr = body.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            ring.bodyRenderer = mr;

            float mid = (RIn[index] + ROut[index]) * 0.5f;
            float runeSize = (ROut[index] - RIn[index]) * 0.75f;
            ring.runeRenderers = new SpriteRenderer[RuneRing.SlotCount];
            for (int i = 0; i < RuneRing.SlotCount; i++)
            {
                float a = (90f + 45f * i) * Mathf.Deg2Rad;
                GameObject r = new GameObject("Rune_" + i);
                r.transform.SetParent(go.transform, false);
                r.transform.localPosition = new Vector3(Mathf.Cos(a) * mid, Mathf.Sin(a) * mid, -RingThickness * 0.5f - 0.005f);
                r.transform.localRotation = Quaternion.Euler(0f, 0f, 45f * i);   // верх руны смотрит наружу
                r.transform.localScale = Vector3.one * runeSize;
                SpriteRenderer sr = r.AddComponent<SpriteRenderer>();
                sr.sortingOrder = 2;
                sr.color = ring.runeNormal;
                ring.runeRenderers[i] = sr;
            }
            // для предпросмотра в редакторе (в Play всё повторно выставит PuzzleManager)
            RuneLibrary tmp = ScriptableObject.CreateInstance<RuneLibrary>();
            tmp.sprites = sprites;
            ring.ApplyRuneSprites(layout, tmp);
            UnityEngine.Object.DestroyImmediate(tmp);
            go.transform.localRotation = Quaternion.Euler(0f, 0f, layout.startStep * 45f);
            return ring;
        }

        public static void MakeClue(string name, Vector3 pos, Vector3 scale, Material mat, Camera cam, RuneLibrary lib,
                             string title, string body, RuneId[] icons)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.position = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            ClueInteractable c = go.AddComponent<ClueInteractable>();
            c.title = title; c.body = body; c.illustrations = icons; c.library = lib; c.cam = cam;
        }

        // ================= UI =================
        static Font UIFont { get { return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } }

        public static void BuildUI(PuzzleManager pm, RuneLibrary lib)
        {
            GameObject canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;
            CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            Text hint = NewText("Hint", canvasGo.transform, "Зажмите ЛКМ на кольце и вращайте его вокруг центра. Осмотрите камни слева — кликните по ним.",
                26, TextAnchor.UpperCenter, new Color(0.85f, 0.8f, 0.68f, 0.9f));
            Place(hint.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -20), new Vector2(1500, 50));

            Text escHint = NewText("EscHint", canvasGo.transform, "ESC — закрыть",
                22, TextAnchor.LowerLeft, new Color(0.8f, 0.78f, 0.7f, 0.8f));
            Place(escHint.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(24, 20), new Vector2(320, 36));

            Button check = NewButton("CheckButton", canvasGo.transform, "ПРОВЕРИТЬ",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 40), new Vector2(320, 80));

            PuzzleUI pui = canvasGo.AddComponent<PuzzleUI>();
            pui.puzzle = pm; pui.checkButton = check; pui.hintText = hint;

            // панель подсказки
            GameObject clueRoot = new GameObject("ClueUI", typeof(RectTransform));
            clueRoot.transform.SetParent(canvasGo.transform, false);
            Stretch(clueRoot.GetComponent<RectTransform>());
            ClueUI cui = clueRoot.AddComponent<ClueUI>();

            RectTransform panel = NewRect("Panel", clueRoot.transform);
            Stretch(panel);
            Image dim = panel.gameObject.AddComponent<Image>();
            dim.color = new Color(0f, 0f, 0f, 0.75f);

            RectTransform window = NewRect("Window", panel);
            Place(window, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1000, 720));
            window.gameObject.AddComponent<Image>().color = new Color(0.12f, 0.11f, 0.10f, 0.98f);

            Text title = NewText("Title", window, "", 40, TextAnchor.UpperCenter, new Color(1f, 0.85f, 0.5f));
            title.fontStyle = FontStyle.Bold;
            Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -30), new Vector2(900, 60));

            Text body = NewText("Body", window, "", 32, TextAnchor.UpperCenter, new Color(0.92f, 0.88f, 0.78f));
            Place(body.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -105), new Vector2(860, 160));

            RectTransform icons = NewRect("Icons", window);
            Place(icons, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -280), new Vector2(860, 320));
            GridLayoutGroup grid = icons.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(200, 150);
            grid.spacing = new Vector2(20, 10);
            grid.childAlignment = TextAnchor.UpperCenter;
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 4;

            Button close = NewButton("CloseButton", window, "ЗАКРЫТЬ",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 30), new Vector2(260, 64));

            cui.panel = panel.gameObject;
            cui.titleText = title; cui.bodyText = body; cui.iconsContainer = icons; cui.closeButton = close;
        }

        static RectTransform NewRect(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go.GetComponent<RectTransform>();
        }

        static void Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = anchor; rt.anchorMax = anchor; rt.pivot = pivot;
            rt.anchoredPosition = pos; rt.sizeDelta = size;
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        }

        static Text NewText(string name, Transform parent, string content, int size, TextAnchor align, Color color)
        {
            RectTransform rt = NewRect(name, parent);
            Text t = rt.gameObject.AddComponent<Text>();
            t.font = UIFont; t.text = content; t.fontSize = size; t.alignment = align; t.color = color;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        static Button NewButton(string name, Transform parent, string label, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            RectTransform rt = NewRect(name, parent);
            Place(rt, anchor, pivot, pos, size);
            Image img = rt.gameObject.AddComponent<Image>();
            img.color = new Color(0.40f, 0.32f, 0.20f, 1f);
            Button b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            ColorBlock cb = b.colors;
            cb.normalColor = new Color(0.75f, 0.70f, 0.60f);
            cb.highlightedColor = Color.white;
            cb.pressedColor = new Color(0.55f, 0.50f, 0.40f);
            cb.disabledColor = new Color(0.4f, 0.4f, 0.4f, 0.6f);
            b.colors = cb;
            Text t = NewText("Label", rt, label, 34, TextAnchor.MiddleCenter, new Color(0.98f, 0.92f, 0.75f));
            Stretch(t.rectTransform);
            return b;
        }

        // ================= материалы / меши / папки =================
        static Shader LitShader()
        {
            Shader s = null;
            if (GraphicsSettings.currentRenderPipeline != null) s = Shader.Find("Universal Render Pipeline/Lit");
            if (s == null) s = Shader.Find("Standard");
            if (s == null) s = Shader.Find("Sprites/Default");
            return s;
        }

        static Material MakeMat(string name, Color color, float smoothness)
        {
            string path = Gen + "/Materials/" + name + ".mat";
            AssetDatabase.DeleteAsset(path);
            Material m = new Material(LitShader());
            m.color = color;
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smoothness);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        static Mesh SaveMesh(Mesh mesh, string path)
        {
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        static T LoadOrCreate<T>(string path, out bool created) where T : ScriptableObject
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            created = asset == null;
            if (created)
            {
                asset = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(asset, path);
            }
            return asset;
        }

        static RingLayout Layout(params RuneId[] r) { return new RingLayout { runes = r, startStep = 0 }; }

        static void MakeFolders()
        {
            string[] dirs = { "Generated/Runes", "Generated/Materials", "Generated/Meshes", "Config", "Scenes" };
            foreach (var d in dirs) Directory.CreateDirectory(Path.Combine(Application.dataPath, "FourSeals/" + d));
            AssetDatabase.Refresh();
        }

        // ================= рисование рун (процедурные заглушки) =================
        static Sprite SaveSprite(string assetPath, Texture2D tex, float ppu)
        {
            string full = Path.Combine(Directory.GetParent(Application.dataPath).FullName, assetPath);
            File.WriteAllBytes(full, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            TextureImporter imp = (TextureImporter)AssetImporter.GetAtPath(assetPath);
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spritePixelsPerUnit = ppu;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true;
            imp.filterMode = FilterMode.Bilinear;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        static Texture2D DrawGlyph(Func<float, float, bool> inside, int size, Color color)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color[] px = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    int hit = 0;
                    for (int sy = 0; sy < 2; sy++)
                        for (int sx = 0; sx < 2; sx++)
                        {
                            float u = ((x + (sx + 0.5f) / 2f) / size) * 2f - 1f;
                            float v = ((y + (sy + 0.5f) / 2f) / size) * 2f - 1f;
                            if (inside(u, v)) hit++;
                        }
                    px[y * size + x] = new Color(color.r, color.g, color.b, hit / 4f);
                }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        static float Dist(float x, float y, float cx, float cy) { return Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)); }

        static bool InPoly(float x, float y, Vector2[] p)
        {
            bool c = false;
            for (int i = 0, j = p.Length - 1; i < p.Length; j = i++)
                if (((p[i].y > y) != (p[j].y > y)) &&
                    (x < (p[j].x - p[i].x) * (y - p[i].y) / (p[j].y - p[i].y) + p[i].x)) c = !c;
            return c;
        }

        static Vector2[] StarPoly()
        {
            Vector2[] p = new Vector2[10];
            for (int k = 0; k < 10; k++)
            {
                float a = (90f + k * 36f) * Mathf.Deg2Rad;
                float r = (k % 2 == 0) ? 0.9f : 0.36f;
                p[k] = new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r);
            }
            return p;
        }

        static Func<float, float, bool> GetGlyph(RuneId id)
        {
            switch (id)
            {
                case RuneId.Sun:
                    return (x, y) =>
                    {
                        float r = Mathf.Sqrt(x * x + y * y);
                        if (r < 0.38f) return true;
                        if (r < 0.5f || r > 0.92f) return false;
                        float step = Mathf.PI / 4f;
                        float m = Mathf.Repeat(Mathf.Atan2(y, x), step);
                        return Mathf.Min(m, step - m) * r < 0.07f;
                    };
                case RuneId.Moon:
                    return (x, y) => Dist(x, y, 0f, 0f) < 0.8f && Dist(x, y, 0.38f, 0.1f) >= 0.65f;
                case RuneId.Star:
                    {
                        Vector2[] star = StarPoly();
                        return (x, y) => InPoly(x, y, star);
                    }
                case RuneId.Mountain:
                    {
                        Vector2[] big = { new Vector2(-0.85f, -0.6f), new Vector2(-0.1f, 0.8f), new Vector2(0.6f, -0.6f) };
                        Vector2[] small = { new Vector2(0.1f, -0.6f), new Vector2(0.55f, 0.15f), new Vector2(0.95f, -0.6f) };
                        return (x, y) => InPoly(x, y, big) || InPoly(x, y, small);
                    }
                case RuneId.River:
                    return (x, y) =>
                    {
                        if (Mathf.Abs(x) > 0.88f) return false;
                        float[] offs = { 0.5f, 0f, -0.5f };
                        foreach (float o in offs)
                            if (Mathf.Abs(y - o - 0.14f * Mathf.Sin(x * 5f)) < 0.09f) return true;
                        return false;
                    };
                case RuneId.Eye:
                    return (x, y) =>
                    {
                        if (Mathf.Abs(x) > 0.9f) return false;
                        if (Dist(x, y, 0f, 0f) < 0.2f) return true;
                        float lens = 0.5f * (1f - (x * x) / 0.81f);
                        float ay = Mathf.Abs(y);
                        return ay <= lens && ay >= lens - 0.12f;
                    };
                case RuneId.Tree:
                    {
                        Vector2[] t1 = { new Vector2(-0.7f, -0.3f), new Vector2(0f, 0.3f), new Vector2(0.7f, -0.3f) };
                        Vector2[] t2 = { new Vector2(-0.5f, 0.1f), new Vector2(0f, 0.65f), new Vector2(0.5f, 0.1f) };
                        Vector2[] t3 = { new Vector2(-0.3f, 0.45f), new Vector2(0f, 0.9f), new Vector2(0.3f, 0.45f) };
                        return (x, y) => InPoly(x, y, t1) || InPoly(x, y, t2) || InPoly(x, y, t3)
                                         || (Mathf.Abs(x) < 0.1f && y > -0.85f && y < -0.2f);
                    }
                default: // Gate
                    return (x, y) =>
                    {
                        bool outer = (Mathf.Abs(x) < 0.62f && y < 0.15f && y > -0.85f) || Dist(x, y, 0f, 0.15f) < 0.62f;
                        bool inner = (Mathf.Abs(x) < 0.34f && y < 0.15f && y > -0.9f) || Dist(x, y, 0f, 0.15f) < 0.34f;
                        return outer && !inner;
                    };
            }
        }
    }
}
