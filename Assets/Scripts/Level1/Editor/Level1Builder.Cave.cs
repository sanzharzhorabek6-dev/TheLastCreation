using System.Collections.Generic;
using UnityEngine;

// Пещера: неровные трубы вдоль путей (основного и ветки), декор, колонны, кристаллы,
// факелы на стенах и холодный свет в больших гротах.
public static partial class Level1Builder
{
    const int RingSegments = 20;
    const float SampleStep = 0.1f;

    static void BuildCave(Transform root)
    {
        var mainSamples = new TubeSamples(mainRoute, 0.25f);
        var branchSamples = new TubeSamples(branchRoute, 0.25f);
        var loopSamples = new TubeSamples(loopRoute, 0.25f);
        BuildTunnel(root, "CaveTunnel", mainRoute, ChasmFrom, ChasmTo, true, true, new[] { branchSamples, loopSamples });
        BuildTunnel(root, "BranchCavern", branchRoute, -1f, -1f, false, false, new[] { mainSamples, loopSamples });
        BuildTunnel(root, "LoopPassage", loopRoute, -1f, -1f, false, false, new[] { mainSamples, branchSamples });

        BuildDecor(root, mainRoute, "Main", 3.5f, 5.5f, 1.3f, 34, false);
        BuildDecor(root, branchRoute, "Branch", -1f, -1f, 1.5f, 80, true);
        BuildDecor(root, loopRoute, "Loop", -1f, -1f, 1.3f, 30, false);
        BuildCavernPillars(root);
        BuildProps(root, mainRoute, "Main", 3.5f, 5.5f, 16);
        BuildProps(root, branchRoute, "Branch", -1f, -1f, 26);
        BuildProps(root, loopRoute, "Loop", -1f, -1f, 12);
        BuildTorches(root, mainRoute, 12, "Main", true);
        BuildTorches(root, branchRoute, 14, "Branch", false);
        BuildTorches(root, loopRoute, 8, "Loop", false);
        BuildColdLights(root);
    }

    // Труба вдоль пути. chasmFrom/chasmTo — участок без пола. Концы без крышек — там ветка
    // соединяется с основным путём.
    // others — трубы, с которыми путь соединяется: их внутренность в местах стыка не строится,
    // поэтому проход открыт и поверхности не пересекаются.
    static GameObject BuildTunnel(Transform root, string name, CaveSpline route, float chasmFrom, float chasmTo, bool capStart, bool capEnd, TubeSamples[] others)
    {
        var tunnel = new LowPolyMeshBuilder(name.GetHashCode() & 0x7fffffff);
        int sections = Mathf.RoundToInt(route.MaxU / SampleStep) + 1;
        var rings = new Vector3[sections][];
        var us = new float[sections];

        for (int k = 0; k < sections; k++)
        {
            float u = Mathf.Min(k * SampleStep, route.MaxU);
            us[k] = u;
            float hw = route.HalfWidth(u);
            float ch = route.Ceiling(u);
            Vector3 center = route.Point(u);
            Vector3 right = route.Right(u);

            rings[k] = new Vector3[RingSegments];
            for (int j = 0; j < RingSegments; j++)
            {
                float theta = j * Mathf.PI * 2f / RingSegments;
                float cs = Mathf.Cos(theta);
                float sn = Mathf.Sin(theta);
                float nx = 1f + Range(-0.12f, 0.12f);
                float ny = 1f + Range(-0.12f, 0.12f);
                float x = hw * CaveSpline.Sgn(cs) * Mathf.Pow(Mathf.Abs(cs), 0.6f) * nx;
                float y = sn >= 0f ? ch * Mathf.Pow(sn, 0.5f) * ny : FloorHeight(u, j);
                rings[k][j] = center + right * x + Vector3.up * y;
            }
        }

        for (int k = 0; k < sections - 1; k++)
        {
            float uMid = (us[k] + us[k + 1]) * 0.5f;
            bool chasm = chasmTo > 0f && uMid > chasmFrom && uMid < chasmTo;
            Vector3 axis = route.Point(uMid) + Vector3.up * (route.Ceiling(uMid) * 0.5f);
            for (int j = 0; j < RingSegments; j++)
            {
                int j1 = (j + 1) % RingSegments;
                if (chasm && IsFloor(j) && IsFloor(j1)) continue;
                Vector3 centroid = (rings[k][j] + rings[k][j1] + rings[k + 1][j1] + rings[k + 1][j]) * 0.25f;
                if (TubeSamples.InsideAny(centroid, others)) continue;
                tunnel.AddQuadToward(rings[k][j], rings[k][j1], rings[k + 1][j1], rings[k + 1][j], axis);
            }
        }

        int last = sections - 1;
        for (int j = 0; j < RingSegments; j++)
        {
            int j1 = (j + 1) % RingSegments;
            if (capStart)
            {
                Vector3 c0 = route.Point(0f);
                tunnel.AddTriangleToward(c0, rings[0][j], rings[0][j1], c0 + route.Tangent(0f) * 1.5f);
            }
            if (capEnd)
            {
                Vector3 c1 = route.Point(route.MaxU);
                tunnel.AddTriangleToward(c1, rings[last][j], rings[last][j1], c1 - route.Tangent(route.MaxU) * 1.5f);
            }
        }

        return Emit(root, name, tunnel, stone, true);
    }

