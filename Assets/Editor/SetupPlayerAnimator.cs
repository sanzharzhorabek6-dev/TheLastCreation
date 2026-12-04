using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// Генерирует AnimatorController игрока из FBX-анимаций в Assets/PlayerModel.
// Запуск: Tools -> Setup Player Animator.
// Результат: Assets/PlayerModel/PlayerAnimator.controller (пересоздаётся при каждом запуске).
public static class SetupPlayerAnimator
{
    const string ModelFolder = "Assets/PlayerModel";
    const string ControllerPath = ModelFolder + "/PlayerAnimator.controller";

    // Точные имена FBX-файлов в Assets/PlayerModel.
    const string IdleFbx = "Idle (3).fbx";
    const string WalkFbx = "Standard Walk.fbx";
    const string RunFbx = "Fast Run (3).fbx";
    const string CrouchIdleFbx = "Crouch Idle (1).fbx";
    const string CrouchWalkFbx = "Crouch Walk Forward.fbx";
    const string JumpFbx = "Jump.fbx";
    const string BracedHangFbx = "Idle To Braced Hang.fbx";
    const string HangingIdleFbx = "Hanging Idle (1).fbx";
    const string ClimbingFbx = "Climbing Up Wall.fbx";

    // Циклические клипы — убеждаемся, что у них включён Loop Time.
    // Jump и Idle To Braced Hang однократные, их не трогаем.
    static readonly string[] LoopingFbx =
    {
        IdleFbx, WalkFbx, RunFbx, CrouchIdleFbx, CrouchWalkFbx, HangingIdleFbx, ClimbingFbx,
    };

