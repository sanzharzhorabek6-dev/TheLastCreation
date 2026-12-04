namespace FourSeals
{
    /// <summary>Стабильные идентификаторы рун. Числа не меняйте - они сохраняются в ассетах.</summary>
    public enum RuneId
    {
        Sun = 0, Moon = 1, Star = 2, Mountain = 3,
        River = 4, Eye = 5, Tree = 6, Gate = 7
    }

    public static class RuneNames
    {
        public const int Count = 8;

        public static string Ru(RuneId id)
        {
            switch (id)
            {
                case RuneId.Sun: return "Солнце";
                case RuneId.Moon: return "Луна";
                case RuneId.Star: return "Звезда";
                case RuneId.Mountain: return "Гора";
                case RuneId.River: return "Река";
                case RuneId.Eye: return "Око";
                case RuneId.Tree: return "Древо";
                case RuneId.Gate: return "Врата";
                default: return id.ToString();
            }
        }
    }
}
