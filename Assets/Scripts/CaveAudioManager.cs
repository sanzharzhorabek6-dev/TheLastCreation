using UnityEngine;

/// <summary>
/// Аудио пещеры: два зацикленных 2D-источника — эмбиент и музыка.
/// Повесьте на любой объект в сцене пещеры и назначьте клипы в Inspector.
/// </summary>
public class CaveAudioManager : MonoBehaviour
{
    [Header("Audio")]
    public AudioClip caveAmbientClip;
    public AudioClip caveMusicClip;

    [Header("Volume")]
    public float ambientVolume = 0.45f;
    public float musicVolume = 0.25f;

    void Start()
    {
        // Эмбиент пещеры.
        AudioSource ambient = gameObject.AddComponent<AudioSource>();
        ambient.clip = caveAmbientClip;
        ambient.volume = ambientVolume;
        ambient.loop = true;
        ambient.spatialBlend = 0f;
        ambient.playOnAwake = false;

        // Музыка пещеры.
        AudioSource music = gameObject.AddComponent<AudioSource>();
        music.clip = caveMusicClip;
        music.volume = musicVolume;
        music.loop = true;
        music.spatialBlend = 0f;
        music.playOnAwake = false;

        if (caveAmbientClip != null) ambient.Play();
        if (caveMusicClip != null) music.Play();
    }
}