    [MenuItem("Tools/Setup Player Animator")]
    public static void Run()
    {
        EnsureLoopingAndHumanoid();

        AnimationClip idle = LoadClip(IdleFbx);
        AnimationClip walk = LoadClip(WalkFbx);
        AnimationClip run = LoadClip(RunFbx);
        AnimationClip crouchIdle = LoadClip(CrouchIdleFbx);
        AnimationClip crouchWalk = LoadClip(CrouchWalkFbx);
        AnimationClip jump = LoadClip(JumpFbx);
        AnimationClip bracedHang = LoadClip(BracedHangFbx);
        AnimationClip hangingIdle = LoadClip(HangingIdleFbx);
        AnimationClip climbing = LoadClip(ClimbingFbx);

        if (idle == null || walk == null || run == null || crouchIdle == null ||
            crouchWalk == null || jump == null || bracedHang == null ||
            hangingIdle == null || climbing == null)
        {
            Debug.LogError("Setup Player Animator: не удалось загрузить все клипы, контроллер не создан.");
            return;
        }

        // Пересоздаём контроллер с нуля, чтобы пункт меню можно было запускать повторно.
        if (File.Exists(ControllerPath)) AssetDatabase.DeleteAsset(ControllerPath);

        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        AnimatorStateMachine sm = controller.layers[0].stateMachine;

        AddParameters(controller);

        AnimatorState idleS = AddState(sm, "Idle", idle, new Vector3(300, 30));
        AnimatorState walkS = AddState(sm, "Walk", walk, new Vector3(550, 30));
        AnimatorState runS = AddState(sm, "Run", run, new Vector3(800, 30));
        AnimatorState jumpS = AddState(sm, "Jump", jump, new Vector3(550, 180));
        AnimatorState crouchIdleS = AddState(sm, "Crouch Idle", crouchIdle, new Vector3(300, 330));
        AnimatorState crouchWalkS = AddState(sm, "Crouch Walk", crouchWalk, new Vector3(550, 330));
        AnimatorState bracedHangS = AddState(sm, "Braced Hang", bracedHang, new Vector3(100, 480));
        AnimatorState hangingIdleS = AddState(sm, "Hanging Idle", hangingIdle, new Vector3(300, 480));
        AnimatorState climbingS = AddState(sm, "Climbing", climbing, new Vector3(550, 480));

        sm.defaultState = idleS;

        // ---------- Переходы ----------
        // В каждом состоянии переход на стену проверяется первым (приоритет).

        // Idle
        Quick(idleS, bracedHangS).AddCondition(AnimatorConditionMode.If, 0f, "IsClimbing");
        Quick(idleS, crouchIdleS).AddCondition(AnimatorConditionMode.If, 0f, "IsCrouching");
        Quick(idleS, jumpS).AddCondition(AnimatorConditionMode.If, 0f, "Jump");
        Quick(idleS, runS).AddCondition(AnimatorConditionMode.Greater, 0.7f, "Speed");
        Quick(idleS, walkS).AddCondition(AnimatorConditionMode.Greater, 0.05f, "Speed");

        // Walk
        Quick(walkS, bracedHangS).AddCondition(AnimatorConditionMode.If, 0f, "IsClimbing");
        Quick(walkS, crouchWalkS).AddCondition(AnimatorConditionMode.If, 0f, "IsCrouching");
        Quick(walkS, jumpS).AddCondition(AnimatorConditionMode.If, 0f, "Jump");
        Quick(walkS, runS).AddCondition(AnimatorConditionMode.Greater, 0.7f, "Speed");
        Quick(walkS, idleS).AddCondition(AnimatorConditionMode.Less, 0.05f, "Speed");

        // Run
        Quick(runS, bracedHangS).AddCondition(AnimatorConditionMode.If, 0f, "IsClimbing");
        Quick(runS, crouchWalkS).AddCondition(AnimatorConditionMode.If, 0f, "IsCrouching");
        Quick(runS, jumpS).AddCondition(AnimatorConditionMode.If, 0f, "Jump");
        Quick(runS, walkS).AddCondition(AnimatorConditionMode.Less, 0.7f, "Speed");
        Quick(runS, idleS).AddCondition(AnimatorConditionMode.Less, 0.05f, "Speed");

        // Crouch Idle
        Quick(crouchIdleS, bracedHangS).AddCondition(AnimatorConditionMode.If, 0f, "IsClimbing");
        Quick(crouchIdleS, crouchWalkS).AddCondition(AnimatorConditionMode.Greater, 0.05f, "Speed");
        Quick(crouchIdleS, idleS).AddCondition(AnimatorConditionMode.IfNot, 0f, "IsCrouching");

        // Crouch Walk
        Quick(crouchWalkS, bracedHangS).AddCondition(AnimatorConditionMode.If, 0f, "IsClimbing");
        Quick(crouchWalkS, crouchIdleS).AddCondition(AnimatorConditionMode.Less, 0.05f, "Speed");
        Quick(crouchWalkS, idleS).AddCondition(AnimatorConditionMode.IfNot, 0f, "IsCrouching");

        // Jump: ухватились за стену в полёте — в захват.
        Quick(jumpS, bracedHangS).AddCondition(AnimatorConditionMode.If, 0f, "IsClimbing");
        // Jump -> Idle: приземлились (IsGrounded) — мгновенный возврат в локомоцию.
        Quick(jumpS, idleS).AddCondition(AnimatorConditionMode.If, 0f, "IsGrounded");
        // Страховка: даже если параметр IsGrounded не придёт, клип Jump не замерзает —
        // на 85% анимации включается переход по завершению (exitTime=0.85, duration=0.15).
        AnimatorStateTransition jumpExit = Tran(jumpS, idleS, true, 0.15f);
        jumpExit.exitTime = 0.85f;

        // Idle To Braced Hang играется полностью до конца, затем покой в висе.
        Tran(bracedHangS, hangingIdleS, true, 0.25f);
        // Если игрок отпустил стену во время захвата — прерываем анимацию.
        Quick(bracedHangS, idleS).AddCondition(AnimatorConditionMode.IfNot, 0f, "IsClimbing");

        // Hanging Idle
        Quick(hangingIdleS, climbingS).AddCondition(AnimatorConditionMode.If, 0f, "IsMovingOnWall");
        Quick(hangingIdleS, idleS).AddCondition(AnimatorConditionMode.IfNot, 0f, "IsClimbing");

        // Climbing: остановились на стене — вис; отпустили стену — вниз.
        AnimatorStateTransition climbingToHang = Quick(climbingS, hangingIdleS);
        climbingToHang.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsMovingOnWall");
        climbingToHang.AddCondition(AnimatorConditionMode.If, 0f, "IsClimbing");
        Quick(climbingS, idleS).AddCondition(AnimatorConditionMode.IfNot, 0f, "IsClimbing");

        AssetDatabase.SaveAssets();

        Selection.activeObject = controller;
        EditorGUIUtility.PingObject(controller);
        Debug.Log("Setup Player Animator: создан " + ControllerPath +
                  " — 9 состояний; параметры: Speed (float), IsGrounded, IsCrouching, IsClimbing, IsMovingOnWall (bool), Jump (trigger).");
    }

