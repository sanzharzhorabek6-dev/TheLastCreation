using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// Tools -> Generate Level 1: собирает сцену Level_1 — пещеру с развилкой, случайные ловушки,
// игрока, камеру, Хранителя и артефакт. Пещера — Level1Builder.Cave.cs, ловушки — Level1Builder.Traps.cs.
public static partial class Level1Builder
{
    const string ScenePath = "Assets/Scenes/Level_1.unity";
    const string GeneratedDir = "Assets/Level1/Generated";
    const string MeshDir = GeneratedDir + "/Meshes";
    const string MaterialDir = GeneratedDir + "/Materials";

    // Основной путь: 0–3 общий, с u = 3 развилка; левый рукав (3–6) — низкий проход;
    // правый рукав (ветка) — огромная пещера. Оба сходятся в точке 6.
    static readonly Vector3[] MainPoints =
    {
        new Vector3(0f, 0f, 0f),
        new Vector3(0f, 0f, 14f),
        new Vector3(0f, 0f, 26f),
        new Vector3(0f, 0f, 36f),
        new Vector3(-8f, 0f, 44f),
        new Vector3(-8f, 0f, 58f),
        new Vector3(-8f, 0f, 70f),
        new Vector3(-14f, 0f, 84f),
        new Vector3(-14f, 0f, 96f),
        new Vector3(-14f, 0f, 116f),
        new Vector3(0f, 5f, 126f),
        new Vector3(0f, 5f, 138f),
        new Vector3(0f, 5f, 156f),
        new Vector3(0f, 5f, 186f)
    };

    static readonly float[] MainHalfWidth = { 4.2f, 4.6f, 4.2f, 4.8f, 3.8f, 4.0f, 4.8f, 4.6f, 4.4f, 4.8f, 5.6f, 12f, 6f, 8f };
    static readonly float[] MainCeiling = { 6f, 6.5f, 6.2f, 6.5f, 1.5f, 1.5f, 6.5f, 6.5f, 6.8f, 6.8f, 7.5f, 14f, 8f, 10f };

    // Второй обход у начала: петля слева от прямого коридора, сходится обратно в точке 2.
    static readonly Vector3[] LoopPoints =
    {
        new Vector3(0f, 0f, 14f),
        new Vector3(-11f, 0f, 12f),
        new Vector3(-17f, 0f, 20f),
        new Vector3(-12f, 0f, 30f),
        new Vector3(0f, 0f, 26f)
    };

    static readonly float[] LoopHalfWidth = { 4.2f, 5.5f, 6f, 5.2f, 4.2f };
    static readonly float[] LoopCeiling = { 6f, 7.5f, 8f, 7f, 6f };

    // Правый рукав: от развилки через огромный грот обратно к точке 6.
    static readonly Vector3[] BranchPoints =
    {
        new Vector3(0f, 0f, 36f),
        new Vector3(14f, 0f, 44f),
        new Vector3(26f, 0f, 58f),
        new Vector3(16f, 2f, 72f),
        new Vector3(-8f, 0f, 70f)
    };

    static readonly float[] BranchHalfWidth = { 4.8f, 7f, 20f, 9f, 4.8f };
    static readonly float[] BranchCeiling = { 6.5f, 10f, 19f, 12f, 6.5f };

    // Участок моста над пропастью на основном пути (параметр пути).
    public const float ChasmFrom = 8f;
    public const float ChasmTo = 9f;

    static CaveSpline mainRoute;
    static CaveSpline branchRoute;
    static CaveSpline loopRoute;
    static System.Random rng;
    static Material stone, stoneDark, rockWarm, wood, iron, rune, artifactMat, eye, cloak, dustMat, mushroomMat, pillarMat;

    // Позиции ловушек на основном пути (u), выбираются случайно при генерации.
    static float[] trapU;

