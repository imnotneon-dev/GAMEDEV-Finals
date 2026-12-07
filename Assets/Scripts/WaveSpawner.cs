using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class EnemyWaveRule
{
    public string enemyName;
    public GameObject prefab;
    public int startWave = 1;
    public int baseCount = 3;
    public float countGrowthPerWave = 0.4f;
    public int maxCountPerWave = 12;

    [Header("Special Single-Enemy Wave")]
    public bool canBeSpecialWave = true;
    public int specialBaseCount = 8;
    public float specialGrowthPerWave = 0.35f;
    public int specialMaxCount = 18;

    public int GetNormalCount(int wave)
    {
        if (prefab == null || wave < startWave) return 0;
        int count = baseCount + Mathf.FloorToInt((wave - startWave) * countGrowthPerWave);
        return Mathf.Clamp(count, 1, maxCountPerWave);
    }

    public int GetSpecialCount(int wave)
    {
        if (prefab == null || wave < startWave) return 0;
        int count = specialBaseCount + Mathf.FloorToInt((wave - startWave) * specialGrowthPerWave);
        return Mathf.Clamp(count, 1, specialMaxCount);
    }
}

public class WaveSpawner : MonoBehaviour
{
    public static WaveSpawner Instance { get; private set; }

    [Header("Drag Your 7 Virus Prefabs Here Once")]
    public GameObject pipPrefab;
    public GameObject zipPrefab;
    public GameObject bombPrefab;
    public GameObject glitchPrefab;
    public GameObject gooPodPrefab;
    public GameObject mitoPrefab;
    public GameObject omgBossPrefab;

    [Header("Spawn Pacing")]
    public float baseSpawnInterval = 1.45f;
    public float intervalReductionPerWave = 0.035f;
    public float minSpawnInterval = 0.42f;
    public float specialWaveIntervalMultiplier = 0.85f;

    [Header("Special Single-Enemy Waves")]
    public int minSpecialWave = 7;
    [Range(0f, 1f)] public float specialWaveChance = 0.22f;
    public int minWavesBetweenSpecials = 3;

    [Header("Upgrade Pacing (Awarded Entering Wave)")]
    public int normalSkillWaveInterval = 2; // Entering Waves 2,4,6,8, 12,14,16,18, 22,24,26,28, 32,34,36
    public int ultSkillWaveInterval = 10;   // Entering Waves 10, 20, 30

    [Header("Arena Spawn Settings")]
    public float spawnRadius = 7.5f;
    public float spawnHeightY = 1.0f;
    public float timeBetweenWaves = 3.0f;

    [Header("Per-Enemy Scaling (Auto-Populated if Empty)")]
    public List<EnemyWaveRule> enemyRules = new List<EnemyWaveRule>();

    [Header("Wave 10+ Carryover Pressure")]
    [Tooltip("Wave number when unfinished waves begin carrying surviving viruses into the next wave.")]
    public int carryoverStartWave = 10;

    [Tooltip("Seconds allowed to clear a wave (from Wave 10+) before the next wave spawns anyway.")]
    public float baseWaveTimeLimit = 20f;
    public float extraSecondsPerFiveEnemies = 2.5f;

    public int CurrentWave { get; private set; }
    public int WavesCleared { get; private set; }
    public bool IsCurrentWaveSpecial { get; private set; }
    public string CurrentSpecialEnemyName { get; private set; } = "";

    private int lastSpecialWave = -99;
    private int lastWaveSpawnCount = 0;

    private void Awake()
    {
        Instance = this;
        BuildDefaultRulesIfNeeded();
    }

    private void Start()
    {
        if (pipPrefab == null)
        {
            Debug.LogWarning("[WaveSpawner] Assign your virus prefabs in the Inspector so endless waves can start!", this);
            return;
        }

        StartCoroutine(RunEndlessWavesRoutine());
    }

