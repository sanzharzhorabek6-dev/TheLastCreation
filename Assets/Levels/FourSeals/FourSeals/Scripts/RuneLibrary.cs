using UnityEngine;

namespace FourSeals
{
    /// <summary>Картинки рун по идентификатору. Чтобы заменить заглушки, подставьте свои спрайты в этот ассет.</summary>
    [CreateAssetMenu(menuName = "FourSeals/Rune Library")]
    public class RuneLibrary : ScriptableObject
    {
        public Sprite[] sprites = new Sprite[RuneNames.Count];

        public Sprite Get(RuneId id)
        {
            int i = (int)id;
            return (sprites != null && i >= 0 && i < sprites.Length) ? sprites[i] : null;
        }
    }
}
