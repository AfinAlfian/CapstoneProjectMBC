using System.Collections.Generic;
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
    public AudioClip menuBgm;
    public AudioClip gameBgm;
    public AudioClip bossBgm;
    public AudioClip bgmMusic;

    private readonly HashSet<EnemyHealth> activeBosses = new HashSet<EnemyHealth>();

    private void Awake()
    {
        if (instance == null)
            instance = this;

        if (bgmSource != null)
        {
            bgmSource.playOnAwake = false;
            bgmSource.loop = true;
            bgmSource.spatialBlend = 0f;
        }
    }

    private void OnEnable()
    {
        EnemyHealth.OnAnyEnemySpawned += HandleEnemySpawned;
        EnemyHealth.OnAnyEnemyDied += HandleEnemyDied;
    }

    private void OnDisable()
    {
        EnemyHealth.OnAnyEnemySpawned -= HandleEnemySpawned;
        EnemyHealth.OnAnyEnemyDied -= HandleEnemyDied;
        activeBosses.Clear();

        if (instance == this)
            instance = null;
    }

    private void Start()
    {
        if (FindFirstObjectByType<UIManager>() == null)
            PlayGameBGM();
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
        PlayBGM(gameBgm != null ? gameBgm : bgmMusic);
    }

    public void PlayMenuBGM()
    {
        PlayBGM(menuBgm);
    }

    public void PlayGameBGM()
    {
        PlayBGM(gameBgm);
    }

    public void PlayBossBGM()
    {
        PlayBGM(bossBgm);
    }

    private void PlayBGM(AudioClip clip)
    {
        if (bgmSource == null)
        {
            Debug.LogError("SoundManager requires a BGM AudioSource.", this);
            return;
        }

        if (clip == null)
        {
            Debug.LogError("The requested BGM clip is not assigned.", this);
            return;
        }

        if (bgmSource.clip == clip && bgmSource.isPlaying)
            return;

        bgmSource.clip = clip;
        bgmSource.Play();
    }

    private void HandleEnemySpawned(EnemyHealth enemy)
    {
        if (enemy == null || !enemy.isBoss || enemy.IsDead)
            return;

        activeBosses.Add(enemy);
        PlayBossBGM();
    }

    private void HandleEnemyDied(EnemyHealth enemy)
    {
        if (enemy == null || !enemy.isBoss)
            return;

        activeBosses.Remove(enemy);
        if (activeBosses.Count == 0)
            PlayGameBGM();
    }

    public void StopBGM()
    {
        if (bgmSource != null)
            bgmSource.Stop();
    }
}