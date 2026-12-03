using UnityEngine;

// Переход к следующему уровню, который артефакт запускает после диалога.
// Пока заглушка: второй уровень ещё не создан, поэтому только сообщение игроку.
public static class ArtifactTransition
{
    public const string NextLevelScene = "Level_2";

    public static void SendToNextLevel()
    {
        Debug.Log("[Level1] Артефакт отправляет игрока на " + NextLevelScene + " (уровень ещё не создан).");
        if (PlayerHealth.Current != null)
        {
            PlayerHealth.Current.Notice("Артефакт пробуждается... (уровень 2 — в разработке)");
        }
    }
}
