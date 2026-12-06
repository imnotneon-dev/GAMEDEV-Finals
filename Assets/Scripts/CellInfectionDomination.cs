using UnityEngine;
using TMPro;
using UnityEngine.SceneManagement;

public class CellInfectionDomination : MonoBehaviour
{
    public static CellInfectionDomination Instance { get; private set; }

    [Header("Arena Visuals")]
    [Tooltip("Drag your top SafeMembraneDisc cylinder here.")]
    public Transform safeMembraneDisc;
    public float maxDiscDiameter = 25f;

    [Header("Infection Settings")]
    [Range(0f, 100f)] public float infectionPercent = 0f;
    public int infectionThresholdWeight = 5;
    public float baseCreepPerSecond = 3.5f;
    public float extraCreepPerWeight = 0.6f;

    [Header("Cleanse Rewards")]
    public float cleansePerElimination = 8f;
    public float cellShockCleanse = 40f;

    [Header("Optional HUD References")]
    public TMP_Text infectionText;
    public TMP_Text activeCountText;
    public GameObject gameOverPanel;
    public TMP_Text gameOverTitleText;

    public int CurrentViralWeight { get; private set; }
    public bool IsGameEnded { get; private set; }

    private float discYScale = 0.2f;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (safeMembraneDisc != null)
            discYScale = safeMembraneDisc.localScale.y;

        if (gameOverPanel != null)
            gameOverPanel.SetActive(false);
    }

    private void Update()
    {
        if (IsGameEnded)
        {
            if (Input.GetKeyDown(KeyCode.R))
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            return;
        }

        UpdateViralWeightAndCreep();
        UpdateMembraneVisual();
        UpdateHUD();
    }

    private void UpdateViralWeightAndCreep()
    {
        PathogenController[] pathogens = FindObjectsByType<PathogenController>();
        int totalWeight = 0;

        for (int i = 0; i < pathogens.Length; i++)
        {
            if (!pathogens[i].IsEliminated)
                totalWeight += pathogens[i].infectionWeight;
        }

        CurrentViralWeight = totalWeight;

        // Infection only creeps inward when 5 or more viral weight is active
        if (CurrentViralWeight >= infectionThresholdWeight)
        {
            int overflow = CurrentViralWeight - infectionThresholdWeight;
            float creepRate = baseCreepPerSecond + (overflow * extraCreepPerWeight);
            infectionPercent = Mathf.Clamp(infectionPercent + creepRate * Time.deltaTime, 0f, 100f);

            if (infectionPercent >= 100f)
                EndGame(false);
        }
    }

    private void UpdateMembraneVisual()
    {
        if (safeMembraneDisc == null) return;

        float safeRatio = 1f - (infectionPercent / 100f);
        float currentDiameter = maxDiscDiameter * safeRatio;
        safeMembraneDisc.localScale = new Vector3(currentDiameter, discYScale, currentDiameter);
    }

    public void CleanseInfection(float amount)
    {
        if (IsGameEnded) return;
        infectionPercent = Mathf.Clamp(infectionPercent - amount, 0f, 100f);
    }

    public void EndGame(bool victory)
    {
        if (IsGameEnded) return;
        IsGameEnded = true;

        if (gameOverPanel != null)
            gameOverPanel.SetActive(true);

        if (gameOverTitleText != null)
        {
            gameOverTitleText.text = victory
                ? "CELL SECURED! OMEGA ERADICATED\nPress R to Play Again"
                : "NUCLEUS INFECTED! CELL LOST\nPress R to Retry";
        }
    }

    private void UpdateHUD()
    {
        if (infectionText != null)
        {
            string status = CurrentViralWeight >= infectionThresholdWeight ? " [SPREADING!]" : " [STABLE]";
            infectionText.text = $"INFECTION: {Mathf.RoundToInt(infectionPercent)}%{status}";
        }

        if (activeCountText != null)
            activeCountText.text = $"VIRAL LOAD: {CurrentViralWeight} / {infectionThresholdWeight}";
    }
}