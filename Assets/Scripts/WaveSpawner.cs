using System.Collections;
using UnityEngine;
using TMPro;

public class WaveSpawner : MonoBehaviour
{
    [Header("7 Pathogen Prefabs")]
    public GameObject pipPrefab;          // Rhinovirus
    public GameObject zipPrefab;          // Bacteriophage
    public GameObject bombPrefab;         // InfluenzaStriker
    public GameObject glitchPrefab;       // MutantStrain
    public GameObject gooPodPrefab;       // BiofilmPlaque
    public GameObject mitoPrefab;         // BacillusSplitter
    public GameObject omgBossPrefab;     // OmegaPathogen

    [Header("Spawn Ring Settings")]
    public float spawnRadius = 9.2f;
    public float spawnHeightY = 0.65f;
    public float timeBetweenWaves = 4.0f;

    [Header("Optional HUD")]
    public TMP_Text waveHudText;

    private int currentWave = 0;
    private bool isSpawningWave = false;

    private void Start()
    {
        StartCoroutine(RunWaveLoop());
    }

    private IEnumerator RunWaveLoop()
    {
        yield return new WaitForSeconds(1.5f);

        while (CellInfectionDomination.Instance == null || !CellInfectionDomination.Instance.IsGameEnded)
        {
            currentWave++;
            if (waveHudText != null)
                waveHudText.text = currentWave >= 5 ? $"WAVE {currentWave} - BOSS!" : $"WAVE {currentWave}";

            isSpawningWave = true;
            yield return StartCoroutine(SpawnWaveContent(currentWave));
            isSpawningWave = false;

            // Wait until active pathogens are cleared or under 2 stragglers
            while (CountActivePathogens() > 1)
            {
                if (CellInfectionDomination.Instance != null && CellInfectionDomination.Instance.IsGameEnded)
                    yield break;
                yield return new WaitForSeconds(0.5f);
            }

            yield return new WaitForSeconds(timeBetweenWaves);
        }
    }

    private IEnumerator SpawnWaveContent(int wave)
    {
        switch (wave)
        {
            case 1:
                // Starter swarm of Pips
                yield return SpawnBatch(pipPrefab, 6, 0.7f);
                break;

            case 2:
                // Fast Zips + heavy B.O.M.B. knockbackers
                yield return SpawnBatch(pipPrefab, 4, 0.5f);
                yield return SpawnBatch(zipPrefab, 4, 0.6f);
                yield return SpawnBatch(bombPrefab, 2, 1.0f);
                break;

            case 3:
                // Teleporting G.L.I.T.C.H. + Goo-Pod spawners
                yield return SpawnBatch(gooPodPrefab, 2, 1.2f);
                yield return SpawnBatch(glitchPrefab, 3, 0.8f);
                yield return SpawnBatch(zipPrefab, 4, 0.5f);
                break;

            case 4:
                // Splitting M.I.T.O. capsules + mixed pressure
                yield return SpawnBatch(mitoPrefab, 2, 1.2f);
                yield return SpawnBatch(bombPrefab, 2, 0.8f);
                yield return SpawnBatch(glitchPrefab, 3, 0.7f);
                yield return SpawnBatch(gooPodPrefab, 1, 1.0f);
                break;

            default:
                // Wave 5+: O.M.G. Boss + escorts
                SpawnSingle(omgBossPrefab, 0f);
                yield return SpawnBatch(pipPrefab, 4, 0.6f);
                yield return SpawnBatch(zipPrefab, 3, 0.6f);
                if (wave > 5)
                    yield return SpawnBatch(mitoPrefab, 1, 1.0f);
                break;
        }
    }

    private IEnumerator SpawnBatch(GameObject prefab, int count, float delay)
    {
        if (prefab == null) yield break;

        for (int i = 0; i < count; i++)
        {
            if (CellInfectionDomination.Instance != null && CellInfectionDomination.Instance.IsGameEnded)
                yield break;

            SpawnSingle(prefab, spawnRadius);
            yield return new WaitForSeconds(delay);
        }
    }

    private void SpawnSingle(GameObject prefab, float radius)
    {
        if (prefab == null) return;

        Vector2 ringPos = radius > 0f ? Random.insideUnitCircle.normalized * radius : Vector2.zero;
        Vector3 pos = new Vector3(ringPos.x, spawnHeightY, ringPos.y);
        Instantiate(prefab, pos, Quaternion.identity);
    }

    private int CountActivePathogens()
    {
        if (isSpawningWave) return 99;
        PathogenController[] active = FindObjectsByType<PathogenController>();
        int count = 0;
        for (int i = 0; i < active.Length; i++)
        {
            if (!active[i].IsEliminated) count++;
        }
        return count;
    }
}