    // ---------- Вспомогательные методы ----------

    static void AddParameters(AnimatorController controller)
    {
        controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
        controller.AddParameter("IsGrounded", AnimatorControllerParameterType.Bool);
        controller.AddParameter("IsCrouching", AnimatorControllerParameterType.Bool);
        controller.AddParameter("IsClimbing", AnimatorControllerParameterType.Bool);
        controller.AddParameter("IsMovingOnWall", AnimatorControllerParameterType.Bool);
        controller.AddParameter("Jump", AnimatorControllerParameterType.Trigger);
    }

    static AnimatorState AddState(AnimatorStateMachine sm, string name, AnimationClip clip, Vector3 position)
    {
        AnimatorState state = sm.AddState(name, position);
        state.motion = clip;
        return state;
    }

    // Прерываемый переход: Has Exit Time выключен, быстрый fade 0.1с.
    static AnimatorStateTransition Quick(AnimatorState from, AnimatorState to)
    {
        return Tran(from, to, false, 0.1f);
    }

    static AnimatorStateTransition Tran(AnimatorState from, AnimatorState to, bool hasExitTime, float duration)
    {
        AnimatorStateTransition t = from.AddTransition(to);
        t.hasExitTime = hasExitTime;
        t.exitTime = 1f;
        t.duration = duration;
        t.canTransitionToSelf = false;
        return t;
    }

    // Загружает AnimationClip из FBX: сначала ищем клип с именем как у файла, иначе первый найденный.
    static AnimationClip LoadClip(string fbxName)
    {
        string path = ModelFolder + "/" + fbxName;
        if (!File.Exists(path))
        {
            Debug.LogError("Setup Player Animator: не найден файл " + path);
            return null;
        }

        AnimationClip fallback = null;
        foreach (UnityEngine.Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
        {
            AnimationClip clip = asset as AnimationClip;
            if (clip == null) continue;
            // Пропускаем служебный клип-превью импортера, нужен настроенный клип.
            if (clip.name.StartsWith("__preview__")) continue;
            if (clip.name == Path.GetFileNameWithoutExtension(fbxName)) return clip;
            if (fallback == null) fallback = clip;
        }

        if (fallback == null)
        {
            Debug.LogError("Setup Player Animator: в " + path + " нет AnimationClip.");
            return null;
        }
        return fallback;
    }

    // Включает Loop Time циклическим клипам и предупреждает, если FBX не Humanoid.
    static void EnsureLoopingAndHumanoid()
    {
        foreach (string fbxName in LoopingFbx)
        {
            string path = ModelFolder + "/" + fbxName;
            ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null) continue;

            if (importer.animationType != ModelImporterAnimationType.Human)
                Debug.LogWarning("Setup Player Animator: " + fbxName + " не настроен как Humanoid.");

            ModelImporterClipAnimation[] clips = importer.clipAnimations;
            if (clips.Length == 0) clips = importer.defaultClipAnimations;

            bool changed = false;
            foreach (ModelImporterClipAnimation clip in clips)
            {
                if (!clip.loopTime)
                {
                    clip.loopTime = true;
                    changed = true;
                }
            }
            if (changed)
            {
                importer.clipAnimations = clips;
                importer.SaveAndReimport();
                Debug.Log("Setup Player Animator: " + fbxName + " — включён Loop Time.");
            }
        }
    }
}
