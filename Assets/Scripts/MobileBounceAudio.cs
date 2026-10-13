using UnityEngine;

[ExecuteAlways]
public class MobileBounceAudio : MonoBehaviour
{
    public enum SoundEffect
    {
        EggBounce,
        FireEggBounce,
        ThunderEggBounce,
        IronEggBounce,
        SnowEggBounce,
        SunEggBounce,
        BossArrive,
        Dig,
        Throw,
        FoxPop,
        FoxDead,
        HenDead,
        FoxAttack,
        HenHit,
        Click,
        ArtifactChoice,
        BoxCrash,
        Heal,
        GameOver
    }

    [Header("音乐：一一对应，可直接替换")]
    public AudioClip musicCombat;
    public AudioClip musicBoss;

    [Header("音效：鸡蛋")]
    public AudioClip sfxEggBounce;
    public AudioClip sfxFireEggBounce;
    public AudioClip sfxThunderEggBounce;
    public AudioClip sfxIronEggBounce;
    public AudioClip sfxSnowEggBounce;
    public AudioClip sfxSunEggBounce;

    [Header("音效：敌人和游戏事件")]
    public AudioClip sfxBossArrive;
    public AudioClip sfxDig;
    public AudioClip sfxThrow;
    public AudioClip sfxPop;
    public AudioClip sfxFoxDead;
    public AudioClip sfxHenDead;
    public AudioClip sfxFoxAttack;
    public AudioClip sfxHenHit;

    [Header("音效：UI和宝箱")]
    public AudioClip sfxClick;
    public AudioClip sfx3Choose1;
    public AudioClip sfxBoxCrash;
    public AudioClip sfxHeal;
    public AudioClip sfxGameOver;

    [Header("播放组件")]
    public AudioSource musicSource;
    public AudioSource sfxSource;
    [Range(0f, 1f)] public float musicVolume = 1f;
    [Range(0f, 1f)] public float sfxVolume = 1f;

    private void OnEnable()
    {
        EnsureSources();
    }

    public void Initialize()
    {
        EnsureSources();
    }

    public void PlayCombatMusic()
    {
        PlayMusic(musicCombat);
    }

    public void PlayBossMusic()
    {
        PlayMusic(musicBoss);
    }

    public void Play(SoundEffect effect)
    {
        AudioClip clip = GetClip(effect);
        if (clip != null && sfxSource != null)
            sfxSource.PlayOneShot(clip, sfxVolume);
    }

    private void PlayMusic(AudioClip clip)
    {
        if (clip == null || musicSource == null)
            return;
        if (musicSource.clip == clip && musicSource.isPlaying)
            return;
        musicSource.clip = clip;
        musicSource.loop = true;
        musicSource.volume = musicVolume;
        musicSource.Play();
    }

    private AudioClip GetClip(SoundEffect effect)
    {
        switch (effect)
        {
            case SoundEffect.EggBounce: return sfxEggBounce;
            case SoundEffect.FireEggBounce: return sfxFireEggBounce != null ? sfxFireEggBounce : sfxEggBounce;
            case SoundEffect.ThunderEggBounce: return sfxThunderEggBounce != null ? sfxThunderEggBounce : sfxEggBounce;
            case SoundEffect.IronEggBounce: return sfxIronEggBounce != null ? sfxIronEggBounce : sfxEggBounce;
            case SoundEffect.SnowEggBounce: return sfxSnowEggBounce != null ? sfxSnowEggBounce : sfxEggBounce;
            case SoundEffect.SunEggBounce: return sfxSunEggBounce != null ? sfxSunEggBounce : sfxEggBounce;
            case SoundEffect.BossArrive: return sfxBossArrive;
            case SoundEffect.Dig: return sfxDig;
            case SoundEffect.Throw: return sfxThrow;
            case SoundEffect.FoxPop: return sfxPop;
            case SoundEffect.FoxDead: return sfxFoxDead;
            case SoundEffect.HenDead: return sfxHenDead;
            case SoundEffect.FoxAttack: return sfxFoxAttack;
            case SoundEffect.HenHit: return sfxHenHit;
            case SoundEffect.Click: return sfxClick;
            case SoundEffect.ArtifactChoice: return sfx3Choose1;
            case SoundEffect.BoxCrash: return sfxBoxCrash;
            case SoundEffect.Heal: return sfxHeal;
            case SoundEffect.GameOver: return sfxGameOver;
            default: return null;
        }
    }

    private void EnsureSources()
    {
        if (musicSource == null)
        {
            Transform child = transform.Find("Music Source");
            GameObject sourceObject = child != null ? child.gameObject : new GameObject("Music Source");
            sourceObject.transform.SetParent(transform, false);
            musicSource = sourceObject.GetComponent<AudioSource>();
            if (musicSource == null)
                musicSource = sourceObject.AddComponent<AudioSource>();
        }
        if (sfxSource == null)
        {
            Transform child = transform.Find("SFX Source");
            GameObject sourceObject = child != null ? child.gameObject : new GameObject("SFX Source");
            sourceObject.transform.SetParent(transform, false);
            sfxSource = sourceObject.GetComponent<AudioSource>();
            if (sfxSource == null)
                sfxSource = sourceObject.AddComponent<AudioSource>();
        }

        musicSource.playOnAwake = false;
        musicSource.loop = true;
        musicSource.volume = musicVolume;
        sfxSource.playOnAwake = false;
        sfxSource.loop = false;
        sfxSource.volume = sfxVolume;
        sfxSource.ignoreListenerPause = true;
    }
}
