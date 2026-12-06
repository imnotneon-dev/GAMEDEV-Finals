using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

[RequireComponent(typeof(UIDocument))]
public class ArenaUIToolkitHUD : MonoBehaviour
{
    public static ArenaUIToolkitHUD Instance { get; private set; }

    private struct SkillCardUI
    {
        public SkillType type;
        public VisualElement card;
        public VisualElement fill;
        public Label status;
        public Button upgradeBtn;
        public List<VisualElement> pips;
    }

    // Top telemetry
    private VisualElement infectionFill;
    private Label infectionPercent;
    private VisualElement wavePanel;
    private Label waveSubtitle;
    private Label waveLabel;
    private VisualElement atpBadge;
    private Label atpLabel;

    // Right-side skill cards
    private SkillCardUI cardC;
    private SkillCardUI cardQ;
    private SkillCardUI cardE;
    private SkillCardUI cardX;

    // End game
    private VisualElement endGameOverlay;
    private Label endGameStats;
    private Button restartButton;

    private void Awake()
    {
        Instance = this;
    }

    private void OnEnable()
    {
        BindUI();
    }

    private void OnDisable()
    {
        UnbindButtons();
    }

    private void Update()
    {
        RefreshSkillsHUD();
    }

    private void BindUI()
    {
        UIDocument doc = GetComponent<UIDocument>();
        if (doc == null || doc.rootVisualElement == null)
        {
            Debug.LogWarning("[ArenaUIToolkitHUD] Missing UIDocument root! Assign Panel Settings and ArenaHUD.uxml.", this);
            return;
        }

        VisualElement root = doc.rootVisualElement;

        infectionFill = root.Q<VisualElement>("infection-fill");
        infectionPercent = root.Q<Label>("infection-percent");

        wavePanel = root.Q<VisualElement>("wave-panel");
        waveSubtitle = root.Q<Label>("wave-subtitle");
        waveLabel = root.Q<Label>("wave-label");
        atpBadge = root.Q<VisualElement>("atp-badge");
        atpLabel = root.Q<Label>("atp-label");

        cardC = BindSkillCard(root, SkillType.Engulf, "c");
        cardQ = BindSkillCard(root, SkillType.Blink, "q");
        cardE = BindSkillCard(root, SkillType.BioTech, "e");
        cardX = BindSkillCard(root, SkillType.Ult, "x");

        if (cardC.upgradeBtn != null) cardC.upgradeBtn.clicked += OnUpgradeC;
        if (cardQ.upgradeBtn != null) cardQ.upgradeBtn.clicked += OnUpgradeQ;
        if (cardE.upgradeBtn != null) cardE.upgradeBtn.clicked += OnUpgradeE;
        if (cardX.upgradeBtn != null) cardX.upgradeBtn.clicked += OnUpgradeX;

        endGameOverlay = root.Q<VisualElement>("endgame-overlay");
        endGameStats = root.Q<Label>("endgame-stats");
        restartButton = root.Q<Button>("restart-button");

        if (restartButton != null)
            restartButton.clicked += RestartGame;
    }

    private void UnbindButtons()
    {
        if (cardC.upgradeBtn != null) cardC.upgradeBtn.clicked -= OnUpgradeC;
        if (cardQ.upgradeBtn != null) cardQ.upgradeBtn.clicked -= OnUpgradeQ;
        if (cardE.upgradeBtn != null) cardE.upgradeBtn.clicked -= OnUpgradeE;
        if (cardX.upgradeBtn != null) cardX.upgradeBtn.clicked -= OnUpgradeX;
        if (restartButton != null) restartButton.clicked -= RestartGame;
    }

    private SkillCardUI BindSkillCard(VisualElement root, SkillType type, string suffix)
    {
        SkillCardUI ui = new SkillCardUI
        {
            type = type,
            card = root.Q<VisualElement>($"skill-card-{suffix}"),
            fill = root.Q<VisualElement>($"fill-{suffix}"),
            status = root.Q<Label>($"status-{suffix}"),
            upgradeBtn = root.Q<Button>($"upgrade-btn-{suffix}"),
            pips = new List<VisualElement>()
        };

        VisualElement pipRow = root.Q<VisualElement>($"pips-{suffix}");
        if (pipRow != null)
        {
            foreach (VisualElement child in pipRow.Children())
            {
                ui.pips.Add(child);
            }
        }

        return ui;
    }

    private void OnUpgradeC() => TryUpgrade(SkillType.Engulf);
    private void OnUpgradeQ() => TryUpgrade(SkillType.Blink);
    private void OnUpgradeE() => TryUpgrade(SkillType.BioTech);
    private void OnUpgradeX() => TryUpgrade(SkillType.Ult);

    private void TryUpgrade(SkillType skill)
    {
        if (SkillUpgradeManager.Instance != null)
        {
            SkillUpgradeManager.Instance.TryUpgradeSkill(skill);
            RefreshSkillsHUD();
        }
    }

