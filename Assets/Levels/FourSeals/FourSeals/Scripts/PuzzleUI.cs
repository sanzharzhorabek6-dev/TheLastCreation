using UnityEngine;
using UnityEngine.UI;

namespace FourSeals
{
    /// <summary>Кнопка "ПРОВЕРИТЬ" и подсказка на экране.</summary>
    public class PuzzleUI : MonoBehaviour
    {
        public PuzzleManager puzzle;
        public Button checkButton;
        public Text hintText;
        public string solvedMessage = "Печати пробудились. Путь открыт.";

        void Start()
        {
            if (checkButton != null && puzzle != null) checkButton.onClick.AddListener(puzzle.OnCheckPressed);
        }

        void Update()
        {
            if (puzzle != null && puzzle.IsSolved && checkButton != null && checkButton.interactable)
            {
                checkButton.interactable = false;
                if (hintText != null) hintText.text = solvedMessage;
            }
        }
    }
}
