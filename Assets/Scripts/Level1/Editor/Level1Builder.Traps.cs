using System.Collections.Generic;
using UnityEngine;

// Ловушки основного пути: типы и точки выбираются случайно (повторы разрешены),
// мост над пропастью и чекпоинты стоят на своих местах.
public static partial class Level1Builder
{
    enum TrapKind { Stakes, Spikes, Pendulum, SlidingWalls, Rune, Gas }

    static void BuildTraps(Transform root)
    {
        BuildCheckpoints(root);
        foreach (float u in trapU)
        {
            TrapKind kind = RollTrapKind(u);
            BuildTrap(root, kind, u);
        }
        BuildCollapsingBridge(root);
    }

    // Широкие участки (гроты) не берут стены-тиски: их нельзя «сжать» в проход.
    static TrapKind RollTrapKind(float u)
    {
        bool wide = mainRoute.HalfWidth(u) > 3.5f;
        while (true)
        {
            var kind = (TrapKind)rng.Next(6);
            if (wide && kind == TrapKind.SlidingWalls) continue;
            return kind;
        }
    }

    static void BuildTrap(Transform root, TrapKind kind, float u)
    {
        switch (kind)
        {
            case TrapKind.Stakes: BuildFallingStakes(root, u); break;
            case TrapKind.Spikes: BuildSpikeFloor(root, u); break;
            case TrapKind.Pendulum: BuildPendulum(root, u); break;
            case TrapKind.SlidingWalls: BuildSlidingWalls(root, u); break;
            case TrapKind.Rune: BuildRuneTrap(root, u); break;
            case TrapKind.Gas: BuildGasVent(root, u); break;
        }
    }

