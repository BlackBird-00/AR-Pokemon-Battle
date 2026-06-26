using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class RuntimeCharacter
{
    public CharacterData Data { get; private set; }
    public int Level { get; private set; }
    public int CurrentHP { get; private set; }
    public int CurrentMP { get; private set; }
    public List<SkillData> EquippedSkills { get; private set; }

    private int attackBuffTurns;
    private int defenseBuffTurns;
    private int attackBuff;
    private int defenseBuff;
    private int guardTurns;
    private float guardReduction;

    public string DisplayName
    {
        get { return Data != null ? Data.characterName : "Unknown"; }
    }

    public bool IsAlive
    {
        get { return CurrentHP > 0; }
    }

    public int Attack
    {
        get { return Data.GetAttack(Level) + (attackBuffTurns > 0 ? attackBuff : 0); }
    }

    public int Defense
    {
        get { return Data.GetDefense(Level) + (defenseBuffTurns > 0 ? defenseBuff : 0); }
    }

    public RuntimeCharacter(CharacterData data, int level)
        : this(data, level, null)
    {
    }

    public RuntimeCharacter(CharacterData data, int level, List<SkillData> equippedSkills)
    {
        Data = data;
        Level = Mathf.Clamp(level, 1, data.maxLevel);
        CurrentHP = data.GetMaxHP(Level);
        CurrentMP = data.GetMaxMP(Level);
        EquippedSkills = BuildEquippedSkills(data, Level, equippedSkills);
    }

    public bool CanUse(SkillData skill)
    {
        return skill != null && CurrentMP >= skill.mpCost && IsAlive;
    }

    public SkillResult UseSkill(SkillData skill, RuntimeCharacter opponent)
    {
        SkillResult result = new SkillResult();
        result.skill = skill;

        if (!CanUse(skill))
        {
            result.failed = true;
            return result;
        }

        CurrentMP = Mathf.Max(0, CurrentMP - skill.mpCost);

        if (skill.kind == SkillKind.Heal)
        {
            int heal = Mathf.Max(1, skill.power + Mathf.RoundToInt(Attack * 0.45f));
            int before = CurrentHP;
            CurrentHP = Mathf.Min(MaxHP, CurrentHP + heal);
            result.target = this;
            result.amount = CurrentHP - before;
            result.kind = SkillKind.Heal;
            return result;
        }

        if (skill.kind == SkillKind.Buff)
        {
            attackBuff = skill.attackBonus;
            defenseBuff = skill.defenseBonus;
            attackBuffTurns = Mathf.Max(1, skill.durationTurns);
            defenseBuffTurns = Mathf.Max(1, skill.durationTurns);
            result.target = this;
            result.kind = SkillKind.Buff;
            return result;
        }

        if (skill.kind == SkillKind.Guard)
        {
            guardReduction = Mathf.Clamp(skill.damageReduction, 0f, 0.9f);
            guardTurns = Mathf.Max(1, skill.durationTurns);
            defenseBuff = skill.defenseBonus;
            defenseBuffTurns = Mathf.Max(1, skill.durationTurns);
            result.target = this;
            result.kind = SkillKind.Guard;
            return result;
        }

        result.kind = SkillKind.Attack;
        result.target = opponent;
        result.amount = DealDamage(skill, opponent);
        return result;
    }

    public int UseBasicAttack(RuntimeCharacter target)
    {
        if (!IsAlive || target == null)
        {
            return 0;
        }

        int raw = Attack - target.Defense;
        int damage = Mathf.Max(1, raw);
        damage = target.ApplyIncomingReduction(damage);
        target.CurrentHP = Mathf.Max(0, target.CurrentHP - damage);
        return damage;
    }

    public void TickTurnEnd()
    {
        attackBuffTurns = Mathf.Max(0, attackBuffTurns - 1);
        defenseBuffTurns = Mathf.Max(0, defenseBuffTurns - 1);
        guardTurns = Mathf.Max(0, guardTurns - 1);
    }

    public void LevelUp()
    {
        Level = Mathf.Min(Level + 1, Data.maxLevel);
        CurrentHP = MaxHP;
        CurrentMP = MaxMP;
        EquippedSkills = BuildEquippedSkills(Data, Level, EquippedSkills);
    }

    public int MaxHP
    {
        get { return Data.GetMaxHP(Level); }
    }

    public int MaxMP
    {
        get { return Data.GetMaxMP(Level); }
    }

    public float HpRate
    {
        get { return MaxHP <= 0 ? 0f : (float)CurrentHP / MaxHP; }
    }

    private int DealDamage(SkillData skill, RuntimeCharacter target)
    {
        if (target == null)
        {
            return 0;
        }

        int defense = skill.ignoreDefense ? 0 : target.Defense;
        int rawDamage = Attack + skill.power - defense;
        int damage = Mathf.Max(1, rawDamage);
        damage = target.ApplyIncomingReduction(damage);
        target.CurrentHP = Mathf.Max(0, target.CurrentHP - damage);
        return damage;
    }

    private int ApplyIncomingReduction(int damage)
    {
        if (guardTurns <= 0 || guardReduction <= 0f)
        {
            return damage;
        }

        return Mathf.Max(1, Mathf.RoundToInt(damage * (1f - guardReduction)));
    }

    private List<SkillData> BuildEquippedSkills(CharacterData data, int level, List<SkillData> preferred)
    {
        List<SkillData> skills = new List<SkillData>();
        List<SkillData> unlocked = data.GetUnlockedSkills(level);

        if (preferred != null)
        {
            for (int i = 0; i < preferred.Count && skills.Count < 4; i++)
            {
                SkillData skill = preferred[i];
                if (skill != null && unlocked.Contains(skill) && !skills.Contains(skill))
                {
                    skills.Add(skill);
                }
            }
        }

        List<SkillData> defaults = data.GetDefaultEquippedSkills(level, 4);
        for (int i = 0; i < defaults.Count && skills.Count < 4; i++)
        {
            SkillData skill = defaults[i];
            if (skill != null && !skills.Contains(skill))
            {
                skills.Add(skill);
            }
        }

        return skills;
    }
}

public struct SkillResult
{
    public SkillData skill;
    public RuntimeCharacter target;
    public SkillKind kind;
    public int amount;
    public bool failed;
}