    private void RefreshSkillsHUD()
    {
        SkillUpgradeManager mgr = SkillUpgradeManager.Instance;
        if (mgr == null) return;

        // ATP Upgrade Points badge
        bool hasPoints = mgr.availableUpgradePoints > 0;
        if (atpLabel != null)
        {
            atpLabel.text = $"ATP UPGRADES: {mgr.availableUpgradePoints}";
            atpLabel.EnableInClassList("atp-label--active", hasPoints);
        }
        if (atpBadge != null)
        {
            atpBadge.EnableInClassList("atp-badge--active", hasPoints);
        }

        UpdateCooldownCard(cardC, mgr.EngulfRemainingCD, mgr.EngulfCooldown, mgr);
        UpdateCooldownCard(cardQ, mgr.BlinkRemainingCD, mgr.BlinkCooldown, mgr);
        UpdateCooldownCard(cardE, mgr.BioTechRemainingCD, mgr.BioTechCooldown, mgr);
        UpdateUltCard(cardX, mgr.CurrentUltKills, mgr.UltKillsRequired, mgr);
    }

    private void UpdateCooldownCard(SkillCardUI ui, float remaining, float maxCD, SkillUpgradeManager mgr)
    {
        if (ui.card == null) return;

        bool onCooldown = remaining > 0.05f;
        float readyPct = onCooldown ? Mathf.Clamp01(1f - (remaining / Mathf.Max(0.1f, maxCD))) * 100f : 100f;

        ui.card.EnableInClassList("skill-card--cooldown", onCooldown);

        if (ui.fill != null)
            ui.fill.style.width = Length.Percent(readyPct);

        if (ui.status != null)
        {
            ui.status.text = onCooldown ? $"COOLDOWN  //  {remaining:0.0}s" : $"READY  //  {maxCD:0.0}s";
            ui.status.EnableInClassList("skill-status--cooldown", onCooldown);
        }

        UpdateUpgradeControls(ui, mgr);
    }

    private void UpdateUltCard(SkillCardUI ui, int currentKills, int requiredKills, SkillUpgradeManager mgr)
    {
        if (ui.card == null) return;

        bool isReady = currentKills >= requiredKills;
        float pct = Mathf.Clamp01((float)currentKills / Mathf.Max(1, requiredKills)) * 100f;

        ui.card.EnableInClassList("skill-card--ult-ready", isReady);

        if (ui.fill != null)
        {
            ui.fill.style.width = Length.Percent(pct);
            ui.fill.EnableInClassList("skill-fill--ult-ready", isReady);
        }

        if (ui.status != null)
        {
            ui.status.text = isReady
                ? $"OVERDRIVE READY  ({requiredKills} KILLS)"
                : $"{currentKills} / {requiredKills} KILLS";
            ui.status.EnableInClassList("skill-status--cooldown", !isReady);
        }

        UpdateUpgradeControls(ui, mgr);
    }

    private void UpdateUpgradeControls(SkillCardUI ui, SkillUpgradeManager mgr)
    {
        int level = mgr.GetLevel(ui.type);
        int maxLevel = mgr.GetMaxLevel(ui.type);
        bool isMaxed = level >= maxLevel;
        bool canUpgrade = mgr.CanUpgrade(ui.type);

        for (int i = 0; i < ui.pips.Count; i++)
        {
            ui.pips[i].EnableInClassList("pip--filled", i < level);
        }

        if (ui.upgradeBtn != null)
        {
            ui.upgradeBtn.SetEnabled(canUpgrade);
            ui.upgradeBtn.EnableInClassList("upgrade-btn--max", isMaxed);
            ui.upgradeBtn.EnableInClassList("upgrade-btn--disabled", !isMaxed && !canUpgrade);
            ui.upgradeBtn.text = isMaxed ? "MAX" : "+";
        }
    }

    public void SetInfection(float currentInfection, float maxInfection = 100f)
    {
        float pct = Mathf.Clamp((currentInfection / Mathf.Max(1f, maxInfection)) * 100f, 0f, 100f);

        if (infectionFill != null)
            infectionFill.style.width = Length.Percent(pct);

        if (infectionPercent != null)
            infectionPercent.text = $"{Mathf.RoundToInt(pct)}%";
    }

    public void SetWave(int currentWave, bool isBossWave)
    {
        if (waveLabel != null)
            waveLabel.text = $"WAVE {currentWave:00}";

        if (waveSubtitle != null)
        {
            waveSubtitle.text = isBossWave ? "WARNING // O.M.G. OUTBREAK" : "ENDLESS BIO-PROTOCOL";
            waveSubtitle.EnableInClassList("wave-subtitle--boss", isBossWave);
        }

        if (wavePanel != null)
            wavePanel.EnableInClassList("wave-panel--boss", isBossWave);
    }

    public void ShowEndGame(int waveReached, int bestWave)
    {
        if (endGameOverlay == null) return;

        endGameOverlay.RemoveFromClassList("hidden");

        if (endGameStats != null)
            endGameStats.text = $"WAVE REACHED: {waveReached:00}   |   BEST: {bestWave:00}";
    }

    public void RestartGame()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}