using System.Collections;
using System.Collections.Generic;
using UnityEngine;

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

    [Header("Endless Difficulty Scaling")]
    public int baseEnemyCount = 6;
    public float enemiesAddedPerWave = 2.2f;
    public float baseSpawnInterval = 1.25f;
    public float intervalReductionPerWave = 0.045f;
    public float minSpawnInterval = 0.32f;
    public int bossWaveInterval = 5;

    [Header("Arena Spawn Settings")]
    public float spawnRadius = 7.5f;
    public float spawnHeightY = 1.0f;
    public float timeBetweenWaves = 2.8f;

    public int CurrentWave { get; private set; }
    public int WavesCleared { get; private set; }

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        if (GetPoolForWave(1).Count == 0)
        {
            Debug.LogWarning("[WaveSpawner] Assign your virus prefabs in the Inspector so endless waves can start!", this);
            return;
        }

        StartCoroutine(RunEndlessWavesRoutine());
    }

    private IEnumerator RunEndlessWavesRoutine()
    {
        CurrentWave = 0;
        WavesCleared = 0;

        while (CellInfectionDomination.Instance == null || !CellInfectionDomination.Instance.IsGameEnded)
        {
            CurrentWave++;
            bool isBossWave = bossWaveInterval > 0 && (CurrentWave % bossWaveInterval == 0);

            if (ArenaUIToolkitHUD.Instance != null)
                ArenaUIToolkitHUD.Instance.SetWave(CurrentWave, isBossWave);

            yield return StartCoroutine(SpawnEndlessWaveRoutine(CurrentWave, isBossWave));

            while (HasActivePathogens())
            {
                if (CellInfectionDomination.Instance != null && CellInfectionDomination.Instance.IsGameEnded)
                    yield break;

                yield return new WaitForSeconds(0.35f);
            }

            WavesCleared = CurrentWave;

            // Award ATP Upgrade Points after clearing a wave (+2 on boss waves)
            if (SkillUpgradeManager.Instance != null)
            {
                int reward = isBossWave ? 2 : 1;
                SkillUpgradeManager.Instance.AddUpgradePoints(reward);
            }

            yield return new WaitForSeconds(timeBetweenWaves);
        }
    }

    private IEnumerator SpawnEndlessWaveRoutine(int waveNumber, bool isBossWave)
    {
        float interval = Mathf.Max(minSpawnInterval, baseSpawnInterval - (waveNumber - 1) * intervalReductionPerWave);

        if (isBossWave && omgBossPrefab != null)
        {
            // Boss count scales very slowly: 1 boss on Wave 5 & 10, 2 bosses on Wave 15+, etc.
            int bossCount = 1 + Mathf.FloorToInt((waveNumber - 1) / 10f);
            for (int b = 0; b < bossCount; b++)
            {
                SpawnAtRing(omgBossPrefab);
                yield return new WaitForSeconds(0.6f);
            }
        }

        List<GameObject> pool = GetPoolForWave(waveNumber);
        if (pool.Count == 0) yield break;

        int totalEnemies = Mathf.RoundToInt(baseEnemyCount + (waveNumber - 1) * enemiesAddedPerWave);
        if (isBossWave)
            totalEnemies = Mathf.Max(4, Mathf.RoundToInt(totalEnemies * 0.55f)); // Escort swarm during boss wave

        for (int i = 0; i < totalEnemies; i++)
        {
            if (CellInfectionDomination.Instance != null && CellInfectionDomination.Instance.IsGameEnded)
                yield break;

            GameObject prefab = pool[Random.Range(0, pool.Count)];
            SpawnAtRing(prefab);

            yield return new WaitForSeconds(interval);
        }
    }

    private List<GameObject> GetPoolForWave(int waveNumber)
    {
        List<GameObject> pool = new List<GameObject>();

        // Wave 1+: Swarm basics
        AddIfValid(pool, pipPrefab);
        AddIfValid(pool, zipPrefab);

        // Wave 2+: Explosive pressure
        if (waveNumber >= 2)
            AddIfValid(pool, bombPrefab);

        // Wave 3+: Disruptors & Hazards
        if (waveNumber >= 3)
        {
            AddIfValid(pool, glitchPrefab);
            AddIfValid(pool, gooPodPrefab);
        }

        // Wave 4+: Splitters
        if (waveNumber >= 4)
            AddIfValid(pool, mitoPrefab);

        // Wave 7+: Weight tougher enemies slightly higher as waves escalate
        if (waveNumber >= 7)
        {
            AddIfValid(pool, glitchPrefab);
            AddIfValid(pool, mitoPrefab);
        }

        if (waveNumber >= 12)
        {
            AddIfValid(pool, bombPrefab);
            AddIfValid(pool, gooPodPrefab);
            AddIfValid(pool, mitoPrefab);
        }

        return pool;
    }

    private void AddIfValid(List<GameObject> list, GameObject prefab)
    {
        if (prefab != null)
            list.Add(prefab);
    }

    private void SpawnAtRing(GameObject prefab)
    {
        if (prefab == null) return;

        float angle = Random.Range(0f, Mathf.PI * 2f);
        float dist = Random.Range(spawnRadius * 0.65f, spawnRadius);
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