using System.Collections.Generic;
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

    [Header("音效低延迟 不修改原始素材")]
    [InspectorName("预热音效")]
    public bool warmUpSoundEffects = true;
    [InspectorName("跳过音效开头静音")]
    public bool skipLeadingSilence = true;
    [InspectorName("静音判定阈值 dB")]
    [Range(-80f, -20f)] public float silenceThresholdDb = -50f;
    [InspectorName("最多跳过片头秒数")]
    [Min(0f)] public float maximumSilenceTrim = 1f;
    private readonly Dictionary<AudioClip, AudioClip> preparedEffects = new Dictionary<AudioClip, AudioClip>();
    private readonly List<AudioClip> ownedPreparedClips = new List<AudioClip>();

    private void OnEnable()
    {
        EnsureSources();
        if (Application.isPlaying && warmUpSoundEffects) PrepareSoundEffects();
    }

    public void Initialize()
    {
        EnsureSources();
        if (Application.isPlaying && warmUpSoundEffects) PrepareSoundEffects();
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
            sfxSource.PlayOneShot(skipLeadingSilence ? PrepareEffect(clip) : clip, sfxVolume);
    }

    private void PrepareSoundEffects()
    {
        foreach (SoundEffect effect in System.Enum.GetValues(typeof(SoundEffect)))
        {
            AudioClip clip = GetClip(effect);
            if (clip != null) PrepareEffect(clip);
        }
    }

    private AudioClip PrepareEffect(AudioClip clip)
    {
        if (preparedEffects.TryGetValue(clip, out AudioClip prepared) && prepared != null) return prepared;
        if (clip.loadState == AudioDataLoadState.Unloaded) clip.LoadAudioData();
        if (clip.loadState != AudioDataLoadState.Loaded) return clip;
        if (!skipLeadingSilence || maximumSilenceTrim <= 0f || clip.loadType == AudioClipLoadType.Streaming) return clip;

        float[] samples = new float[clip.samples * clip.channels];
        if (!clip.GetData(samples, 0)) return clip;
        int firstFrame = 0;
        int limit = Mathf.Min(clip.samples, Mathf.CeilToInt(maximumSilenceTrim * clip.frequency));
        float threshold = Mathf.Pow(10f, silenceThresholdDb / 20f);
        bool found = false;
        for (int frame = 0; frame < limit && !found; frame++)
            for (int channel = 0; channel < clip.channels; channel++)
                if (Mathf.Abs(samples[frame * clip.channels + channel]) >= threshold)
                {
                    firstFrame = frame;
                    found = true;
                    break;
                }
        // Do not cut a silent/quiet intro unless an actual onset was found within the limit.
        // Keep 2 ms ahead of the onset to avoid cutting the transient or introducing a click.
        firstFrame = found ? Mathf.Max(0, firstFrame - Mathf.CeilToInt(clip.frequency * 0.002f)) : 0;
        if (firstFrame > 0)
        {
            int frames = clip.samples - firstFrame;
            float[] trimmed = new float[frames * clip.channels];
            System.Array.Copy(samples, firstFrame * clip.channels, trimmed, 0, trimmed.Length);
            prepared = AudioClip.Create(clip.name + " (Low Latency)", frames, clip.channels, clip.frequency, false);
            if (prepared.SetData(trimmed, 0)) ownedPreparedClips.Add(prepared);
            else { Destroy(prepared); prepared = clip; }
        }
        else prepared = clip;
        preparedEffects[clip] = prepared;
        return prepared;
    }

    private void OnDestroy()
    {
        foreach (AudioClip clip in ownedPreparedClips)
            if (clip != null) Destroy(clip);
        ownedPreparedClips.Clear();
        preparedEffects.Clear();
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
        sfxSource.spatialBlend = 0f;
        sfxSource.dopplerLevel = 0f;
        sfxSource.priority = 32;
    }
}
