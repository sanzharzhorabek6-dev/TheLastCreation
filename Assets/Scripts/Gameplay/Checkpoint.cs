using UnityEngine;

// Чекпоинт: при первом входе игрока становится точкой возрождения.
public sealed class Checkpoint : MonoBehaviour
{
    public Vector3 zoneSize = new Vector3(4f, 3f, 4f);

    bool activated;

    void Update()
    {
        if (activated) return;
        PlayerHealth player = PlayerHealth.Current;
        if (player == null) return;
        if (!LevelZones.InBox(transform, player.transform.position, zoneSize)) return;

        activated = true;
        player.SetCheckpoint(transform.position, transform.eulerAngles.y);
    }
}