    [MenuItem("Tools/Generate Level 1")]
    public static void Generate()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("[Level1Builder] Остановите Play Mode перед генерацией уровня.");
            return;
        }

        rng = new System.Random();
        mainRoute = new CaveSpline(MainPoints, MainHalfWidth, MainCeiling);
        branchRoute = new CaveSpline(BranchPoints, BranchHalfWidth, BranchCeiling);
        loopRoute = new CaveSpline(LoopPoints, LoopHalfWidth, LoopCeiling);
        trapU = RollTrapSlots();

        EnsureFolder("Assets/Level1");
        EnsureFolder(GeneratedDir);
        EnsureFolder(MeshDir);
        EnsureFolder(MaterialDir);
        EnsureFolder("Assets/Scenes");

        CreateMaterials();

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        ConfigureRenderSettings();

        var root = new GameObject("Level1").transform;
        BuildCave(root);
        BuildTraps(root);
        BuildFinalHall(root);
        BuildPlayer(root);
        BuildCamera();

        var dim = new GameObject("Dim Light").AddComponent<Light>();
        dim.type = LightType.Directional;
        dim.color = new Color(0.4f, 0.5f, 0.85f);
        dim.intensity = 0.08f;
        dim.shadows = LightShadows.None;
        dim.transform.rotation = Quaternion.Euler(60f, -30f, 0f);

        new GameObject("--Audio").AddComponent<ProceduralAudio>();

        EditorSceneManager.SaveScene(scene, ScenePath);
        AddToBuildSettings();
        AssetDatabase.SaveAssets();
        Debug.Log("[Level1Builder] Уровень создан: " + ScenePath + ", ловушки на u = " + string.Join(", ", System.Array.ConvertAll(trapU, v => v.ToString("0.00"))));
    }

    // Одна ловушка на каждом из участков 6–7, 7–8, 9–10, 10–11, 11–12 в случайной точке.
    static float[] RollTrapSlots()
    {
        int[] segments = { 6, 7, 9, 10, 11 };
        var slots = new float[segments.Length];
        for (int i = 0; i < segments.Length; i++)
        {
            slots[i] = segments[i] + Range(0.3f, 0.7f);
        }
        return slots;
    }

    static void BuildFinalHall(Transform root)
    {
        var altar = new LowPolyMeshBuilder(401);
        LowPolyMeshGenerator.AddAltar(altar, new Vector3(0f, 5f, 178f));
        altar.AddTorus(Matrix4x4.TRS(new Vector3(0f, 6.88f, 178f), Quaternion.identity, Vector3.one), 1.45f, 0.035f, 48, 4);
        Emit(root, "Altar", altar, stone, true);

        var pivot = new GameObject("ArtifactPivot").transform;
        pivot.SetParent(root, false);
        pivot.position = new Vector3(0f, 8.2f, 178f);

        var coreBuilder = new LowPolyMeshBuilder(402);
        LowPolyMeshGenerator.AddArtifactCore(coreBuilder);
        Emit(pivot, "ArtifactCore", coreBuilder, artifactMat, false);

        var shardBuilder = new LowPolyMeshBuilder(403);
        LowPolyMeshGenerator.AddShardRing(shardBuilder, 1.25f, 6);
        Emit(pivot, "ArtifactShards", shardBuilder, artifactMat, false);

        var ringBuilder = new LowPolyMeshBuilder(404);
        ringBuilder.AddTorus(Matrix4x4.identity, 1f, 0.03f, 72, 4);
        Mesh ringMesh = SaveAsset(ringBuilder.ToMesh("ArtifactRing"), MeshDir + "/ArtifactRing.asset");
        for (int i = 0; i < 2; i++)
        {
            var ringPivot = new GameObject("RingPivot" + i).transform;
            ringPivot.SetParent(pivot, false);
            var ring = EmitMesh(ringPivot, "Ring" + i, ringMesh, rune, false).transform;
            ring.localRotation = Quaternion.Euler(i == 0 ? 70f : -40f, 0f, i == 0 ? 0f : 30f);
            ring.localScale = Vector3.one * (i == 0 ? 1.2f : 1.55f);
            ringPivot.gameObject.AddComponent<ArtifactSpin>().speed = i == 0 ? 30f : -20f;
        }

        var artifactLight = new GameObject("ArtifactLight").AddComponent<Light>();
        artifactLight.transform.SetParent(pivot, false);
        artifactLight.type = LightType.Point;
        artifactLight.color = new Color(0.35f, 0.85f, 1f);
        artifactLight.intensity = 2.8f;
        artifactLight.range = 12f;
        artifactLight.shadows = LightShadows.None;

        var guardian = new LowPolyMeshBuilder(405);
        LowPolyMeshGenerator.AddGuardian(guardian, Vector3.zero);
        var eyes = new LowPolyMeshBuilder(406);
        LowPolyMeshGenerator.AddGuardianEyes(eyes, Vector3.zero);

        var guardianRoot = new GameObject("Guardian").transform;
        guardianRoot.SetParent(root, false);
        guardianRoot.position = new Vector3(0f, 5f, 184f);
        Emit(guardianRoot, "GuardianBody", guardian, stoneDark, false);
        Renderer eyeRenderer = Emit(guardianRoot, "GuardianEyes", eyes, eye, false).GetComponent<Renderer>();

        var dialogue = guardianRoot.gameObject.AddComponent<GuardianDialogue>();
        dialogue.guardianRoot = guardianRoot;
        dialogue.artifact = pivot;
        dialogue.eyeRenderer = eyeRenderer;
    }

    static void BuildPlayer(Transform root)
    {
        var player = new GameObject("Player");
        player.tag = "Player";
        player.transform.SetParent(root, false);
        player.transform.position = mainRoute.Start + Vector3.up * 0.05f;

        var cc = player.AddComponent<CharacterController>();
        cc.radius = 0.4f;
        cc.height = 1.8f;
        cc.center = new Vector3(0f, 0.9f, 0f);

        var controller = player.AddComponent<PlayerController>();
        player.AddComponent<PlayerHealth>();

        var visual = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        visual.name = "Visual";
        visual.transform.SetParent(player.transform, false);
        Object.DestroyImmediate(visual.GetComponent<Collider>());
        visual.GetComponent<Renderer>().sharedMaterial = cloak;
        controller.visual = visual.transform;

        var torch = new GameObject("CarriedTorch").AddComponent<Light>();
        torch.transform.SetParent(player.transform, false);
        torch.transform.localPosition = new Vector3(0.5f, 1.4f, 0.4f);
        torch.type = LightType.Point;
        torch.color = new Color(1f, 0.6f, 0.3f);
        torch.intensity = 1.4f;
        torch.range = 6f;
        torch.shadows = LightShadows.None;

        BuildDust(player.transform);
    }

    // Пылинки и споры вокруг игрока: создают объём и ощущение воздуха в пещере.
    static void BuildDust(Transform player)
    {
        var go = new GameObject("CaveDust");
        go.transform.SetParent(player, false);
        go.transform.localPosition = new Vector3(0f, 2f, 0f);
        var ps = go.AddComponent<ParticleSystem>();
        if (!go.TryGetComponent(out ParticleSystemRenderer psr)) psr = go.AddComponent<ParticleSystemRenderer>();
        psr.sharedMaterial = dustMat;

        var main = ps.main;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(6f, 10f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.01f, 0.06f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.05f);
        main.maxParticles = 300;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var emission = ps.emission;
        emission.rateOverTime = 14f;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(16f, 6f, 16f);
        shape.randomDirectionAmount = 1f;
        var color = ps.colorOverLifetime;
        color.enabled = true;
        var gradient = new Gradient
        {
            colorKeys = new[] { new GradientColorKey(new Color(0.75f, 0.82f, 1f), 0f), new GradientColorKey(new Color(0.75f, 0.82f, 1f), 1f) },
            alphaKeys = new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.5f, 0.25f), new GradientAlphaKey(0.5f, 0.75f), new GradientAlphaKey(0f, 1f) }
        };
        color.color = new ParticleSystem.MinMaxGradient(gradient);
    }

    static void BuildCamera()
    {
        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.01f, 0.012f, 0.02f);
        cam.fieldOfView = 62f;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 140f;
        camGo.AddComponent<AudioListener>();

        var third = camGo.AddComponent<ThirdPersonCamera>();
        third.target = GameObject.FindWithTag("Player").transform;
        camGo.transform.position = mainRoute.Start + new Vector3(0f, 2.5f, -4f);
        camGo.transform.LookAt(mainRoute.Start + Vector3.up * 1.5f);
    }

    static void ConfigureRenderSettings()
    {
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogDensity = 0.035f;
        RenderSettings.fogColor = new Color(0.025f, 0.03f, 0.055f);
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.045f, 0.055f, 0.1f);
    }

    static void CreateMaterials()
    {
        stone = StandardMat("CaveStone", new Color(0.2f, 0.2f, 0.23f), 0.15f);
        stoneDark = StandardMat("GuardianStone", new Color(0.03f, 0.03f, 0.045f), 0.12f);
        rockWarm = StandardMat("CaveRockWarm", new Color(0.27f, 0.24f, 0.21f), 0.1f);
        wood = StandardMat("OldWood", new Color(0.25f, 0.16f, 0.09f), 0.2f);
        iron = StandardMat("Iron", new Color(0.2f, 0.18f, 0.16f), 0.4f, 0.6f);
        rune = StandardMat("RuneGlow", new Color(0.03f, 0.08f, 0.1f), 0.6f, 0f, new Color(0.25f, 0.95f, 1f) * 2.2f);
        artifactMat = StandardMat("ArtifactCore", new Color(0.45f, 0.88f, 0.98f), 0.95f, 0f, new Color(0.2f, 0.8f, 1f) * 1.4f);
        eye = StandardMat("GuardianEyes", Color.black, 0.5f, 0f, new Color(1f, 0.6f, 0.25f) * 2.4f);
        cloak = StandardMat("Cloak", new Color(0.08f, 0.07f, 0.09f), 0.1f);
        mushroomMat = StandardMat("Mushroom", new Color(0.1f, 0.2f, 0.14f), 0.6f, 0f, new Color(0.2f, 1f, 0.6f) * 1.2f);
        pillarMat = StandardMat("RuinPillar", new Color(0.3f, 0.29f, 0.27f), 0.12f);
        dustMat = CreateDustMaterial();
    }

    static Material StandardMat(string name, Color albedo, float smoothness, float metallic = 0f, Color? emission = null)
    {
        var mat = new Material(Shader.Find("Standard")) { name = name };
        mat.color = albedo;
        mat.SetFloat("_Glossiness", smoothness);
        mat.SetFloat("_Metallic", metallic);
        if (emission.HasValue)
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", emission.Value);
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        return SaveAsset(mat, $"{MaterialDir}/{name}.mat");
    }

    static Material CreateDustMaterial()
    {
        const int size = 32;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f) / size * 2f - 1f;
                float dy = (y + 0.5f) / size * 2f - 1f;
                float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(a * a * 255f));
            }
        }
        tex.SetPixels32(pixels);
        tex.Apply();
        Texture2D savedTex = SaveAsset(tex, MaterialDir + "/DustDot.asset");

        Shader shader = Shader.Find("Legacy Shaders/Particles/Additive") ?? Shader.Find("Sprites/Default");
        var mat = new Material(shader) { name = "CaveDust" };
        mat.mainTexture = savedTex;
        mat.SetColor("_TintColor", new Color(0.5f, 0.6f, 0.8f, 0.5f));
        return SaveAsset(mat, $"{MaterialDir}/CaveDust.mat");
    }

    // ---------- Утилиты ----------

    static GameObject Emit(Transform parent, string name, LowPolyMeshBuilder builder, Material material, bool collide)
    {
        Mesh mesh = SaveAsset(builder.ToMesh(name), $"{MeshDir}/{name}.asset");
        return EmitMesh(parent, name, mesh, material, collide);
    }

    static GameObject EmitMesh(Transform parent, string name, Mesh mesh, Material material, bool collide)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = material;
        if (collide) go.AddComponent<MeshCollider>().sharedMesh = mesh;
        return go;
    }

    static float Range(float min, float max)
    {
        return min + (float)rng.NextDouble() * (max - min);
    }

    static T SaveAsset<T>(T obj, string path) where T : Object
    {
        if (AssetDatabase.LoadAssetAtPath<T>(path) != null) AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(obj, path);
        return AssetDatabase.LoadAssetAtPath<T>(path);
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
        string name = System.IO.Path.GetFileName(path);
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, name);
    }

    static void AddToBuildSettings()
    {
        var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (scenes.Exists(s => s.path == ScenePath)) return;
        scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