    private void BuildDefaultRulesIfNeeded()
    {
        if (enemyRules != null && enemyRules.Count > 0)
            return;

        enemyRules = new List<EnemyWaveRule>
        {
            // Wave 1+: PIP (every normal wave)
            new EnemyWaveRule {
                enemyName = "PIP", prefab = pipPrefab,
                startWave = 1, baseCount = 3, countGrowthPerWave = 0.50f, maxCountPerWave = 14,
                canBeSpecialWave = true, specialBaseCount = 14, specialGrowthPerWave = 0.50f, specialMaxCount = 26
            },
            // Wave 2+: ZIP
            new EnemyWaveRule {
                enemyName = "ZIP", prefab = zipPrefab,
                startWave = 2, baseCount = 1, countGrowthPerWave = 0.40f, maxCountPerWave = 10,
                canBeSpecialWave = true, specialBaseCount = 9, specialGrowthPerWave = 0.40f, specialMaxCount = 18
            },
            // Wave 4+: BOMB
            new EnemyWaveRule {
                enemyName = "BOMB", prefab = bombPrefab,
                startWave = 4, baseCount = 1, countGrowthPerWave = 0.25f, maxCountPerWave = 6,
                canBeSpecialWave = true, specialBaseCount = 6, specialGrowthPerWave = 0.25f, specialMaxCount = 11
            },
            // Wave 6+: GLITCH
            new EnemyWaveRule {
                enemyName = "GLITCH", prefab = glitchPrefab,
                startWave = 6, baseCount = 1, countGrowthPerWave = 0.22f, maxCountPerWave = 5,
                canBeSpecialWave = true, specialBaseCount = 6, specialGrowthPerWave = 0.25f, specialMaxCount = 10
            },
            // Wave 8+: GOOPOD
            new EnemyWaveRule {
                enemyName = "GOOPOD", prefab = gooPodPrefab,
                startWave = 8, baseCount = 1, countGrowthPerWave = 0.20f, maxCountPerWave = 5,
                canBeSpecialWave = true, specialBaseCount = 5, specialGrowthPerWave = 0.20f, specialMaxCount = 9
            },
            // Wave 15+: MITO
            new EnemyWaveRule {
                enemyName = "MITO", prefab = mitoPrefab,
                startWave = 15, baseCount = 1, countGrowthPerWave = 0.18f, maxCountPerWave = 4,
                canBeSpecialWave = true, specialBaseCount = 4, specialGrowthPerWave = 0.18f, specialMaxCount = 7
            },
            // Wave 20+: OMG
            new EnemyWaveRule {
                enemyName = "OMG", prefab = omgBossPrefab,
                startWave = 20, baseCount = 1, countGrowthPerWave = 0.08f, maxCountPerWave = 3,
                canBeSpecialWave = true, specialBaseCount = 2, specialGrowthPerWave = 0.08f, specialMaxCount = 3
            }
        };
    }

    private IEnumerator RunEndlessWavesRoutine()
    {
        CurrentWave = 0;
        WavesCleared = 0;

        while (CellInfectionDomination.Instance == null || !CellInfectionDomination.Instance.IsGameEnded)
        {
            CurrentWave++;

            // Grant upgrades right as the new wave begins (Wave 1 = 0 skills, Wave 2 = 1st ATP, Wave 10 = Ult)
            GrantWaveEntryUpgrades(CurrentWave);

            // Pause briefly on upgrade waves so player can pick a skill before enemies spawn
            if (CurrentWave > 1)
                yield return new WaitForSeconds(timeBetweenWaves);

            EnemyWaveRule specialRule = TryPickSpecialWaveRule(CurrentWave);
            IsCurrentWaveSpecial = specialRule != null;
            CurrentSpecialEnemyName = IsCurrentWaveSpecial ? specialRule.enemyName : "";

            bool highlightWave = IsCurrentWaveSpecial || (CurrentWave >= 20 && (CurrentWave % 5 == 0));
            if (ArenaUIToolkitHUD.Instance != null)
                ArenaUIToolkitHUD.Instance.SetWave(CurrentWave, highlightWave);

            if (IsCurrentWaveSpecial)
            {
                Debug.Log($"[WaveSpawner] SPECIAL WAVE {CurrentWave}: {specialRule.enemyName} ONLY!");
                yield return StartCoroutine(SpawnSpecialWaveRoutine(CurrentWave, specialRule));
            }
            else
            {
                yield return StartCoroutine(SpawnNormalWaveRoutine(CurrentWave));
            }

            float waveClearTimer = 0f;
            float waveTimeLimit = baseWaveTimeLimit + (lastWaveSpawnCount / 5f) * extraSecondsPerFiveEnemies;

            while (HasActivePathogens())
            {
                if (CellInfectionDomination.Instance != null && CellInfectionDomination.Instance.IsGameEnded)
                    yield break;

                // From Wave 10 onward, unfinished waves carry surviving pathogens into the next wave when time runs out
                if (CurrentWave >= carryoverStartWave)
                {
                    waveClearTimer += Time.deltaTime;
                    if (waveClearTimer >= waveTimeLimit)
                        break;
                }

                yield return null;
            }

            WavesCleared = CurrentWave;
        }
    }

