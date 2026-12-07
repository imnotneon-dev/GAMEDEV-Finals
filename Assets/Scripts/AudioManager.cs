using System.Collections.Generic;
using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Background Music (Drag Your AudioClips Here)")]
    public AudioClip mainMenuMusic;
    public AudioClip gameplayMusic;

    [Header("Volume Levels")]
    [Range(0f, 1f)] public float musicVolume = 0.75f;
    [Range(0f, 1f)] public float sfxVolume = 0.85f;

    [Header("Optional UI & Sound Effect AudioClip Overrides")]
    public AudioClip buttonHoverClip;
    public AudioClip buttonClickClip;
    public AudioClip gulpStartClip;
    public AudioClip gulpSwallowClip;
    public AudioClip zapBlinkClip;
    public AudioClip zapChainClip;
    public AudioClip popArmClip;
    public AudioClip popMinePlantClip;
    public AudioClip popVortexBlastClip;
    public AudioClip cellShockUltClip;
    public AudioClip bumpClip;
    public AudioClip pathogenFallClip;
    public AudioClip waveStartClip;
    public AudioClip skillUpgradeClip;
    public AudioClip gameOverClip;

    private AudioSource sfxSource;
    private AudioSource musicSource;
    private readonly Dictionary<string, AudioClip> synthCache = new Dictionary<string, AudioClip>();
    private float lastHoverSoundTime = -10f;
    private float lastFallSoundTime = -10f;
    private float lastBumpSoundTime = -10f;

    private const int SampleRate = 44100;

    private void Awake()
    {
        Instance = this;

        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.playOnAwake = false;
        sfxSource.spatialBlend = 0f;

        musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.playOnAwake = false;
        musicSource.loop = true;
        musicSource.spatialBlend = 0f;
        musicSource.volume = musicVolume;
    }

    private void Start()
    {
        EnsureFallPitAudioHooked();
    }

    private void EnsureFallPitAudioHooked()
    {
        GameObject fallPit = GameObject.Find("FallPit");
        if (fallPit == null)
        {
            try { fallPit = GameObject.FindWithTag("FallPit"); }
            catch { /* Ignore if tag isn't registered */ }
        }

        if (fallPit != null && fallPit.GetComponent<FallPitAudio>() == null)
        {
            fallPit.AddComponent<FallPitAudio>();
        }
    }

    // =========================================================
    // BACKGROUND MUSIC & VOLUME CONTROLS
    // =========================================================

    public void PlayMainMenuMusic() => SwitchMusic(mainMenuMusic);
    public void PlayGameplayMusic() => SwitchMusic(gameplayMusic);

    public void StopMusic()
    {
        if (musicSource != null)
            musicSource.Stop();
    }

    public void SetMusicVolume(float normalizedVolume)
    {
        musicVolume = Mathf.Clamp01(normalizedVolume);
        if (musicSource != null)
            musicSource.volume = musicVolume;
    }

    public void SetSfxVolume(float normalizedVolume)
    {
        sfxVolume = Mathf.Clamp01(normalizedVolume);
    }

    private void SwitchMusic(AudioClip targetClip)
    {
        if (musicSource == null) return;

        if (targetClip == null)
        {
            musicSource.Stop();
            musicSource.clip = null;
            return;
        }

        if (musicSource.clip == targetClip && musicSource.isPlaying)
        {
            musicSource.volume = musicVolume;
            return;
        }

        musicSource.clip = targetClip;
        musicSource.loop = true;
        musicSource.volume = musicVolume;
        musicSource.Play();
    }

    // =========================================================
    // UI MICRO-DROPLET HOVER & CLICK SFX
    // =========================================================

    public void PlayButtonHover()
    {
        if (Time.unscaledTime - lastHoverSoundTime < 0.045f)
            return;

        lastHoverSoundTime = Time.unscaledTime;
        PlaySfx(buttonHoverClip, "bio_hover", 0.34f, 0.04f, () =>
            CreateBubbleClusterClip("bio_hover", 0.045f, 0.55f,
                new BubbleSpec(0f, 880f, 1340f, 0.042f, 1.0f)));
    }

    public void PlayButtonClick()
    {
        PlaySfx(buttonClickClip, "bio_click", 0.58f, 0.03f, () =>
            CreateBubbleClusterClip("bio_click", 0.085f, 0.70f,
                new BubbleSpec(0f, 640f, 1080f, 0.055f, 0.85f),
                new BubbleSpec(0.022f, 960f, 1520f, 0.055f, 0.65f)));
    }

    // =========================================================
    // ORGANIC CELLULAR & MOLECULAR SKILL SFX
    // =========================================================

    public void PlayGulpStart()
    {
        PlaySfx(gulpStartClip, "bio_gulp_start", 0.85f, 0.03f, () =>
            CreateMembraneSwellClip("bio_gulp_start", 0.28f, 0.78f));
    }

    public void PlayGulpSwallow()
    {
        PlaySfx(gulpSwallowClip, "bio_gulp_swallow", 0.90f, 0.06f, () =>
            CreateBubbleClusterClip("bio_gulp_swallow", 0.16f, 0.85f,
                new BubbleSpec(0f, 310f, 790f, 0.075f, 1.0f),
                new BubbleSpec(0.042f, 490f, 1140f, 0.085f, 0.75f),
                new BubbleSpec(0.082f, 680f, 1420f, 0.065f, 0.45f)));
    }

    public void PlayZapBlink()
    {
        PlaySfx(zapBlinkClip, "bio_zap_blink", 0.82f, 0.04f, () =>
            CreateIonSnapClip("bio_zap_blink", 0.20f, 0.75f, isChain: false));
    }

    public void PlayZapChain()
    {
        PlaySfx(zapChainClip, "bio_zap_chain", 0.82f, 0.05f, () =>
            CreateIonSnapClip("bio_zap_chain", 0.24f, 0.78f, isChain: true));
    }

    public void PlayPopArm()
    {
        PlaySfx(popArmClip, "bio_pop_arm", 0.68f, 0.02f, () =>
            CreateMolecularChimeClip("bio_pop_arm", 0.14f, 0.68f, 740f, 1110f));
    }

    public void PlayPopMinePlant()
    {
        PlaySfx(popMinePlantClip, "bio_pop_mine", 0.80f, 0.04f, () =>
            CreateCellBubbleBumpClip("bio_pop_mine", 0.14f, 0.82f, baseFreq: 240f, riseFreq: 510f));
    }

    public void PlayPopVortexBlast()
    {
        PlaySfx(popVortexBlastClip, "bio_pop_blast", 0.95f, 0.03f, () =>
            CreateVortexPopBlastClip("bio_pop_blast", 0.36f, 0.88f));
    }

    public void PlayCellShockUlt()
    {
        PlaySfx(cellShockUltClip, "bio_cell_shock_ult", 1.0f, 0.01f, () =>
            CreateCellShockNovaClip("bio_cell_shock_ult", 0.62f, 0.94f));
    }

    public void PlayBump(float impactSpeed = 5f)
    {
        if (Time.time - lastBumpSoundTime < 0.045f)
            return;

        lastBumpSoundTime = Time.time;

        float speedNorm = Mathf.Clamp01(impactSpeed / 12f);
        float volScale = Mathf.Lerp(0.42f, 0.92f, speedNorm);
        float basePitch = Mathf.Lerp(0.92f, 1.15f, speedNorm);

        PlaySfxWithBasePitch(bumpClip, "bio_juicy_cell_bump_v3", volScale, basePitch, 0.05f, () =>
            CreateJuicyCellCollisionClip("bio_juicy_cell_bump_v3", 0.115f, 0.88f));
    }

    public void PlayPathogenFall()
    {
        if (Time.time - lastFallSoundTime < 0.045f)
            return;

        lastFallSoundTime = Time.time;
        PlaySfx(pathogenFallClip, "bio_pathogen_fall_v2", 0.96f, 0.05f, () =>
            CreateLiquidDropFallClip("bio_pathogen_fall_v2", 0.38f, 0.92f));
    }

    public void PlayWaveStart(bool isAlertWave = false)
    {
        if (isAlertWave)
        {
            PlaySfx(waveStartClip, "bio_wave_alert", 0.82f, 0f, () =>
                CreateMolecularChimeClip("bio_wave_alert", 0.36f, 0.72f, 440f, 659.25f));
        }
        else
        {
            PlaySfx(waveStartClip, "bio_wave_start", 0.74f, 0f, () =>
                CreateMolecularChimeClip("bio_wave_start", 0.28f, 0.68f, 523.25f, 783.99f));
        }
    }

    public void PlaySkillUpgrade()
    {
        PlaySfx(skillUpgradeClip, "bio_skill_upgrade", 0.84f, 0f, () =>
            CreateBubbleClusterClip("bio_skill_upgrade", 0.26f, 0.78f,
                new BubbleSpec(0.00f, 523.25f, 545f, 0.14f, 0.85f),
                new BubbleSpec(0.055f, 659.25f, 685f, 0.15f, 0.90f),
                new BubbleSpec(0.11f, 987.77f, 1030f, 0.15f, 0.95f)));
    }

    public void PlayGameOver()
    {
        PlaySfx(gameOverClip, "bio_game_over", 0.88f, 0f, () =>
            CreateMembraneDeflateClip("bio_game_over", 0.65f, 0.82f));
    }

    // =========================================================
    // ORGANIC CELLULAR & FLUID DSP SYNTHESIZERS
    // =========================================================

    private readonly struct BubbleSpec
    {
        public readonly float startTime;
        public readonly float startFreq;
        public readonly float endFreq;
        public readonly float duration;
        public readonly float weight;

        public BubbleSpec(float startTime, float startFreq, float endFreq, float duration, float weight)
        {
            this.startTime = startTime;
            this.startFreq = startFreq;
            this.endFreq = endFreq;
            this.duration = duration;
            this.weight = weight;
        }
    }

    private void PlaySfx(AudioClip overrideClip, string cacheKey, float volumeScale, float pitchJitter, System.Func<AudioClip> fallbackBuilder)
    {
        PlaySfxWithBasePitch(overrideClip, cacheKey, volumeScale, 1f, pitchJitter, fallbackBuilder);
    }

    private void PlaySfxWithBasePitch(AudioClip overrideClip, string cacheKey, float volumeScale, float basePitch, float pitchJitter, System.Func<AudioClip> fallbackBuilder)
    {
        if (sfxSource == null || sfxVolume <= 0.001f) return;

        AudioClip clip = overrideClip;
        if (clip == null)
        {
            if (!synthCache.TryGetValue(cacheKey, out clip) || clip == null)
            {
                clip = fallbackBuilder();
                synthCache[cacheKey] = clip;
            }
        }

        sfxSource.pitch = basePitch + (pitchJitter > 0f ? Random.Range(-pitchJitter, pitchJitter) : 0f);
        sfxSource.PlayOneShot(clip, Mathf.Clamp01(sfxVolume * volumeScale));
    }

    // Tactile cell-to-cell bump: crisp 45ms Minnaert bubble pop + damped jelly membrane wobble
    private AudioClip CreateJuicyCellCollisionClip(string clipName, float duration, float gain)
    {
        int samples = Mathf.Max(1, Mathf.CeilToInt(SampleRate * duration));
        float[] data = new float[samples];

        float popPhase = 0f;
        float wobblePhase = 0f;
        float dropletPhase = 0f;

        for (int i = 0; i < samples; i++)
        {
            float t = i / (float)samples;

            // 1. Snappy 45ms bubble-pop transient on initial membrane contact
            float pop = 0f;
            if (t < 0.40f)
            {
                float pt = t / 0.40f;
                float popFreq = 210f * Mathf.Pow(520f / 210f, pt * pt);
                popPhase += (popFreq / SampleRate) * Mathf.PI * 2f;
                float popEnv = Mathf.Clamp01(pt * 22f) * Mathf.Exp(-3.6f * pt) * (1f - pt);
                pop = Mathf.Sin(popPhase) * popEnv * 0.90f;
            }

            // 2. Elastic jelly-membrane ripple (oscillating frequency as the cell squishes & rebounds)
            float ripple = Mathf.Sin(t * Mathf.PI * 2f * 4.8f) * 26f * Mathf.Exp(-4.5f * t);
            float bodyFreq = 158f + ripple;
            wobblePhase += (bodyFreq / SampleRate) * Mathf.PI * 2f;
            float bodyEnv = Mathf.Clamp01(t * 30f) * Mathf.Exp(-6.2f * t) * (1f - t);
            float body = Mathf.Sin(wobblePhase) * bodyEnv * 0.72f;

            // 3. Delicate wet surface micro-droplet shimmer
            float droplet = 0f;
            if (t >= 0.20f && t <= 0.68f)
            {
                float dt = (t - 0.20f) / 0.48f;
                float dropFreq = 640f * Mathf.Pow(1.55f, dt * dt);
                dropletPhase += (dropFreq / SampleRate) * Mathf.PI * 2f;
                droplet = Mathf.Sin(dropletPhase) * Mathf.Sin(dt * Mathf.PI) * 0.24f;
            }

            data[i] = pop + body + droplet;
        }

        return FinalizeClip(clipName, data, gain, lowPassAmount: 0.14f);
    }

    // Minnaert Bubble Resonance: exponential pitch rise + fast smooth attack + clean decay
    private AudioClip CreateBubbleClusterClip(string clipName, float totalDuration, float gain, params BubbleSpec[] bubbles)
    {
        int samples = Mathf.Max(1, Mathf.CeilToInt(SampleRate * totalDuration));
        float[] data = new float[samples];

        for (int b = 0; b < bubbles.Length; b++)
        {
            BubbleSpec spec = bubbles[b];
            int startSample = Mathf.Clamp(Mathf.RoundToInt(spec.startTime * SampleRate), 0, samples - 1);
            int bubbleSamples = Mathf.Max(1, Mathf.RoundToInt(spec.duration * SampleRate));
            float phase = 0f;
            float ratio = Mathf.Max(0.01f, spec.endFreq / Mathf.Max(1f, spec.startFreq));

            for (int i = 0; i < bubbleSamples && (startSample + i) < samples; i++)
            {
                float t = i / (float)bubbleSamples;
                float freq = spec.startFreq * Mathf.Pow(ratio, t * t);
                phase += (freq / SampleRate) * Mathf.PI * 2f;

                float attack = Mathf.Clamp01(t * 18f);
                float decay = Mathf.Exp(-4.2f * t) * (1f - t);
                float sample = Mathf.Sin(phase) * attack * decay * spec.weight;

                data[startSample + i] += sample;
            }
        }

        return FinalizeClip(clipName, data, gain, lowPassAmount: 0.15f);
    }

    // Used for Pop Mine Plant
    private AudioClip CreateCellBubbleBumpClip(string clipName, float duration, float gain, float baseFreq, float riseFreq)
    {
        int samples = Mathf.Max(1, Mathf.CeilToInt(SampleRate * duration));
        float[] data = new float[samples];
        float mainPhase = 0f;
        float harmonicPhase = 0f;
        float microBubblePhase = 0f;

        for (int i = 0; i < samples; i++)
        {
            float t = i / (float)samples;

            float freq;
            if (t < 0.16f)
            {
                float st = t / 0.16f;
                freq = Mathf.Lerp(baseFreq, baseFreq * 0.84f, st);
            }
            else
            {
                float rt = (t - 0.16f) / 0.84f;
                freq = (baseFreq * 0.84f) * Mathf.Pow(riseFreq / (baseFreq * 0.84f), rt * rt);
            }

            mainPhase += (freq / SampleRate) * Mathf.PI * 2f;
            harmonicPhase += ((freq * 1.92f) / SampleRate) * Mathf.PI * 2f;

            float env = Mathf.Clamp01(t * 28f) * Mathf.Exp(-4.6f * t) * (1f - t);
            float bubbleBody = Mathf.Sin(mainPhase) * 0.82f + Mathf.Sin(harmonicPhase) * 0.32f * (1f - t * 0.5f);

            float microBubble = 0f;
            if (t >= 0.22f && t <= 0.72f)
            {
                float mt = (t - 0.22f) / 0.50f;
                float mf = (riseFreq * 1.15f) * Mathf.Pow(1.65f, mt * mt);
                microBubblePhase += (mf / SampleRate) * Mathf.PI * 2f;
                microBubble = Mathf.Sin(microBubblePhase) * Mathf.Sin(mt * Mathf.PI) * 0.42f;
            }

            data[i] = (bubbleBody * env) + microBubble;
        }

        return FinalizeClip(clipName, data, gain, lowPassAmount: 0.14f);
    }

    // Elastic cell expansion with bubbling fluid modulation ([C] Gulp Start)
    private AudioClip CreateMembraneSwellClip(string clipName, float duration, float gain)
    {
        int samples = Mathf.Max(1, Mathf.CeilToInt(SampleRate * duration));
        float[] data = new float[samples];
        float phase = 0f;
        float modPhase = 0f;

        for (int i = 0; i < samples; i++)
        {
            float t = i / (float)samples;
            float baseFreq = Mathf.Lerp(175f, 410f, t * t);
            modPhase += (28f / SampleRate) * Mathf.PI * 2f;
            float fm = Mathf.Sin(modPhase) * 32f * Mathf.Sin(t * Mathf.PI);

            phase += ((baseFreq + fm) / SampleRate) * Mathf.PI * 2f;
            float env = Mathf.Sin(t * Mathf.PI) * (1f - t * 0.25f);

            data[i] = Mathf.Sin(phase) * env;
        }

        return FinalizeClip(clipName, data, gain, lowPassAmount: 0.20f);
    }

    // Smooth ionized bio-electric arc
    private AudioClip CreateIonSnapClip(string clipName, float duration, float gain, bool isChain)
    {
        int samples = Mathf.Max(1, Mathf.CeilToInt(SampleRate * duration));
        float[] data = new float[samples];
        System.Random rng = new System.Random(clipName.GetHashCode());

        float carrierPhase = 0f;
        float modPhase = 0f;
        float filteredSpark = 0f;

        for (int i = 0; i < samples; i++)
        {
            float t = i / (float)samples;

            float f = isChain ? Mathf.Lerp(540f, 260f, t) : Mathf.Lerp(780f, 220f, Mathf.Sqrt(t));
            modPhase += (135f / SampleRate) * Mathf.PI * 2f;
            float fm = Mathf.Sin(modPhase) * (isChain ? 95f : 55f) * (1f - t);

            carrierPhase += ((f + fm) / SampleRate) * Mathf.PI * 2f;
            float plasma = Mathf.Sin(carrierPhase) * 0.65f;

            float impulse = (rng.NextDouble() < (isChain ? 0.08 : 0.045))
                ? (float)(rng.NextDouble() * 2.0 - 1.0)
                : 0f;
            filteredSpark = Mathf.Lerp(filteredSpark, impulse, 0.28f);

            float env = Mathf.Clamp01(t * 25f) * Mathf.Exp(-4.2f * t) * (1f - t);
            data[i] = (plasma + filteredSpark * 1.4f) * env;
        }

        return FinalizeClip(clipName, data, gain, lowPassAmount: 0.18f);
    }

    // Glassy molecular harmonic ping
    private AudioClip CreateMolecularChimeClip(string clipName, float duration, float gain, float freqA, float freqB)
    {
        int samples = Mathf.Max(1, Mathf.CeilToInt(SampleRate * duration));
        float[] data = new float[samples];
        float p1 = 0f;
        float p2 = 0f;

        for (int i = 0; i < samples; i++)
        {
            float t = i / (float)samples;
            float bend = 1f + 0.04f * Mathf.Exp(-18f * t);
            p1 += ((freqA * bend) / SampleRate) * Mathf.PI * 2f;
            p2 += ((freqB * bend) / SampleRate) * Mathf.PI * 2f;

            float env1 = Mathf.Clamp01(t * 30f) * Mathf.Exp(-5.0f * t) * (1f - t);
            float env2 = Mathf.Clamp01(Mathf.Max(0f, t - 0.18f) * 30f) * Mathf.Exp(-4.5f * Mathf.Max(0f, t - 0.18f)) * (1f - t);

            data[i] = Mathf.Sin(p1) * env1 * 0.7f + Mathf.Sin(p2) * env2 * 0.75f;
        }

        return FinalizeClip(clipName, data, gain, lowPassAmount: 0.12f);
    }

    // Osmotic suction swell -> crisp cryo-bubble pop ([E] Vortex Blast)
    private AudioClip CreateVortexPopBlastClip(string clipName, float duration, float gain)
    {
        int samples = Mathf.Max(1, Mathf.CeilToInt(SampleRate * duration));
        float[] data = new float[samples];
        float phase = 0f;
        float popPhase = 0f;

        for (int i = 0; i < samples; i++)
        {
            float t = i / (float)samples;

            if (t < 0.32f)
            {
                float st = t / 0.32f;
                float freq = Mathf.Lerp(95f, 220f, st * st);
                phase += (freq / SampleRate) * Mathf.PI * 2f;
                data[i] = Mathf.Sin(phase) * (st * st) * 0.65f;
            }
            else
            {
                float bt = (t - 0.32f) / 0.68f;
                float bassFreq = Mathf.Lerp(175f, 44f, Mathf.Sqrt(bt));
                phase += (bassFreq / SampleRate) * Mathf.PI * 2f;
                float bass = Mathf.Sin(phase) * Mathf.Exp(-4.8f * bt) * (1f - bt);

                float popFreq = 340f * Mathf.Pow(3.2f, Mathf.Min(1f, bt * 2.5f));
                popPhase += (popFreq / SampleRate) * Mathf.PI * 2f;
                float pop = Mathf.Sin(popPhase) * Mathf.Exp(-9.5f * bt) * 0.75f;

                data[i] = bass + pop;
            }
        }

        return FinalizeClip(clipName, data, gain, lowPassAmount: 0.18f);
    }

    // Deep sub-aquatic pressure wave + shimmering molecular burst ([X] Cell Shock Ult)
    private AudioClip CreateCellShockNovaClip(string clipName, float duration, float gain)
    {
        int samples = Mathf.Max(1, Mathf.CeilToInt(SampleRate * duration));
        float[] data = new float[samples];
        float subPhase = 0f;
        float harmPhase = 0f;
        float shimmerPhase = 0f;

        for (int i = 0; i < samples; i++)
        {
            float t = i / (float)samples;

            float subFreq = Mathf.Lerp(135f, 34f, Mathf.Pow(t, 0.65f));
            subPhase += (subFreq / SampleRate) * Mathf.PI * 2f;
            float subEnv = Mathf.Clamp01(t * 35f) * Mathf.Exp(-3.4f * t) * (1f - t);
            float sub = Mathf.Sin(subPhase) * subEnv * 0.90f;

            float harmFreq = Mathf.Lerp(270f, 110f, t);
            harmPhase += (harmFreq / SampleRate) * Mathf.PI * 2f;
            float harm = Mathf.Sin(harmPhase) * Mathf.Exp(-5.5f * t) * 0.40f;

            float shimmerFreq = 820f + Mathf.Sin(t * 48f) * 260f;
            shimmerPhase += (shimmerFreq / SampleRate) * Mathf.PI * 2f;
            float shimmer = Mathf.Sin(shimmerPhase) * Mathf.Exp(-6.0f * t) * 0.25f;

            data[i] = sub + harm + shimmer;
        }

        return FinalizeClip(clipName, data, gain, lowPassAmount: 0.20f);
    }

    // Crisp liquid descent + resonant double water-droplet bloop (Fall off platform)
    private AudioClip CreateLiquidDropFallClip(string clipName, float duration, float gain)
    {
        int samples = Mathf.Max(1, Mathf.CeilToInt(SampleRate * duration));
        float[] data = new float[samples];
        float phase = 0f;
        float overtonePhase = 0f;

        for (int i = 0; i < samples; i++)
        {
            float t = i / (float)samples;
            float freq;
            float env;

            if (t < 0.56f)
            {
                float ft = t / 0.56f;
                freq = Mathf.Lerp(540f, 175f, ft * ft);
                env = Mathf.Clamp01(ft * 16f) * (1f - ft * 0.35f) * 0.85f;
            }
            else if (t < 0.80f)
            {
                float bt = (t - 0.56f) / 0.24f;
                freq = 220f * Mathf.Pow(2.45f, bt * bt);
                env = Mathf.Sin(bt * Mathf.PI) * 1.0f;
            }
            else
            {
                float st = (t - 0.80f) / 0.20f;
                freq = 390f * Mathf.Pow(2.05f, st * st);
                env = Mathf.Sin(st * Mathf.PI) * 0.72f;
            }

            phase += (freq / SampleRate) * Mathf.PI * 2f;
            overtonePhase += ((freq * 2f) / SampleRate) * Mathf.PI * 2f;
            data[i] = (Mathf.Sin(phase) * 0.85f + Mathf.Sin(overtonePhase) * 0.22f) * env;
        }

        return FinalizeClip(clipName, data, gain, lowPassAmount: 0.14f);
    }

    // Gentle membrane pressure release (Game Over)
    private AudioClip CreateMembraneDeflateClip(string clipName, float duration, float gain)
    {
        int samples = Mathf.Max(1, Mathf.CeilToInt(SampleRate * duration));
        float[] data = new float[samples];
        float phase = 0f;
        float subPhase = 0f;

        for (int i = 0; i < samples; i++)
        {
            float t = i / (float)samples;
            float freq = Mathf.Lerp(290f, 72f, Mathf.Sqrt(t));
            phase += (freq / SampleRate) * Mathf.PI * 2f;
            subPhase += ((freq * 0.5f) / SampleRate) * Mathf.PI * 2f;

            float env = Mathf.Clamp01(t * 16f) * Mathf.Exp(-2.6f * t) * (1f - t);
            data[i] = (Mathf.Sin(phase) * 0.65f + Mathf.Sin(subPhase) * 0.45f) * env;
        }

        return FinalizeClip(clipName, data, gain, lowPassAmount: 0.28f);
    }

    // Low-pass smoothing + soft-clipping limiter so every buffer sounds warm and click-free
    private AudioClip FinalizeClip(string clipName, float[] data, float gain, float lowPassAmount)
    {
        float prev = 0f;
        float peak = 0.001f;

        for (int i = 0; i < data.Length; i++)
        {
            prev = Mathf.Lerp(data[i], prev, lowPassAmount);
            data[i] = prev;
            float abs = Mathf.Abs(prev);
            if (abs > peak) peak = abs;
        }

        float norm = (1f / peak) * gain;
        int fadeSamples = Mathf.Min(64, data.Length / 4);

        for (int i = 0; i < data.Length; i++)
        {
            float s = data[i] * norm;
            s = s / (1f + 0.18f * Mathf.Abs(s));

            if (i < fadeSamples)
                s *= (i / (float)fadeSamples);
            else if (i >= data.Length - fadeSamples)
                s *= ((data.Length - 1 - i) / (float)fadeSamples);

            data[i] = s;
        }

        AudioClip clip = AudioClip.Create(clipName, data.Length, 1, SampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }
}