    // Неровный пол: плавные холмы вдоль пути и мелкие выбоины. Амплитуда ограничена,
    // чтобы персонаж мог подниматься по ступеням.
    static float FloorHeight(float u, int j)
    {
        float a = j * 1.3f;
        return 0.16f * Mathf.Sin(u * 1.7f + a) + 0.08f * Mathf.Sin(u * 3.1f - a * 0.6f) + Range(-0.04f, 0.04f);
    }

    // Пропсы на полу: светящиеся грибы и обломки колонн.
    static void BuildProps(Transform root, CaveSpline route, string tag, float crawlFrom, float crawlTo, int count)
    {
        var mushrooms = new LowPolyMeshBuilder(rng.Next());
        var ruins = new LowPolyMeshBuilder(rng.Next());
        float maxU = route.MaxU - 0.4f;

        for (int i = 0; i < count; i++)
        {
            float u = Range(0.5f, maxU);
            if (IsNearChasm(u, 0.6f) && tag == "Main") continue;
            if (IsInRange(u, crawlFrom, crawlTo)) continue;
            Vector3 c = route.Point(u);
            Vector3 right = route.Right(u);
            float hw = route.HalfWidth(u);
            float side = rng.NextDouble() < 0.5 ? -1f : 1f;
            Vector3 pos = c + right * side * Range(0.6f, 0.9f) * hw;

            if (i % 3 == 0)
            {
                float h = Range(1.5f, 3f);
                ruins.AddLathe(LowPolyMeshGenerator.Place(pos, Vector3.zero), new[]
                {
                    new Vector2(0.95f, 0f),
                    new Vector2(0.8f, h * 0.5f),
                    new Vector2(0.7f, h * 0.9f),
                    new Vector2(0.45f, h),
                    new Vector2(0f, h * 1.05f)
                }, 8, 0.18f, true, false);
            }
            else
            {
                float s = Range(0.7f, 1.4f);
                mushrooms.AddLathe(LowPolyMeshGenerator.Place(pos, Vector3.zero), new[]
                {
                    new Vector2(0.1f * s, 0f),
                    new Vector2(0.07f * s, 0.5f * s),
                    new Vector2(0.06f * s, 0.6f * s)
                }, 6, 0.1f, true, false);
                mushrooms.AddLathe(LowPolyMeshGenerator.Place(pos + Vector3.up * 0.55f * s, Vector3.zero), new[]
                {
                    new Vector2(0.04f * s, 0f),
                    new Vector2(0.32f * s, 0.06f * s),
                    new Vector2(0.36f * s, 0.14f * s),
                    new Vector2(0f, 0.22f * s)
                }, 8, 0.1f, true, false);
            }
        }

        Emit(root, "Mushrooms_" + tag, mushrooms, mushroomMat, false);
        Emit(root, "Ruins_" + tag, ruins, pillarMat, true);
    }

