using System.Collections;
using UnityEngine;

/// <summary>
/// Музыка главного меню: зацикленный 2D-AudioSource.
/// Повесьте на любой объект в сцене MainMenu и назначьте клип в Inspector.
/// Если в сцене есть IntroCutscenePlayer — музыка заиграет только после кат-сцены.
/// </summary>
public class MenuMusicPlayer : MonoBehaviour
{
    [Header("Audio")]
    public AudioClip menuMusicClip;

    [Header("Volume")]
    public float volume = 0.5f;

    [Header("Задержка после кат-сцены (сек)")]
    public float delayAfterIntro = 0f;

    void Start()
    {
        AudioSource source = GetComponent<AudioSource>();
        if (source == null) source = gameObject.AddComponent<AudioSource>();

        source.clip = menuMusicClip;
        source.volume = volume;
        source.loop = true;
        source.spatialBlend = 0f;
        source.playOnAwake = false;

        if (menuMusicClip != null) StartCoroutine(PlayWhenReady(source));
    }

    IEnumerator PlayWhenReady(AudioSource source)
    {
        // Ждём, пока идёт кат-сцена перед меню (если она есть).
        while (IntroCutscenePlayer.IntroActive) yield return null;
        if (delayAfterIntro > 0f) yield return new WaitForSeconds(delayAfterIntro);
        source.Play();
    }
}
