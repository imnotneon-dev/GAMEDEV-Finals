using UnityEngine;

public class CellInfectionDomination : MonoBehaviour
{
    public static CellInfectionDomination Instance { get; private set; }

    private const string BestWaveKey = "ENDLESS_BEST_WAVE";

    [Header("Infection Meter Settings")]
    public float maxInfection = 100f;
    public float currentInfection = 0f;
    public float infectionPerWeightPerSecond = 0.65f;
    public float wavePressureBonusPerWave = 0.03f; // +3% infection pressure per wave
    public float cleansePerElimination = 4.0f;

    [Header("Two-Cylinder Arena Setup")]
    [Tooltip("The playable top cylinder that shrinks as infection rises.")]
    public Transform mainPlatformCylinder;

    [Tooltip("The static full-size cylinder underneath showing 100% original arena size.")]
    public Transform infectionIndicatorCylinder;

    [Range(0.02f, 0.5f)]
    public float minScaleMultiplier = 0.08f; // Main platform shrinks down to 8% right before 100% infection
    public float scaleLerpSpeed = 6f;

    public bool IsGameEnded { get; private set; }
    public float CurrentArenaScaleMultiplier { get; private set; } = 1f;

    private Vector3 initialMainScale;
    private Vector3 initialIndicatorScale;
    private bool hasMainPlatform;
    private bool hasIndicator;

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        if (mainPlatformCylinder != null)
        {
            initialMainScale = mainPlatformCylinder.localScale;
            hasMainPlatform = true;
        }
        else
        {
            Debug.LogWarning("[CellInfectionDomination] Drag your Main Platform cylinder into 'Main Platform Cylinder' in the Inspector!", this);
        }

        if (infectionIndicatorCylinder != null)
        {
            initialIndicatorScale = infectionIndicatorCylinder.localScale;
            hasIndicator = true;

            // Ensure the static indicator cylinder never blocks viruses from falling off the shrinking main platform
            Collider indicatorCol = infectionIndicatorCylinder.GetComponent<Collider>();
            if (indicatorCol != null)
                indicatorCol.enabled = false;
        }

        UpdateArenaCylinders(instant: true);
    }

    private void Update()
    {
        if (IsGameEnded) return;

        PathogenController[] pathogens = FindObjectsByType<PathogenController>();
        int totalWeight = 0;
        for (int i = 0; i < pathogens.Length; i++)
        {
            if (pathogens[i] != null && !pathogens[i].IsEliminated)
            {
                totalWeight += Mathf.Max(1, pathogens[i].infectionWeight);
            }
        }

        if (totalWeight > 0)
        {
            int wave = WaveSpawner.Instance != null ? Mathf.Max(1, WaveSpawner.Instance.CurrentWave) : 1;
            float waveMultiplier = 1f + (wave - 1) * wavePressureBonusPerWave;
            currentInfection = Mathf.Min(
                maxInfection,
                currentInfection + totalWeight * infectionPerWeightPerSecond * waveMultiplier * Time.deltaTime
            );
        }

        UpdateArenaCylinders(instant: false);

        if (ArenaUIToolkitHUD.Instance != null)
        {
            ArenaUIToolkitHUD.Instance.SetInfection(currentInfection, maxInfection);
        }

        if (currentInfection >= maxInfection)
        {
            TriggerGameOver();
        }
    }

    private void UpdateArenaCylinders(bool instant)
    {
        float infectionRatio = Mathf.Clamp01(currentInfection / Mathf.Max(1f, maxInfection));
        CurrentArenaScaleMultiplier = Mathf.Lerp(1f, minScaleMultiplier, infectionRatio);

        // 1. Only the playable Main Platform shrinks and expands
        if (hasMainPlatform && mainPlatformCylinder != null)
        {
            Vector3 targetScale = new Vector3(
                initialMainScale.x * CurrentArenaScaleMultiplier,
                initialMainScale.y,
                initialMainScale.z * CurrentArenaScaleMultiplier
            );

            mainPlatformCylinder.localScale = instant
                ? targetScale
                : Vector3.Lerp(mainPlatformCylinder.localScale, targetScale, scaleLerpSpeed * Time.deltaTime);
        }

        // 2. Keep the Infection Indicator Cylinder locked at 100% original size
        if (hasIndicator && infectionIndicatorCylinder != null)
        {
            infectionIndicatorCylinder.localScale = initialIndicatorScale;
        }
    }

    public void CleanseInfection(float amount)
    {
        if (IsGameEnded) return;
        currentInfection = Mathf.Max(0f, currentInfection - amount);

        if (ArenaUIToolkitHUD.Instance != null)
        {
            ArenaUIToolkitHUD.Instance.SetInfection(currentInfection, maxInfection);
        }
    }

    public void TriggerGameOver()
    {
        if (IsGameEnded) return;
        IsGameEnded = true;

        int waveReached = WaveSpawner.Instance != null ? WaveSpawner.Instance.CurrentWave : 1;
        int bestWave = Mathf.Max(waveReached, PlayerPrefs.GetInt(BestWaveKey, 1));
        PlayerPrefs.SetInt(BestWaveKey, bestWave);
        PlayerPrefs.Save();

        if (ArenaUIToolkitHUD.Instance != null)
        {
            ArenaUIToolkitHUD.Instance.ShowEndGame(waveReached, bestWave);
        }
    }
}