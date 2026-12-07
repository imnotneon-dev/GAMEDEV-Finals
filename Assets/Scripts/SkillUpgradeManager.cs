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

    [Header("Upgrade Currencies")]
    public int availableUpgradePoints = 0; // First point granted entering Wave 2 (C, Q, E only)
    public int availableUltPoints = 0;     // Granted entering Waves 10, 20, 30

    [Header("Max Upgrade Levels (Level 0 = Locked, Level 1 = Unlocked Base)")]
    public int maxBasicSkillLevel = 5;
    public int maxUltLevel = 3; // Lv0 = Locked, Lv1 = 30s, Lv2 = 27s, Lv3 = 24s, Lv4 = 20s

    [Header("[C] GULP Settings")]
    public float engulfBaseCooldown = 12.0f;
    public float engulfReductionPerUpgrade = 1.0f;

    [Header("[Q] ZAP Settings")]
    public float blinkBaseCooldown = 9.0f;
    public float blinkReductionPerUpgrade = 1.0f;

    [Header("[E] POP Settings")]
    public float bioTechBaseCooldown = 12.0f;
    public float bioTechReductionPerUpgrade = 1.25f;

    [Header("[X] CELL SHOCK (Ultimate) Settings")]
    public float[] ultCooldownLevels = new float[] { 30.0f, 25.0f, 20.0f };

    public int EngulfLevel { get; private set; }
    public int BlinkLevel { get; private set; }
    public int BioTechLevel { get; private set; }
    public int UltLevel { get; private set; }

    public bool IsEngulfUnlocked => EngulfLevel > 0;
    public bool IsBlinkUnlocked => BlinkLevel > 0;
    public bool IsBioTechUnlocked => BioTechLevel > 0;
    public bool IsUltUnlocked => UltLevel > 0;

    public float EngulfRemainingCD { get; private set; }
    public float BlinkRemainingCD { get; private set; }
    public float BioTechRemainingCD { get; private set; }
    public float UltRemainingCD { get; private set; }

    // Level 1 = base cooldown; reductions apply from Level 2 through Level 5
    public float EngulfCooldown => Mathf.Max(2.0f, engulfBaseCooldown - Mathf.Max(0, EngulfLevel - 1) * engulfReductionPerUpgrade);
    public float BlinkCooldown => Mathf.Max(1.5f, blinkBaseCooldown - Mathf.Max(0, BlinkLevel - 1) * blinkReductionPerUpgrade);
    public float BioTechCooldown => Mathf.Max(4.0f, bioTechBaseCooldown - Mathf.Max(0, BioTechLevel - 1) * bioTechReductionPerUpgrade);
    public float UltCooldown
    {
        get
        {
            if (ultCooldownLevels == null || ultCooldownLevels.Length == 0)
                return 30.0f;
            int idx = Mathf.Clamp(UltLevel - 1, 0, ultCooldownLevels.Length - 1);
            return Mathf.Max(5.0f, ultCooldownLevels[idx]);
        }
    }

    private void Awake()
    {
        Instance = this;
    }

    public bool IsUnlocked(SkillType skill)
    {
        return GetLevel(skill) > 0;
    }

    public void AddUpgradePoints(int amount)
    {
        if (amount > 0)
            availableUpgradePoints += amount;
    }

    public void AddUltUpgradePoints(int amount)
    {
        if (amount > 0)
            availableUltPoints += amount;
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
        if (GetLevel(skill) >= GetMaxLevel(skill))
            return false;

        return skill == SkillType.Ult
            ? availableUltPoints > 0
            : availableUpgradePoints > 0;
    }

    public bool TryUpgradeSkill(SkillType skill)
    {
        if (!CanUpgrade(skill)) return false;

        switch (skill)
        {
            case SkillType.Engulf:
                EngulfLevel++;
                EngulfRemainingCD = EngulfLevel == 1 ? 0f : Mathf.Min(EngulfRemainingCD, EngulfCooldown);
                availableUpgradePoints--;
                break;
            case SkillType.Blink:
                BlinkLevel++;
                BlinkRemainingCD = BlinkLevel == 1 ? 0f : Mathf.Min(BlinkRemainingCD, BlinkCooldown);
                availableUpgradePoints--;
                break;
            case SkillType.BioTech:
                BioTechLevel++;
                BioTechRemainingCD = BioTechLevel == 1 ? 0f : Mathf.Min(BioTechRemainingCD, BioTechCooldown);
                availableUpgradePoints--;
                break;
            case SkillType.Ult:
                UltLevel++;
                UltRemainingCD = UltLevel == 1 ? 0f : Mathf.Min(UltRemainingCD, UltCooldown);
                availableUltPoints--;
                break;
        }

        return true;
    }

    public void UpdateLiveSkillState(float engulfRemaining, float blinkRemaining, float bioTechRemaining, float ultRemaining)
    {
        EngulfRemainingCD = Mathf.Max(0f, engulfRemaining);
        BlinkRemainingCD = Mathf.Max(0f, blinkRemaining);
        BioTechRemainingCD = Mathf.Max(0f, bioTechRemaining);
        UltRemainingCD = Mathf.Max(0f, ultRemaining);
    }
}