    // Ядовитый газ: из трещин в полу поднимается облако. Выпускается циклами: облако видно,
    // когда оно опасно, и пропадает на время.
    static void BuildGasVent(Transform root, float u)
    {
        Transform frame = TrapFrame(root, "GasVent", u);
        float hw = mainRoute.HalfWidth(u);

        var cloud = new GameObject("GasCloud");
        cloud.transform.SetParent(frame, false);
        cloud.transform.localPosition = new Vector3(0f, 0.2f, 0f);
        var ps = cloud.AddComponent<ParticleSystem>();
        if (!cloud.TryGetComponent(out ParticleSystemRenderer psr)) psr = cloud.AddComponent<ParticleSystemRenderer>();
        psr.sharedMaterial = dustMat;

        var main = ps.main;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(2.5f, 3.5f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.5f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.8f, 1.6f);
        main.startColor = new Color(0.45f, 1f, 0.45f, 0.5f);
        main.maxParticles = 200;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var emission = ps.emission;
        emission.rateOverTime = 40f;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(hw * 2f, 0.3f, 4f);
        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.y = new ParticleSystem.MinMaxCurve(0.3f, 0.7f);
        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 2.4f));

        var trap = frame.gameObject.AddComponent<GasVent>();
        trap.zoneSize = new Vector3(hw * 2f, 4f, 5f);
        trap.cloud = ps;
    }

    static Transform TrapFrame(Transform root, string name, float u)
    {
        var go = new GameObject(name);
        go.transform.SetParent(root, false);
        go.transform.position = mainRoute.Point(u);
        go.transform.rotation = Quaternion.LookRotation(mainRoute.Tangent(u), Vector3.up);
        return go.transform;
    }

    static Transform Child(Transform parent, string name, Vector3 localPos)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        return go.transform;
    }

    static void BuildCheckpoints(Transform root)
    {
        int[] points = { 1, 4, 6, 8, 10, 12 };
        foreach (int p in points)
        {
            var cp = new GameObject("Checkpoint" + p);
            cp.transform.SetParent(root, false);
            cp.transform.position = mainRoute.Point(p);
            cp.AddComponent<Checkpoint>().zoneSize = new Vector3(4f, 3f, 4f);
        }
    }

    // Падающие колья: висят под сводом и падают при входе игрока.
    static void BuildFallingStakes(Transform root, float u)
    {
        Transform frame = TrapFrame(root, "FallingStakes", u);
        float hw = mainRoute.HalfWidth(u);
        float pivotY = mainRoute.Ceiling(u) - 0.3f;

        var stakeBuilder = new LowPolyMeshBuilder(rng.Next());
        stakeBuilder.AddLathe(Matrix4x4.identity, new[]
        {
            new Vector2(0f, -2.5f),
            new Vector2(0.12f, -1.2f),
            new Vector2(0.2f, 0f)
        }, 6, 0.05f, false, true);
        Mesh stakeMesh = SaveAsset(stakeBuilder.ToMesh("Stake"), MeshDir + "/Stake.asset");

        var stakes = new List<Transform>();
        foreach (float x in new[] { -hw * 0.6f, 0f, hw * 0.6f })
        {
            foreach (float z in new[] { -1.2f, 1.2f })
            {
                Transform s = EmitMesh(frame, "Stake", stakeMesh, iron, false).transform;
                s.localPosition = new Vector3(x, pivotY, z);
                stakes.Add(s);
            }
        }

        var trap = frame.gameObject.AddComponent<FallingStakes>();
        trap.zoneSize = new Vector3(hw * 2f, 4f, 5.2f);
        trap.stakes = stakes.ToArray();
        trap.fallDistance = pivotY - 2.7f;
        trap.stakeRadius = 0.3f;
        trap.damage = 35f;
    }

    // Шипы из пола: выдвигаются циклически, перед этим дрожат.
    static void BuildSpikeFloor(Transform root, float u)
    {
        Transform frame = TrapFrame(root, "SpikeFloor", u);
        float hw = mainRoute.HalfWidth(u);

        var spikeBuilder = new LowPolyMeshBuilder(rng.Next());
        spikeBuilder.AddLathe(Matrix4x4.identity, new[]
        {
            new Vector2(0.14f, 0f),
            new Vector2(0.07f, 0.4f),
            new Vector2(0f, 0.75f)
        }, 5, 0.05f, true, false);
        Mesh spikeMesh = SaveAsset(spikeBuilder.ToMesh("Spike"), MeshDir + "/Spike.asset");

        var spikes = new List<Transform>();
        for (int i = 0; i < 4; i++)
        {
            float x = Mathf.Lerp(-hw * 0.7f, hw * 0.7f, i / 3f);
            foreach (float z in new[] { -1f, 0f, 1f })
            {
                Transform s = EmitMesh(frame, "Spike", spikeMesh, iron, false).transform;
                s.localPosition = new Vector3(x, -0.75f, z);
                spikes.Add(s);
            }
        }

        var trap = frame.gameObject.AddComponent<SpikeFloor>();
        trap.zoneSize = new Vector3(hw * 2f, 2f, 4f);
        trap.spikes = spikes.ToArray();
        trap.riseHeight = 0.75f;
        trap.period = 2.6f;
        trap.upTime = 1.1f;
        trap.damage = 25f;
    }

    // Маятник: лезвие качается поперёк коридора; нижняя точка на уровне головы.
    static void BuildPendulum(Transform root, float u)
    {
        Transform frame = TrapFrame(root, "Pendulum", u);
        Transform pivot = Child(frame, "PendulumPivot", new Vector3(0f, 4.2f, 0f));

        var bladeBuilder = new LowPolyMeshBuilder(rng.Next());
        bladeBuilder.AddBox(Matrix4x4.TRS(new Vector3(0f, 1.35f, 0f), Quaternion.identity, Vector3.one), new Vector3(0.12f, 2.7f, 0.12f), 0f);
        bladeBuilder.AddRock(Matrix4x4.TRS(Vector3.zero, Quaternion.identity, Vector3.one * 0.6f), 0.1f);
        Transform blade = EmitMesh(pivot, "PendulumBlade", SaveAsset(bladeBuilder.ToMesh("PendulumBlade"), MeshDir + "/PendulumBlade.asset"), iron, false).transform;
        blade.localPosition = new Vector3(0f, -2.7f, 0f);

        var trap = frame.gameObject.AddComponent<Pendulum>();
        trap.pivot = pivot;
        trap.blade = blade;
        trap.amplitude = 40f;
        trap.speed = 1.4f;
        trap.bladeRadius = 0.6f;
        trap.damage = 45f;
    }

    // Стены-тиски: две плиты сходятся к центру и расходятся; проход открывается на миг.
    static void BuildSlidingWalls(Transform root, float u)
    {
        Transform frame = TrapFrame(root, "SlidingWalls", u);
        float hw = mainRoute.HalfWidth(u);

        var plateBuilder = new LowPolyMeshBuilder(rng.Next());
        plateBuilder.AddBox(Matrix4x4.TRS(new Vector3(0f, 1.3f, 0f), Quaternion.identity, Vector3.one), new Vector3(0.6f, 2.6f, 3f), 0.02f);
        Mesh plateMesh = SaveAsset(plateBuilder.ToMesh("Plate"), MeshDir + "/Plate.asset");

        Transform left = EmitMesh(frame, "PlateLeft", plateMesh, stone, false).transform;
        Transform right = EmitMesh(frame, "PlateRight", plateMesh, stone, false).transform;

        var trap = frame.gameObject.AddComponent<SlidingWalls>();
        trap.plateLeft = left;
        trap.plateRight = right;
        trap.corridorHalfWidth = hw;
        trap.openCenter = hw - 0.3f;
        trap.closedCenter = 0.9f;
        trap.period = 3.2f;
        trap.plateSize = new Vector3(0.6f, 2.6f, 3f);
        trap.damage = 40f;
    }

    // Магическая руна на полу: заряжается при приближении и вспыхивает.
    static void BuildRuneTrap(Transform root, float u)
    {
        Transform frame = TrapFrame(root, "RuneTrap", u);

        var runeBuilder = new LowPolyMeshBuilder(rng.Next());
        runeBuilder.AddTorus(Matrix4x4.TRS(new Vector3(0f, 0.05f, 0f), Quaternion.identity, Vector3.one), 1.6f, 0.04f, 40, 4);
        for (int i = 0; i < 8; i++)
        {
            float a = i * Mathf.PI * 2f / 8f;
            var pos = new Vector3(Mathf.Cos(a) * 1.6f, 0.06f, Mathf.Sin(a) * 1.6f);
            runeBuilder.AddBox(Matrix4x4.TRS(pos, Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f), Vector3.one), new Vector3(0.12f, 0.04f, 0.45f), 0.1f);
        }
        Renderer runeRenderer = EmitMesh(frame, "RuneCircle", SaveAsset(runeBuilder.ToMesh("RuneCircle"), MeshDir + "/RuneCircle.asset"), rune, false).GetComponent<Renderer>();

        var burstBuilder = new LowPolyMeshBuilder(rng.Next());
        burstBuilder.AddTorus(Matrix4x4.identity, 1f, 0.06f, 48, 4);
        Transform burst = EmitMesh(frame, "BurstRing", SaveAsset(burstBuilder.ToMesh("BurstRing"), MeshDir + "/BurstRing.asset"), rune, false).transform;
        burst.localPosition = new Vector3(0f, 0.1f, 0f);

        var glow = Child(frame, "RuneGlow", new Vector3(0f, 0.8f, 0f)).gameObject.AddComponent<Light>();
        glow.type = LightType.Point;
        glow.color = new Color(0.25f, 0.95f, 1f);
        glow.intensity = 1f;
        glow.range = 6f;
        glow.shadows = LightShadows.None;

        var trap = frame.gameObject.AddComponent<RuneTrap>();
        trap.runeRenderer = runeRenderer;
        trap.glow = glow;
        trap.burstRing = burst;
        trap.activateRadius = 3f;
        trap.burstRadius = 2.2f;
        trap.chargeTime = 1.4f;
        trap.burstTime = 0.4f;
        trap.cooldown = 3f;
        trap.damage = 30f;
    }

    // Деревянный мост над пропастью: доски обрушиваются после того, как на них наступили.
    static void BuildCollapsingBridge(Transform root)
    {
        const int count = 6;
        float span = ChasmTo - ChasmFrom;

        for (int i = 0; i < count; i++)
        {
            float u0 = ChasmFrom + span * i / count;
            float u1 = ChasmFrom + span * (i + 1) / count;
            float uMid = (u0 + u1) * 0.5f;
            float plankLength = (mainRoute.Point(u1) - mainRoute.Point(u0)).magnitude + 0.1f;
            Quaternion rot = Quaternion.LookRotation(mainRoute.Tangent(uMid), Vector3.up);

            var plankBuilder = new LowPolyMeshBuilder(rng.Next());
            plankBuilder.AddBox(Matrix4x4.TRS(new Vector3(0f, -0.2f, 0f), Quaternion.identity, Vector3.one), new Vector3(2.4f, 0.4f, plankLength), 0.02f);
            Mesh plankMesh = SaveAsset(plankBuilder.ToMesh("BridgePlank" + i), MeshDir + "/BridgePlank" + i + ".asset");

            var plankGo = new GameObject("BridgePlank" + i);
            plankGo.transform.SetParent(root, false);
            plankGo.transform.position = mainRoute.Point(uMid);
            plankGo.transform.rotation = rot;
            plankGo.AddComponent<MeshFilter>().sharedMesh = plankMesh;
            plankGo.AddComponent<MeshRenderer>().sharedMaterial = wood;

            var box = plankGo.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, -0.2f, 0f);
            box.size = new Vector3(2.4f, 0.4f, plankLength);

            var trap = plankGo.AddComponent<CollapsingPlank>();
            trap.size = new Vector3(2.4f, 2f, plankLength);
            trap.solid = box;
        }
    }
}
