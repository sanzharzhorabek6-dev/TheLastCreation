using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// Tools -> Generate Main Menu Scene: собирает сцену MainMenu с нуля.
// UI находится в MainMenuSceneBuilder.UI.cs.
public static partial class MainMenuSceneBuilder
{
    const string ScenePath = "Assets/Scenes/MainMenu.unity";

    [MenuItem("Tools/Generate Main Menu Scene")]
    public static void Generate()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("[MainMenuSceneBuilder] Остановите Play Mode перед генерацией сцены.");
            return;
        }

        EnsureFolder("Assets/Scenes");

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        ConfigureRenderSettings();

        var cam = CreateCamera();

        var moon = new GameObject("Moon Light").AddComponent<Light>();
        moon.type = LightType.Directional;
        moon.color = new Color(0.45f, 0.55f, 0.9f);
        moon.intensity = 0.25f;
        moon.shadows = LightShadows.Soft;
        moon.transform.rotation = Quaternion.Euler(55f, -35f, 0f);

        var atmoGo = new GameObject("--Atmosphere");
        var atmosphere = atmoGo.AddComponent<MainMenuAtmosphere>();
        atmosphere.targetCamera = cam;

        new GameObject("--Audio").AddComponent<ProceduralAudio>();

        BuildUI();

        EditorSceneManager.SaveScene(scene, ScenePath);
        AddToBuildSettings(ScenePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[MainMenuSceneBuilder] Сцена MainMenu создана: " + ScenePath);
    }

    static void ConfigureRenderSettings()
    {
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogDensity = 0.045f;
        RenderSettings.fogColor = new Color(0.035f, 0.04f, 0.075f);
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.07f, 0.08f, 0.16f);
    }

    static Camera CreateCamera()
    {
        var go = new GameObject("Main Camera");
        go.tag = "MainCamera";
        var cam = go.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.015f, 0.018f, 0.03f);
        cam.fieldOfView = 46f;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 60f;
        go.AddComponent<AudioListener>();
        go.transform.position = new Vector3(0f, 2.6f, -9.5f);
        go.transform.LookAt(new Vector3(-1.8f, 2.6f, 0f));
        return cam;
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

    static void AddToBuildSettings(string scenePath)
    {
        var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (!scenes.Exists(s => s.path == scenePath))
        {
            scenes.Insert(0, new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
