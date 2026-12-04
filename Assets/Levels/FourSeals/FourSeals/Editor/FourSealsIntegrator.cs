using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FourSeals.EditorTools
{
    /// <summary>
    /// Меню "Four Seals > Integrate Minigame Into Current Scene": встраивает готовую мини-игру
    /// в ЛЮБУЮ текущую открытую сцену. Если в редакторе выделен объект (например, 3D-модель
    /// двери) — Door1Interaction настраивается прямо на нём; если ничего не выделено —
    /// стандартная дверь-заглушка ставится перед камерой SceneView. Повторный запуск безопасен.
    /// </summary>
    public static class FourSealsIntegrator
    {
        const string MinigameRootName = "FourSealsMinigame";
        const string DoorName = "Door 1";

        [MenuItem("Four Seals/Integrate Minigame Into Current Scene")]
        public static void Integrate()
        {
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog("Four Seals", "Остановите Play Mode перед интеграцией.", "OK");
                return;
            }

            var scene = EditorSceneManager.GetActiveScene();
            if (!scene.IsValid()) return;

            FourSealsBuilder.GenerateAssets();

            // Чистим предыдущую интеграцию (только наши объекты).
            RemoveDeep(MinigameRootName);
            RemoveDeep("GateStone_Left");
            RemoveDeep("GateStone_Right");
            RemoveDeep("GateStone_Top");
            RemoveDeep("GateFrame_Left");
            RemoveDeep("GateFrame_Right");
            RemoveDeep("GateFrame_Top");
            // Стандартную дверь-заглушку убираем только если её создали мы
            // (выделенная модель пользователя не трогается).
            if (Selection.activeGameObject == null) RemoveDeep(DoorName);

            var pm = BuildMinigame();
            BuildDoor(pm);
            EnsureEventSystem();

            EditorSceneManager.MarkSceneDirty(scene);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[FourSeals] Мини-игра интегрирована в сцену '" + scene.name + "'.");
        }

        // ---------------------------------------------------------------- мини-игра

        static PuzzleManager BuildMinigame()
        {
            var root = new GameObject(MinigameRootName);
            root.transform.position = new Vector3(0f, -500f, 0f); // далеко от уровня, чтобы не пересекаться
            root.transform.rotation = Quaternion.identity;
            root.transform.localScale = Vector3.one;

            // --- камера мини-игры ---
            var camGo = new GameObject("PuzzleCamera");
            camGo.transform.SetParent(root.transform, false);
            camGo.transform.localPosition = new Vector3(0f, 0f, -8f);
            camGo.transform.localRotation = Quaternion.identity;
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.02f, 0.02f, 0.03f);
            cam.fieldOfView = 50f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 40f;
            cam.depth = 100f;
            cam.allowHDR = true;

            // --- освещение (действует только пока корень активен) ---
            var dirGo = new GameObject("PuzzleDirectionalLight");
            dirGo.transform.SetParent(root.transform, false);
            dirGo.transform.localRotation = Quaternion.Euler(25f, 20f, 0f);
            var dir = dirGo.AddComponent<Light>();
            dir.type = LightType.Directional;
            dir.intensity = 0.6f;
            dir.color = new Color(1f, 0.9f, 0.75f);
            dir.shadows = LightShadows.None;

            var torchGo = new GameObject("PuzzleTorchLight");
            torchGo.transform.SetParent(root.transform, false);
            torchGo.transform.localPosition = new Vector3(0f, 0.5f, -3.5f);
            var torch = torchGo.AddComponent<Light>();
            torch.type = LightType.Point;
            torch.range = 14f;
            torch.intensity = 3f;
            torch.color = new Color(1f, 0.7f, 0.4f);
            torch.shadows = LightShadows.None;

            // --- стена за механизмом ---
            GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = "PuzzleWall";
            wall.transform.SetParent(root.transform, false);
            wall.transform.localPosition = new Vector3(0f, 0f, 0.5f);
            wall.transform.localScale = new Vector3(18f, 10f, 0.5f);
            wall.GetComponent<Renderer>().sharedMaterial = FourSealsBuilder.StoneWall;
            Object.DestroyImmediate(wall.GetComponent<Collider>());

            // --- механизм колец ---
            var mech = new GameObject("FourSealsMechanism");
            mech.transform.SetParent(root.transform, false);

            var rings = new RuneRing[4];
            for (int i = 0; i < 4; i++)
            {
                rings[i] = FourSealsBuilder.BuildRing(mech.transform, FourSealsBuilder.RingNames[i], i,
                    FourSealsBuilder.RingMeshes[i], FourSealsBuilder.StoneRing, FourSealsBuilder.RuneSprites,
                    FourSealsBuilder.Config.rings[i]);
            }

            var hub = new GameObject("Hub");
            hub.transform.SetParent(mech.transform, false);
            hub.AddComponent<MeshFilter>().sharedMesh = FourSealsBuilder.HubMesh;
            hub.AddComponent<MeshRenderer>().sharedMaterial = FourSealsBuilder.StoneRing;

            // Неподвижный маркер сверху (не дочерний ни одному кольцу).
            var marker = new GameObject("SelectionMarker");
            marker.transform.SetParent(mech.transform, false);
            marker.transform.localPosition = new Vector3(0f, FourSealsBuilder.ROut[0] + 0.38f, -0.2f);
            marker.transform.localScale = Vector3.one * 0.45f;
            var msr = marker.AddComponent<SpriteRenderer>();
            msr.sprite = FourSealsBuilder.MarkerSprite;
            msr.sortingOrder = 6;

            var strip = new GameObject("SelectionStrip");
            strip.transform.SetParent(mech.transform, false);
            float stripH = FourSealsBuilder.ROut[0] - FourSealsBuilder.RIn[3];
            strip.transform.localPosition = new Vector3(0f, (FourSealsBuilder.ROut[0] + FourSealsBuilder.RIn[3]) * 0.5f, -0.2f);
            strip.transform.localScale = new Vector3(0.55f, stripH, 1f);
            var ssr = strip.AddComponent<SpriteRenderer>();
            ssr.sprite = FourSealsBuilder.PixelSprite;
            ssr.color = new Color(1f, 0.85f, 0.5f, 0.10f);
            ssr.sortingOrder = 5;

            // --- подсказки ---
            BuildClue(root.transform, "Clue1_SymbolTable", new Vector3(-5.4f, 1.7f, 0f), new Vector3(1.3f, 1.6f, 0.25f), cam,
                "Таблица символов",
                "Древняя каменная табличка. На ней высечены восемь знаков и их названия.",
                new[] { RuneId.Sun, RuneId.Moon, RuneId.Star, RuneId.Mountain, RuneId.River, RuneId.Eye, RuneId.Tree, RuneId.Gate });
            BuildClue(root.transform, "Clue2_SunMoon", new Vector3(-5.4f, -0.1f, 0f), new Vector3(1.6f, 0.8f, 0.2f), cam,
                "Надпись на стене",
                "Дневной свет открывает путь, а лунная тень замыкает его.",
                new[] { RuneId.Sun, RuneId.Moon });
            BuildClue(root.transform, "Clue3_MountainStar", new Vector3(-5.4f, -1.5f, 0f), new Vector3(1.6f, 0.8f, 0.2f), cam,
                "Древняя надпись",
                "После дневного света следует каменная вершина. За вершиной — небесная искра.",
                new[] { RuneId.Mountain, RuneId.Star });

            // --- логика ---
            var sys = new GameObject("PuzzleSystem");
            sys.transform.SetParent(root.transform, false);

            var drag = sys.AddComponent<RingDragController>();
            drag.cam = cam;
            drag.mechanismRoot = mech.transform;
            drag.rings = rings;

            var audio = sys.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.spatialBlend = 0f;

            var pm = sys.AddComponent<PuzzleManager>();
            pm.config = FourSealsBuilder.Config;
            pm.library = FourSealsBuilder.Library;
            pm.rings = rings;
            pm.drag = drag;
            pm.mechanismRoot = mech.transform;
            pm.audioSource = audio;

            // --- UI ---
            FourSealsBuilder.BuildUI(pm, FourSealsBuilder.Library);
            Canvas canvas = Object.FindObjectOfType<Canvas>();
            if (canvas != null)
            {
                canvas.transform.SetParent(root.transform, false);
                canvas.sortingOrder = 20;
            }

            // Прячем до взаимодействия.
            root.SetActive(false);
            return pm;
        }

        static void BuildClue(Transform parent, string name, Vector3 localPos, Vector3 scale, Camera cam,
                              string title, string body, RuneId[] icons)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = FourSealsBuilder.StoneClue;

            var clue = go.AddComponent<ClueInteractable>();
            clue.title = title;
            clue.body = body;
            clue.illustrations = icons;
            clue.library = FourSealsBuilder.Library;
            clue.cam = cam;
        }

        // ---------------------------------------------------------------- дверь

        static void BuildDoor(PuzzleManager pm)
        {
            GameObject target = Selection.activeGameObject;

            if (target == null)
            {
                // Ничего не выделено — стандартная дверь-заглушка перед камерой SceneView.
                Vector3 pos = new Vector3(0f, 2.4f, 0f);
                var view = SceneView.lastActiveSceneView;
                if (view != null && view.camera != null)
                {
                    Transform camT = view.camera.transform;
                    pos = camT.position + camT.forward * 4f;
                }

                // Высота пола — лучом вниз, чтобы дверь стояла на земле.
                RaycastHit hit;
                if (Physics.Raycast(pos + Vector3.up * 50f, Vector3.down, out hit, 200f))
                {
                    pos.x = hit.point.x;
                    pos.z = hit.point.z;
                    pos.y = hit.point.y + 2.4f;
                }
                else pos.y = 2.4f;

                GameObject door = GameObject.CreatePrimitive(PrimitiveType.Cube);
                door.name = DoorName;
                door.transform.position = pos;
                door.transform.localScale = new Vector3(3.5f, 6.8f, 0.5f);
                door.GetComponent<Renderer>().sharedMaterial = FourSealsBuilder.DoorMat;
                target = door;
            }

            // Вешаем/достаём Door1Interaction и связываем с мини-игрой.
            bool added = false;
            var inter = target.GetComponent<Door1Interaction>();
            if (inter == null)
            {
                inter = target.AddComponent<Door1Interaction>();
                added = true;
            }

            inter.playerTransform = GameObject.FindWithTag("Player") != null
                ? GameObject.FindWithTag("Player").transform : null;
            inter.puzzleManager = pm;
            inter.minigameRoot = FindDeep(MinigameRootName) != null
                ? FindDeep(MinigameRootName).gameObject : null;
            inter.doorTransform = target.transform;
            inter.interactionDistance = 4.5f;
            inter.promptText = "Press E to interact";

            // Настройки движения ставим только на свежий компонент —
            // существующие настройки пользователя не перезаписываем.
            if (added)
            {
                inter.openMode = Door1Interaction.DoorOpenMode.Slide;
                inter.openOffset = new Vector3(0f, 6.9f, 0f);
            }
        }

        static Transform FindDeep(string name)
        {
            var scene = EditorSceneManager.GetActiveScene();
            foreach (var rootGo in scene.GetRootGameObjects())
            {
                foreach (var t in rootGo.GetComponentsInChildren<Transform>(true))
                    if (t.name == name) return t;
            }
            return null;
        }

        static void RemoveDeep(string name)
        {
            Transform t = FindDeep(name);
            if (t != null) Object.DestroyImmediate(t.gameObject);
        }

        static void EnsureEventSystem()
        {
            if (Object.FindObjectOfType<EventSystem>() != null) return;
            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            es.transform.SetParent(null, false);
        }
    }
}
