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
        GameOver,
        SunLaser,
        SplitEggSplit,
        ThunderChain,
        BabyEggBounce
    }

    [Header("音乐：一一对应，可直接替换")]
    public AudioClip musicCombat;
    public AudioClip musicBoss;

    [Header("音效：鸡蛋")]
    public AudioClip sfxEggBounce;
    [InspectorName("火焰蛋撞击音效")] public AudioClip sfxFireEggBounce;
    public AudioClip sfxThunderEggBounce;
    [InspectorName("铁蛋穿透音效")] public AudioClip sfxIronEggBounce;
    [InspectorName("雪球蛋撞击音效")] public AudioClip sfxSnowEggBounce;
    [InspectorName("分裂蛋分裂音效")]
    public AudioClip sfxSplitEggSplit;
    [InspectorName("闪电连锁分裂音效")]
    public AudioClip sfxThunderChain;
    [InspectorName("宝宝蛋撞击音效")]
    public AudioClip sfxBabyEggBounce;
    public AudioClip sfxSunEggBounce;
    [InspectorName("太阳蛋激光发射音效")]
    [Tooltip("仅在太阳蛋成功触发激光时播放一次。未指定时使用 Sfx Sun Egg Bounce；两个槽位都为空则不播放。")]
    public AudioClip sfxSunLaser;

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
            case SoundEffect.SunLaser: return sfxSunLaser != null ? sfxSunLaser : sfxSunEggBounce;
            case SoundEffect.SplitEggSplit: return sfxSplitEggSplit;
            case SoundEffect.ThunderChain: return sfxThunderChain != null ? sfxThunderChain : sfxThunderEggBounce;
            case SoundEffect.BabyEggBounce: return sfxBabyEggBounce != null ? sfxBabyEggBounce : sfxEggBounce;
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
