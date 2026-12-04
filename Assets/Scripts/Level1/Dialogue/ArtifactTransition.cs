using UnityEngine;
using UnityEngine.SceneManagement;

// Переход к следующему уровню, который артефакт запускает после диалога.
public static class ArtifactTransition
{
    public const string NextLevelScene = "Level_2";

    public static void SendToNextLevel()
    {
        // Разблокируем уровень 2 в главном меню (ключ используется MainMenuUIController).
        if (MainMenuSettings.UnlockedLevel < 2)
        {
            PlayerPrefs.SetInt(MainMenuSettings.UnlockedLevelKey, 2);
            PlayerPrefs.Save();
        }

        if (Application.CanStreamedLevelBeLoaded(NextLevelScene))
        {
            Debug.Log("[Level1] Артефакт отправляет игрока на " + NextLevelScene + ".");
            PlayerHealth.Current?.Notice("Артефакт пробуждается...");
            SceneManager.LoadScene(NextLevelScene);
        }
        else
        {
            // Сцена не добавлена в Build Settings — сообщаем вместо падения.
            Debug.LogWarning("[Level1] Сцена '" + NextLevelScene + "' не найдена в Build Settings. Добавьте её: File > Build Settings > Add Open Scenes.");
            if (PlayerHealth.Current != null)
            {
                PlayerHealth.Current.Notice("Артефакт пробуждается... (уровень 2 ещё не добавлен в Build Settings)");
            }
        }
    }
}