    private void GrantWaveEntryUpgrades(int waveNumber)
    {
        if (SkillUpgradeManager.Instance == null || waveNumber <= 1)
            return;

        bool canEarnMoreUlt = (SkillUpgradeManager.Instance.UltLevel + SkillUpgradeManager.Instance.availableUltPoints) < SkillUpgradeManager.Instance.maxUltLevel;
        bool isUltWave = ultSkillWaveInterval > 0 && (waveNumber % ultSkillWaveInterval == 0) && canEarnMoreUlt;

        if (isUltWave)
        {
            SkillUpgradeManager.Instance.AddUltUpgradePoints(1);
        }
        else if (normalSkillWaveInterval > 0 && (waveNumber % normalSkillWaveInterval == 0))
        {
            SkillUpgradeManager.Instance.AddUpgradePoints(1);
        }
    }

    private EnemyWaveRule TryPickSpecialWaveRule(int waveNumber)
    {
        if (waveNumber < minSpecialWave) return null;
        if (waveNumber - lastSpecialWave < minWavesBetweenSpecials) return null;

        // Don't override an enemy's debut wave so players meet new enemies naturally
        for (int i = 0; i < enemyRules.Count; i++)
        {
            if (enemyRules[i].startWave == waveNumber)
                return null;
        }

        if (Random.value > specialWaveChance)
            return null;

        List<EnemyWaveRule> candidates = new List<EnemyWaveRule>();
        for (int i = 0; i < enemyRules.Count; i++)
        {
            EnemyWaveRule r = enemyRules[i];
            if (r.prefab != null && r.canBeSpecialWave && waveNumber >= r.startWave)
                candidates.Add(r);
        }

        if (candidates.Count == 0)
            return null;

        lastSpecialWave = waveNumber;
        return candidates[Random.Range(0, candidates.Count)];
    }

    private IEnumerator SpawnNormalWaveRoutine(int waveNumber)
    {
        List<GameObject> spawnQueue = new List<GameObject>();

        for (int i = 0; i < enemyRules.Count; i++)
        {
            int count = enemyRules[i].GetNormalCount(waveNumber);
            for (int c = 0; c < count; c++)
                spawnQueue.Add(enemyRules[i].prefab);
        }

        lastWaveSpawnCount = spawnQueue.Count;
        Shuffle(spawnQueue);

        float interval = Mathf.Max(minSpawnInterval, baseSpawnInterval - (waveNumber - 1) * intervalReductionPerWave);

        for (int i = 0; i < spawnQueue.Count; i++)
        {
            if (CellInfectionDomination.Instance != null && CellInfectionDomination.Instance.IsGameEnded)
                yield break;

            SpawnAtRing(spawnQueue[i]);
            yield return new WaitForSeconds(interval);
        }
    }

    private IEnumerator SpawnSpecialWaveRoutine(int waveNumber, EnemyWaveRule rule)
    {
        int count = rule.GetSpecialCount(waveNumber);
        lastWaveSpawnCount = count;

        float baseInterval = Mathf.Max(minSpawnInterval, baseSpawnInterval - (waveNumber - 1) * intervalReductionPerWave);
        float interval = Mathf.Max(0.28f, baseInterval * specialWaveIntervalMultiplier);

        for (int i = 0; i < count; i++)
        {
            if (CellInfectionDomination.Instance != null && CellInfectionDomination.Instance.IsGameEnded)
                yield break;

            SpawnAtRing(rule.prefab);
            yield return new WaitForSeconds(interval);
        }
    }

    private void Shuffle(List<GameObject> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }

    private void SpawnAtRing(GameObject prefab)
    {
        if (prefab == null) return;

        float scaleMult = CellInfectionDomination.Instance != null
            ? CellInfectionDomination.Instance.CurrentArenaScaleMultiplier
            : 1f;
        float effectiveRadius = spawnRadius * scaleMult;

        float angle = Random.Range(0f, Mathf.PI * 2f);
        float dist = Random.Range(effectiveRadius * 0.65f, effectiveRadius);
        Vector3 spawnPos = new Vector3(Mathf.Cos(angle) * dist, spawnHeightY, Mathf.Sin(angle) * dist);
        Instantiate(prefab, spawnPos, Quaternion.identity);
    }

    private bool HasActivePathogens()
    {
        PathogenController[] active = FindObjectsByType<PathogenController>();
        for (int i = 0; i < active.Length; i++)
        {
            if (active[i] != null && !active[i].IsEliminated)
                return true;
        }
        return false;
    }
}