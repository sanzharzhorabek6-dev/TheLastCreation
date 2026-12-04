using System;
using UnityEngine;

namespace FourSeals
{
    [Serializable]
    public class RingLayout
    {
        [Tooltip("8 рун по слотам 0..7 (слот 0 стоит под маркером при startStep = 0). Каждая руна ровно один раз.")]
        public RuneId[] runes = new RuneId[RuneNames.Count];

        [Tooltip("Начальный поворот кольца в шагах по 45 градусов (против часовой стрелки).")]
        public int startStep = 0;
    }

    /// <summary>Правильная комбинация и начальная расстановка рун. Настраивается в Inspector.</summary>
    [CreateAssetMenu(menuName = "FourSeals/Puzzle Config")]
    public class PuzzleConfig : ScriptableObject
    {
        [Tooltip("Правильная последовательность: внешнее, второе, третье, внутреннее кольцо.")]
        public RuneId[] solution = { RuneId.Sun, RuneId.Mountain, RuneId.Star, RuneId.Moon };

        [Tooltip("Раскладка рун для 4 колец: внешнее, второе, третье, внутреннее.")]
        public RingLayout[] rings = new RingLayout[4];

        public bool Validate(out string error)
        {
            error = null;
            if (solution == null || solution.Length != 4) { error = "PuzzleConfig: solution должен содержать 4 руны."; return false; }
            if (rings == null || rings.Length != 4) { error = "PuzzleConfig: нужно ровно 4 кольца."; return false; }
            for (int r = 0; r < 4; r++)
            {
                var layout = rings[r];
                if (layout == null || layout.runes == null || layout.runes.Length != RuneNames.Count)
                { error = "PuzzleConfig: у кольца " + r + " должно быть 8 рун."; return false; }
                bool[] seen = new bool[RuneNames.Count];
                foreach (var id in layout.runes)
                {
                    int i = (int)id;
                    if (i < 0 || i >= RuneNames.Count || seen[i])
                    { error = "PuzzleConfig: в кольце " + r + " руны должны быть уникальными (все 8 по одному разу)."; return false; }
                    seen[i] = true;
                }
            }
            return true;
        }
    }
}
