using UnityEngine;

public enum SkillType
{
    Engulf,
    Blink,
    BioTech,
    Ult
}

public class SkillUpgradeManager : MonoBehaviour
{
    public static SkillUpgradeManager Instance { get; private set; }

    [Header("Upgrade Points (ATP)")]
    public int availableUpgradePoints = 0;

    [Header("Max Upgrade Levels")]
    public int maxBasicSkillLevel = 5;
    public int maxUltLevel = 3;

    [Header("[C] Engulf Cooldown Balance")]
    public float engulfBaseCooldown = 7.0f;
    public float engulfReductionPerUpgrade = 0.6f;

    [Header("[Q] Blink+Boost Cooldown Balance")]
    public float blinkBaseCooldown = 6.0f;
    public float blinkReductionPerUpgrade = 0.5f;

    [Header("[E] Bio-Tech Cooldown Balance")]
    public float bioTechBaseCooldown = 12.0f;
    public float bioTechReductionPerUpgrade = 1.0f;

    [Header("[X] Ult Kills Required (Index = Upgrade Level)")]
    public int[] ultKillThresholds = new int[] { 20, 15, 10, 7 };

    // Current upgrade levels
    public int EngulfLevel { get; private set; }
    public int BlinkLevel { get; private set; }
    public int BioTechLevel { get; private set; }
    public int UltLevel { get; private set; }

    // Live runtime telemetry fed by WhiteBloodCellController for the HUD
    public float EngulfRemainingCD { get; private set; }
    public float BlinkRemainingCD { get; private set; }
    public float BioTechRemainingCD { get; private set; }
    public int CurrentUltKills { get; private set; }

    // Active balanced values
    public float EngulfCooldown => Mathf.Max(2.0f, engulfBaseCooldown - EngulfLevel * engulfReductionPerUpgrade);
    public float BlinkCooldown => Mathf.Max(1.5f, blinkBaseCooldown - BlinkLevel * blinkReductionPerUpgrade);
    public float BioTechCooldown => Mathf.Max(4.0f, bioTechBaseCooldown - BioTechLevel * bioTechReductionPerUpgrade);
    public int UltKillsRequired
    {
        get
        {
            if (ultKillThresholds == null || ultKillThresholds.Length == 0)
                return 20;
            int idx = Mathf.Clamp(UltLevel, 0, ultKillThresholds.Length - 1);
            return Mathf.Max(1, ultKillThresholds[idx]);
        }
    }

    public bool IsUltReady => CurrentUltKills >= UltKillsRequired;

    private void Awake()
    {
        Instance = this;
    }

    public void AddUpgradePoints(int amount)
    {
        if (amount <= 0) return;
        availableUpgradePoints += amount;
    }

    public int GetLevel(SkillType skill)
    {
        return skill switch
        {
            SkillType.Engulf => EngulfLevel,
            SkillType.Blink => BlinkLevel,
            SkillType.BioTech => BioTechLevel,
            SkillType.Ult => UltLevel,
            _ => 0
        };
    }

    public int GetMaxLevel(SkillType skill)
    {
        return skill == SkillType.Ult ? maxUltLevel : maxBasicSkillLevel;
    }

    public bool CanUpgrade(SkillType skill)
    {
        return availableUpgradePoints > 0 && GetLevel(skill) < GetMaxLevel(skill);
    }

    public bool TryUpgradeSkill(SkillType skill)
    {
        if (!CanUpgrade(skill)) return false;

        switch (skill)
        {
            case SkillType.Engulf:
                EngulfLevel++;
                EngulfRemainingCD = Mathf.Min(EngulfRemainingCD, EngulfCooldown);
                break;
            case SkillType.Blink:
                BlinkLevel++;
                BlinkRemainingCD = Mathf.Min(BlinkRemainingCD, BlinkCooldown);
                break;
            case SkillType.BioTech:
                BioTechLevel++;
                BioTechRemainingCD = Mathf.Min(BioTechRemainingCD, BioTechCooldown);
                break;
            case SkillType.Ult:
                UltLevel++;
                break;
        }

        availableUpgradePoints--;
        return true;
    }

    public void UpdateLiveSkillState(float engulfRemaining, float blinkRemaining, float bioTechRemaining, int ultKills)
    {
        EngulfRemainingCD = Mathf.Max(0f, engulfRemaining);
        BlinkRemainingCD = Mathf.Max(0f, blinkRemaining);
        BioTechRemainingCD = Mathf.Max(0f, bioTechRemaining);
        CurrentUltKills = Mathf.Max(0, ultKills);
    }
}