    static bool IsFloor(int j)
    {
        return Mathf.Sin(j * Mathf.PI * 2f / RingSegments) < 0f;
    }

    // Декор вдоль пути: камни у стен, сталагмиты, сталактиты под сводом.
    // Сталактиты и сталагмиты не ставятся рядом с ловушками (trapU) и в низком проходе.
    static void BuildDecor(Transform root, CaveSpline route, string tag, float crawlFrom, float crawlTo, float scale, int count, bool openCavern)
    {
        var rocks = new LowPolyMeshBuilder(rng.Next());
        var formations = new LowPolyMeshBuilder(rng.Next());
        float maxU = route.MaxU - 0.4f;

        for (int i = 0; i < count; i++)
        {
            float u = Range(0.3f, maxU);
            if (IsNearChasm(u, 0.3f) || IsInRange(u, crawlFrom, crawlTo)) continue;
            Vector3 c = route.Point(u);
            Vector3 right = route.Right(u);
            float hw = route.HalfWidth(u);
            float side = rng.NextDouble() < 0.5 ? -1f : 1f;

            Vector3 pos = c + right * side * Range(0.72f, 0.95f) * hw;
            Vector3 size = new Vector3(Range(0.5f, 1.1f), Range(0.3f, 0.7f), Range(0.5f, 1.1f)) * Range(0.6f, 1.4f) * scale;
            pos.y -= size.y * 0.2f;
            Vector3 euler = new Vector3(Range(-12f, 12f), Range(0f, 360f), Range(-12f, 12f));
            rocks.AddRock(LowPolyMeshGenerator.Place(pos, euler, size), 0.22f);

            bool onMain = !openCavern;
            if (i % 2 == 0 && !(onMain && IsNearTrap(u, 0.8f)))
            {
                float h = Range(0.7f, 1.6f) * scale * (openCavern ? 1.8f : 1f);
                Vector3 p = c + right * side * Range(0.75f, 0.98f) * hw;
                formations.AddLathe(LowPolyMeshGenerator.Place(p, Vector3.zero), new[]
                {
                    new Vector2(0.45f * h, 0f),
                    new Vector2(0.3f * h, 0.8f * h),
                    new Vector2(0.12f * h, 1.6f * h),
                    new Vector2(0f, 2.1f * h)
                }, 7, 0.15f, true, false);
            }

            if (i % 3 == 0 && !(onMain && IsNearTrap(u, 0.8f)) && route.Ceiling(u) >= 3f)
            {
                Vector3 p = c + right * Range(-0.5f, 0.5f) * hw + Vector3.up * (route.Ceiling(u) - 0.1f);
                float len = Range(0.9f, 2.4f) * scale;
                formations.AddLathe(LowPolyMeshGenerator.Place(p, Vector3.zero), new[]
                {
                    new Vector2(0.5f, 0f),
                    new Vector2(0.35f, -len * 0.5f),
                    new Vector2(0.1f, -len * 0.9f),
                    new Vector2(0f, -len)
                }, 7, 0.15f, true, false);
            }
        }

        Emit(root, "Rocks_" + tag, rocks, rockWarm, true);
        Emit(root, "Formations_" + tag, formations, rockWarm, true);
    }

