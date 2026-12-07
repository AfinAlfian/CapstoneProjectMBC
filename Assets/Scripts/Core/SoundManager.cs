using UnityEngine;

public class SoundManager : MonoBehaviour
{
    public static SoundManager instance;

    [Header("SFX")]
    public AudioSource sfxSource;
    public AudioClip coinSound;
    public AudioClip hitSound;

    [Header("BGM")]
    public AudioSource bgmSource;
    public AudioClip bgmMusic;

    void Awake()
    {
        if (instance == null)
            instance = this;
    }

    void Start()
    {
        PlayBGM();
    }

    public void PlaySound(AudioClip clip)
    {
        if (clip != null && sfxSource != null)
        {
            sfxSource.PlayOneShot(clip);
        }
    }
    public void PlayBGM()
    {
        if (bgmSource != null && bgmMusic != null)
        {
            bgmSource.clip = bgmMusic;
            bgmSource.loop = true;
            bgmSource.Play();
        }
    }

    public void StopBGM()
    {
        if (bgmSource != null)
            bgmSource.Stop();
    }
}