    static void BuildCavernPillars(Transform root)
    {
        var pillars = new LowPolyMeshBuilder(rng.Next());
        foreach (float u in new[] { 1.5f, 2.0f, 2.5f })
        {
            Vector3 c = branchRoute.Point(u);
            Vector3 right = branchRoute.Right(u);
            float hw = branchRoute.HalfWidth(u);
            float h = branchRoute.Ceiling(u) - 0.1f;
            foreach (float side in new[] { -1f, 1f })
            {
                Vector3 pos = c + right * side * hw * 0.6f;
                pillars.AddLathe(LowPolyMeshGenerator.Place(pos, Vector3.zero), new[]
                {
                    new Vector2(1.6f, 0f),
                    new Vector2(1.3f, h * 0.25f),
                    new Vector2(1.0f, h * 0.55f),
                    new Vector2(1.4f, h * 0.8f),
                    new Vector2(1.1f, h)
                }, 10, 0.12f, true, true);
            }
        }
        Emit(root, "CavernPillars", pillars, rockWarm, true);

        var crystals = new LowPolyMeshBuilder(rng.Next());
        LowPolyMeshGenerator.AddCrystalCluster(crystals, branchRoute.Point(2.4f) + branchRoute.Right(2.4f) * -9f, 1.6f);
        LowPolyMeshGenerator.AddCrystalCluster(crystals, branchRoute.Point(1.0f) + branchRoute.Right(1.0f) * 6f, 1.3f);
        LowPolyMeshGenerator.AddCrystalCluster(crystals, mainRoute.Point(12.4f) + mainRoute.Right(12.4f) * -4.6f, 1.0f);
        Emit(root, "CaveCrystals", crystals, artifactMat, false);
    }

    // Холодный голубой и зелёный свет в больших пространствах: контраст с тёплыми факелами.
    static void BuildColdLights(Transform root)
    {
        var spots = new[]
        {
            branchRoute.Point(2.0f) + Vector3.up * 6f,
            branchRoute.Point(1.2f) + branchRoute.Right(1.2f) * 5f + Vector3.up * 4f,
            branchRoute.Point(2.8f) + branchRoute.Right(2.8f) * -6f + Vector3.up * 5f,
            mainRoute.Point(12.4f) + Vector3.up * 3f
        };
        var colors = new[] { new Color(0.3f, 0.8f, 1f), new Color(0.35f, 1f, 0.8f), new Color(0.3f, 0.6f, 1f), new Color(0.4f, 0.9f, 1f) };
        for (int i = 0; i < spots.Length; i++)
        {
            var light = new GameObject("ColdLight").AddComponent<Light>();
            light.transform.SetParent(root, false);
            light.transform.position = spots[i];
            light.type = LightType.Point;
            light.color = colors[i];
            light.intensity = 1.6f;
            light.range = 16f;
            light.shadows = LightShadows.None;
        }
    }

    // Факелы на стенах в случайных местах пути.
    static void BuildTorches(Transform root, CaveSpline route, int count, string tag, bool avoidChasm)
    {
        var iron2 = new LowPolyMeshBuilder(rng.Next());
        for (int i = 0; i < count; i++)
        {
            float u = Range(0.5f, route.MaxU - 0.8f);
            if (avoidChasm && IsNearChasm(u, 0.6f)) continue;
            if (IsInRange(u, 3.5f, 5.5f) && avoidChasm) continue;
            float side = i % 2 == 0 ? 0.45f : Mathf.PI - 0.45f;
            Vector3 bowl = route.CrossSection(u, side);
            LowPolyMeshGenerator.AddTorch(iron2, bowl);

            var light = new GameObject("Torch_" + tag).AddComponent<Light>();
            light.transform.SetParent(root, false);
            light.transform.position = bowl + Vector3.up * 0.7f;
            light.type = LightType.Point;
            light.color = new Color(1f, 0.56f, 0.22f);
            light.intensity = 2.2f;
            light.range = 9f;
            light.shadows = LightShadows.None;
            light.gameObject.AddComponent<FlickeringLight>();
        }
        Emit(root, "TorchBowls_" + tag, iron2, iron, false);
    }

    static bool IsNearChasm(float u, float margin)
    {
        return u > ChasmFrom - margin && u < ChasmTo + margin;
    }

    static bool IsInRange(float u, float from, float to)
    {
        return from >= 0f && u > from && u < to;
    }

    static bool IsNearTrap(float u, float radius)
    {
        if (trapU == null) return false;
        foreach (float t in trapU)
        {
            if (Mathf.Abs(t - u) < radius) return true;
        }
        return false;
    }
}
